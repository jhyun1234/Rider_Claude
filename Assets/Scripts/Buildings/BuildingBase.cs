/// <summary>
/// [스크립트 이름]: BuildingBase
/// [역할]: 모든 건물 스크립트의 공통 기능을 담은 부모 클래스(추상 클래스)입니다.
///         건물 이름, 건설 비용 관리, 건설 완료 처리 등 공통 기능을 여기서 정의합니다.
///         ProductionBuilding 등 모든 건물 클래스는 이 클래스를 상속받아 사용합니다.
/// [사용 방법]:
///   - 이 스크립트 단독으로는 게임 오브젝트에 붙이지 않습니다.
///   - ProductionBuilding 처럼 이 클래스를 상속받은 스크립트를 게임 오브젝트에 붙이세요.
/// [주의사항]:
///   - abstract 클래스이므로 직접 인스턴스를 만들 수 없습니다.
///   - OnBuildingPlaced()는 반드시 자식 클래스에서 구현해야 합니다.
/// </summary>

using System;
using System.Collections.Generic;
using UnityEngine;

// abstract: 이 클래스는 "설계도 역할만 하고, 직접 사용할 수 없다"는 의미입니다.
// 모든 건물의 공통 기능을 여기 모아두고, 구체적인 건물(벌목장, 채석장 등)은
// 이 클래스를 상속받아 만듭니다.
public abstract class BuildingBase : MonoBehaviour
{
    #region Variables

    [Header("건물 기본 정보")]

    // 게임에 표시될 건물 이름 (예: "벌목장", "채석장")
    [SerializeField] private string _buildingName = "건물";

    [Header("건설 비용")]

    // 건물을 짓는 데 필요한 자원 목록
    // Inspector에서는 직접 편집이 어려워 별도 구조체를 사용합니다 (아래 참고)
    [SerializeField] private List<BuildCostEntry> _buildCostEntries = new List<BuildCostEntry>();

    // 건설 비용을 딕셔너리로 변환한 버전 (빠른 조회를 위해 내부에서 사용)
    // Dictionary는 Inspector에서 직접 표시가 안 되므로, 시작 시 리스트에서 변환합니다
    private Dictionary<ResourceType, int> _buildCosts;

    // 건물이 완공되었는지 여부
    // 건설 전: false, 건설 후: true
    public bool IsBuilt { get; private set; } = false;

    // 건물 이름을 외부에서 읽을 수 있도록 공개
    public string BuildingName => _buildingName;

    // --- 이벤트 ---
    // 건물이 지어질 때 발생하는 이벤트
    // UI 등 외부에서 구독해 건설 완료 연출이나 알림을 처리할 수 있습니다
    public event Action<BuildingBase> OnBuilt;

    #endregion

    #region Unity Lifecycle

