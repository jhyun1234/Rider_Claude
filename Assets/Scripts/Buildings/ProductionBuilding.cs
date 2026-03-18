/// <summary>
/// [스크립트 이름]: ProductionBuilding
/// [역할]: 주기적으로 자원을 생산하는 건물(벌목장, 채석장, 농장)과
///         저장 한도를 늘리는 창고(Warehouse)를 처리하는 스크립트입니다.
///         BuildingBase를 상속받아 건설 기능을 물려받고,
///         코루틴을 사용해 일정 시간마다 자원을 자동 생산합니다.
/// [사용 방법]:
///   1. 벌목장/채석장/농장/창고 게임 오브젝트에 이 스크립트를 붙입니다.
///   2. Inspector에서 건물 종류에 맞게 값을 설정합니다:
///      - 생산 건물: Building Type = Producer, 생산 자원/생산량/생산 시간 설정
///      - 창고:      Building Type = Warehouse, 저장 한도 증가량 설정
///   3. TryBuild()를 호출해 건물을 완공하면 자동으로 생산이 시작됩니다.
/// [주의사항]:
///   - ResourceManager가 씬에 존재해야 합니다.
///   - 창고(Warehouse)는 모든 자원 종류의 저장 한도를 동시에 늘립니다.
/// </summary>

using System.Collections;
using UnityEngine;

// ProductionBuilding은 BuildingBase를 상속받습니다.
// 상속: "부모 클래스의 모든 기능을 물려받는다"는 의미입니다.
// BuildingBase의 TryBuild, CanAffordBuildCost 등을 그대로 사용할 수 있습니다.
public class ProductionBuilding : BuildingBase
{
    #region Variables

    // --- 건물 종류 설정 ---
    // 같은 스크립트로 생산 건물과 창고를 모두 처리합니다.
    // Inspector에서 건물 종류를 선택하면 그에 맞는 동작을 합니다.
    public enum BuildingType
    {
        Producer,   // 자원을 생산하는 건물 (벌목장, 채석장, 농장)
        Warehouse   // 저장 한도를 늘리는 건물
    }

    [Header("건물 종류")]
    // Inspector에서 생산 건물인지 창고인지 선택합니다
    [SerializeField] private BuildingType _buildingType = BuildingType.Producer;

    // --- 생산 건물 설정 (BuildingType.Producer일 때 사용) ---
    [Header("생산 설정 (생산 건물만 해당)")]

    // 이 건물이 생산할 자원 종류 (예: 벌목장이면 Wood)
    [SerializeField] private ResourceType _productionResourceType = ResourceType.Wood;

    // 생산 주기마다 추가되는 자원 수량
    [SerializeField] private int _productionAmount = 10;

    // 자원을 한 번 생산하는 데 걸리는 시간 (초 단위)
    // Time.timeScale의 영향을 받으므로 2배속이면 실제로 절반 시간에 생산됩니다
    [SerializeField] private float _productionInterval = 5f;

    // --- 창고 설정 (BuildingType.Warehouse일 때 사용) ---
    [Header("창고 설정 (창고만 해당)")]

    // 창고가 지어질 때 모든 자원의 최대 저장량을 이 값만큼 늘립니다
    [SerializeField] private int _storageIncreaseAmount = 100;

    // --- 내부 상태 ---
    // 현재 생산이 진행 중인지 여부
    // 생산 중지/시작 토글에 사용됩니다
    private bool _isProducing = false;

    // 현재 실행 중인 생산 코루틴을 저장하는 변수
    // 생산을 중지할 때 이 변수로 코루틴을 멈춥니다
    private Coroutine _productionCoroutine;

    // --- 외부 읽기 전용 프로퍼티 ---
    // 현재 생산 중인지 외부에서 확인할 수 있습니다 (예: UI에서 생산 상태 표시)
    public bool IsProducing => _isProducing;
    public ResourceType ProductionResourceType => _productionResourceType;
    public int ProductionAmount => _productionAmount;
    public float ProductionInterval => _productionInterval;

    #endregion

    #region BuildingBase Override