    // protected virtual: 자식 클래스에서 Awake를 오버라이드할 수 있도록 허용합니다.
    // private으로 선언하면 자식 클래스가 base.Awake()를 호출할 수 없어
    // InitializeBuildCosts()가 실행되지 않고 _buildCosts가 null이 되는 버그가 발생합니다.
    protected virtual void Awake()
    {
        // Inspector에서 입력한 건설 비용 리스트를 딕셔너리로 변환합니다
        // Awake에서 처리하는 이유: Start보다 먼저 실행되어 TryBuild 호출 전에 준비 완료
        InitializeBuildCosts();
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// 건설 비용을 지불하고 건물을 짓습니다.
    /// 자원이 부족하거나 이미 지어진 건물이면 실패합니다.
    /// </summary>
    /// <returns>건설 성공 시 true, 실패 시 false</returns>
    public bool TryBuild()
    {
        // 이미 지어진 건물이면 중복 건설 방지
        if (IsBuilt)
        {
            Debug.LogWarning($"[{_buildingName}] 이미 건설된 건물입니다.");
            return false;
        }

        // ResourceManager가 씬에 있는지 확인
        if (ResourceManager.Instance == null)
        {
            Debug.LogError($"[{_buildingName}] ResourceManager를 찾을 수 없습니다!");
            return false;
        }

        // 건설 비용을 모두 지불할 수 있는지 먼저 확인합니다
        // 자원이 부족하면 하나도 소모하지 않고 실패합니다 (부분 결제 방지)
        if (!CanAffordBuildCost())
        {
            Debug.Log($"[{_buildingName}] 건설 비용이 부족합니다.");
            return false;
        }

        // 건설 비용 실제 소모
        PayBuildCost();

        // 건물 완공 처리
        IsBuilt = true;

        Debug.Log($"[{_buildingName}] 건설 완료!");

        // 완공 이벤트 발생
        OnBuilt?.Invoke(this);

        // 자식 클래스에서 구현한 "건물 배치 후 처리"를 실행합니다
        // 예: 벌목장이라면 여기서 나무 생산 코루틴을 시작합니다
        OnBuildingPlaced();

        return true;
    }

    /// <summary>
    /// 현재 자원으로 이 건물을 지을 수 있는지 확인합니다.
    /// 실제로 자원을 소모하지는 않습니다.
    /// </summary>
    /// <returns>건설 가능 시 true, 자원 부족 시 false</returns>
    public bool CanAffordBuildCost()
    {
        if (ResourceManager.Instance == null) return false;

        // 건설에 필요한 모든 자원을 충족하는지 확인
        foreach (KeyValuePair<ResourceType, int> cost in _buildCosts)
        {
            // 하나라도 부족하면 즉시 false 반환
            if (ResourceManager.Instance.GetAmount(cost.Key) < cost.Value)
                return false;
        }

        return true;
    }

    /// <summary>
    /// 건설 비용 목록을 반환합니다.
    /// UI에서 건설 비용을 표시할 때 사용합니다.
    /// </summary>
    public Dictionary<ResourceType, int> GetBuildCosts()
    {
        // 외부에서 딕셔너리를 직접 수정하지 못하도록 복사본을 반환합니다
        return new Dictionary<ResourceType, int>(_buildCosts);
    }

    #endregion

    #region Abstract Methods

    // abstract 메서드: 자식 클래스에서 반드시 구현해야 하는 메서드입니다.
    // 여기서는 선언만 하고, 실제 내용은 각 건물 클래스에서 작성합니다.
    // 예) ProductionBuilding에서 "건물 배치 후 생산 코루틴 시작" 로직을 작성

    /// <summary>
    /// 건물이 배치(건설 완료)될 때 호출됩니다.
    /// 각 건물 클래스에서 이 메서드를 구현해 건물별 고유 동작을 처리하세요.
    /// </summary>
    protected abstract void OnBuildingPlaced();

    #endregion

    #region Private Methods

    /// <summary>
    /// Inspector에서 입력한 건설 비용 리스트를 딕셔너리로 변환합니다.
    /// </summary>
    private void InitializeBuildCosts()
    {
        _buildCosts = new Dictionary<ResourceType, int>();

        if (_buildCostEntries == null) return;

        foreach (BuildCostEntry entry in _buildCostEntries)
        {
            // 같은 자원 타입이 중복 입력된 경우 방지
            if (_buildCosts.ContainsKey(entry.ResourceType))
            {
                Debug.LogWarning($"[{_buildingName}] 건설 비용에 {entry.ResourceType}이 중복 등록되어 있습니다.");
                continue;
            }

            if (entry.Amount <= 0)
            {
                Debug.LogWarning($"[{_buildingName}] 건설 비용의 수량은 양수여야 합니다: {entry.ResourceType} = {entry.Amount}");
                continue;
            }

            _buildCosts[entry.ResourceType] = entry.Amount;
        }
    }

    /// <summary>
    /// 건설 비용을 실제로 ResourceManager에서 차감합니다.
    /// CanAffordBuildCost()로 확인 후에만 호출해야 합니다.
    /// </summary>
    private void PayBuildCost()
    {
        foreach (KeyValuePair<ResourceType, int> cost in _buildCosts)
        {
            ResourceManager.Instance.SpendResource(cost.Key, cost.Value);
        }
    }

    #endregion
}

// --- 보조 데이터 구조 ---
// Dictionary는 Inspector에서 직접 편집할 수 없습니다.
// 대신 이 구조체(Serializable)를 리스트로 만들어 Inspector에서 편집하고,
// Awake에서 딕셔너리로 변환합니다.

// [Serializable]: 이 클래스를 Inspector에서 편집할 수 있게 해주는 어트리뷰트
[Serializable]
public struct BuildCostEntry
{
    // 비용으로 사용할 자원 종류
    public ResourceType ResourceType;

    // 필요한 수량
    public int Amount;
}