    /// <summary>
    /// 건물이 완공될 때 BuildingBase.TryBuild()에서 자동으로 호출됩니다.
    /// 건물 종류에 따라 생산 시작 또는 저장 한도 증가를 처리합니다.
    /// </summary>
    protected override void OnBuildingPlaced()
    {
        // 건물 종류에 따라 다른 동작을 실행합니다
        switch (_buildingType)
        {
            case BuildingType.Producer:
                // 생산 건물: 완공되면 즉시 자원 생산을 시작합니다
                StartProduction();
                break;

            case BuildingType.Warehouse:
                // 창고: 완공되면 즉시 모든 자원의 저장 한도를 늘립니다
                ApplyWarehouseBonus();
                break;
        }
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// 자원 생산을 시작합니다.
    /// 이미 생산 중이면 아무 동작도 하지 않습니다.
    /// </summary>
    public void StartProduction()
    {
        // 창고는 생산 기능이 없으므로 무시합니다
        if (_buildingType == BuildingType.Warehouse)
        {
            Debug.LogWarning($"[{BuildingName}] 창고는 자원을 생산하지 않습니다.");
            return;
        }

        // 건물이 완공되지 않았으면 생산 불가
        if (!IsBuilt)
        {
            Debug.LogWarning($"[{BuildingName}] 건물이 아직 건설되지 않았습니다. 먼저 TryBuild()를 호출하세요.");
            return;
        }

        // 이미 생산 중이면 중복 시작 방지
        if (_isProducing)
        {
            Debug.Log($"[{BuildingName}] 이미 생산 중입니다.");
            return;
        }

        _isProducing = true;

        // 코루틴 시작: ProductionLoop 함수를 코루틴으로 실행합니다
        // 코루틴: 일정 시간 기다렸다가 다시 실행하는 특별한 함수 방식
        // StartCoroutine: 코루틴을 실행하는 유니티 내장 함수
        _productionCoroutine = StartCoroutine(ProductionLoop());

        Debug.Log($"[{BuildingName}] 생산 시작: {_productionResourceType} x{_productionAmount} / {_productionInterval}초");
    }

    /// <summary>
    /// 자원 생산을 중지합니다.
    /// 생산 중이 아니면 아무 동작도 하지 않습니다.
    /// </summary>
    public void StopProduction()
    {
        if (!_isProducing)
        {
            Debug.Log($"[{BuildingName}] 이미 생산이 중지된 상태입니다.");
            return;
        }

        _isProducing = false;

        // 실행 중인 코루틴을 중지합니다
        if (_productionCoroutine != null)
        {
            StopCoroutine(_productionCoroutine);
            _productionCoroutine = null;
        }

        Debug.Log($"[{BuildingName}] 생산 중지.");
    }

    /// <summary>
    /// 생산 중이면 중지, 중지 상태면 시작합니다 (토글).
    /// UI 버튼 하나로 생산을 켜고 끌 때 사용합니다.
    /// </summary>
    public void ToggleProduction()
    {
        if (_isProducing)
            StopProduction();
        else
            StartProduction();
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// 일정 시간마다 자원을 생산하는 코루틴(반복 루프)입니다.
    /// StopProduction()이 호출되거나 오브젝트가 파괴될 때까지 반복됩니다.
    /// </summary>
    private IEnumerator ProductionLoop()
    {
        // _isProducing이 true인 동안 계속 반복합니다
        while (_isProducing)
        {
            // WaitForSeconds: 지정한 시간(초)만큼 기다렸다가 다음 줄을 실행합니다.
            // yield return: "여기서 잠깐 멈추고 유니티에게 제어권을 돌려줘"라는 의미
            // Time.timeScale의 영향을 받으므로 2배속이면 절반 시간에 실행됩니다
            yield return new WaitForSeconds(_productionInterval);

            // ResourceManager가 없으면 생산 중단 (안전 장치)
            if (ResourceManager.Instance == null)
            {
                Debug.LogError($"[{BuildingName}] ResourceManager를 찾을 수 없어 생산을 중단합니다!");
                _isProducing = false;
                yield break; // 코루틴 즉시 종료
            }

            // 자원 추가: ResourceManager에게 생산된 자원을 전달합니다
            ResourceManager.Instance.AddResource(_productionResourceType, _productionAmount);

            Debug.Log($"[{BuildingName}] 생산 완료: {_productionResourceType} +{_productionAmount}");
        }
    }

    /// <summary>
    /// 창고 완공 시 모든 자원의 최대 저장량을 늘립니다.
    /// </summary>
    private void ApplyWarehouseBonus()
    {
        if (ResourceManager.Instance == null)
        {
            Debug.LogError($"[{BuildingName}] ResourceManager를 찾을 수 없어 창고 효과를 적용할 수 없습니다!");
            return;
        }

        // 모든 자원 종류(Wood, Stone, Food, Gold)에 저장 한도 증가를 적용합니다
        // System.Enum.GetValues: 열거형의 모든 값을 배열로 가져옵니다
        foreach (ResourceType resourceType in System.Enum.GetValues(typeof(ResourceType)))
        {
            ResourceManager.Instance.IncreaseMaxStorage(resourceType, _storageIncreaseAmount);
        }

        Debug.Log($"[{BuildingName}] 창고 효과 적용: 모든 자원 저장 한도 +{_storageIncreaseAmount}");
    }

    #endregion
}
