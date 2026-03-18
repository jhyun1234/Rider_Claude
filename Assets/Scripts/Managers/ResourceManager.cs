/// <summary>
/// [스크립트 이름]: ResourceManager
/// [역할]: 게임 내 모든 자원(나무, 돌, 식량, 금)의 보유량과 저장 한도를 관리합니다.
///         자원의 추가, 소모, 조회 기능을 제공하며,
///         자원이 변경될 때마다 이벤트를 발생시켜 UI 등이 자동으로 갱신되도록 합니다.
/// [사용 방법]:
///   1. 씬에 빈 게임 오브젝트를 만들고 이름을 "ResourceManager"로 변경하세요.
///   2. 이 스크립트를 해당 오브젝트에 붙입니다.
///   3. Inspector에서 각 자원의 ResourceData 에셋을 ResourceDataList에 등록하세요.
///   4. 다른 스크립트에서 ResourceManager.Instance.AddResource(...) 로 사용합니다.
/// [주의사항]: 씬에 반드시 하나만 존재해야 합니다 (싱글턴).
/// </summary>

using System;
using System.Collections.Generic;
using UnityEngine;

public class ResourceManager : MonoBehaviour
{
    #region Variables

    // --- 싱글턴 ---
    // 싱글턴: "이 클래스의 오브젝트는 게임 전체에서 딱 하나만 존재한다"는 패턴
    // Instance를 통해 어디서든 ResourceManager.Instance.AddResource() 형태로 접근 가능
    public static ResourceManager Instance { get; private set; }

    // --- 이벤트 ---
    // Action<T1, T2>: 매개변수를 받는 이벤트 타입입니다.
    // 자원이 변경될 때 이 이벤트가 발생하고, 구독한 UI 등이 자동으로 반응합니다.
    // 사용 예: ResourceManager.Instance.OnResourceChanged += 내함수;
    public event Action<ResourceType, int> OnResourceChanged;

    [Header("자원 데이터 설정")]
    // Inspector에서 ResourceData 에셋들을 등록하는 리스트
    // 나무, 돌, 식량, 금 데이터를 각각 하나씩 넣어주세요
    [SerializeField] private List<ResourceData> _resourceDataList;

    // --- 내부 관리 데이터 ---
    // Dictionary: 키(Key)로 값(Value)을 빠르게 찾을 수 있는 자료구조입니다.
    // 예) _currentAmounts[ResourceType.Wood] = 50  →  나무 보유량이 50

    // 각 자원의 현재 보유량을 저장하는 딕셔너리
    private Dictionary<ResourceType, int> _currentAmounts;

    // 각 자원의 최대 저장 한도를 저장하는 딕셔너리
    private Dictionary<ResourceType, int> _maxStorages;

    #endregion

    #region Unity Lifecycle

    private void Awake()
    {
        // --- 싱글턴 초기화 ---
        // 이미 다른 ResourceManager가 있다면 이 오브젝트는 파괴합니다.
        // 씬에 중복으로 만들었을 때 오류를 방지하기 위한 안전장치입니다.
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning($"[ResourceManager] 씬에 ResourceManager가 이미 존재합니다. 중복 오브젝트를 제거합니다: {gameObject.name}");
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // DontDestroyOnLoad: 씬이 바뀌어도 이 오브젝트가 파괴되지 않도록 합니다.
        // 게임 내내 자원 정보를 유지해야 하므로 필수입니다.
        DontDestroyOnLoad(gameObject);

        // 자원 데이터 딕셔너리 초기화
        InitializeResources();
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// 지정한 자원을 지정한 양만큼 추가합니다.
    /// 최대 저장량을 초과하는 경우 한도까지만 채워집니다.
    /// </summary>
    /// <param name="type">추가할 자원 종류 (예: ResourceType.Wood)</param>
    /// <param name="amount">추가할 양 (양수여야 합니다)</param>
    public void AddResource(ResourceType type, int amount)
    {
        // 음수 값이 들어오면 무시합니다 (버그 방지)
        if (amount <= 0)
        {
            Debug.LogWarning($"[ResourceManager] AddResource: amount는 양수여야 합니다. 입력값: {amount}");
            return;
        }

        // 등록되지 않은 자원 종류이면 무시합니다
        if (!_currentAmounts.ContainsKey(type))
        {
            Debug.LogWarning($"[ResourceManager] AddResource: 등록되지 않은 자원 종류입니다: {type}");
            return;
        }

        // 현재 보유량에 추가. 단, 최대 저장량을 넘지 않도록 제한합니다.
        // Mathf.Min: 두 값 중 더 작은 값을 반환합니다.
        // 예) 보유량 180 + 추가 50 = 230이지만, 한도가 200이면 200으로 제한
        int beforeAmount = _currentAmounts[type];
        _currentAmounts[type] = Mathf.Min(_currentAmounts[type] + amount, _maxStorages[type]);

        // 실제로 값이 바뀐 경우에만 이벤트를 발생시킵니다 (불필요한 UI 갱신 방지)
        if (_currentAmounts[type] != beforeAmount)
        {
            // 이벤트 발생: 자원 종류와 변경된 현재 보유량을 전달합니다
            // ?.Invoke: 구독자가 없으면 실행하지 않는 안전한 호출 방법
            OnResourceChanged?.Invoke(type, _currentAmounts[type]);
        }
    }

    /// <summary>
    /// 지정한 자원을 지정한 양만큼 소모합니다.
    /// 보유량이 부족하면 소모하지 않고 false를 반환합니다.
    /// </summary>
    /// <param name="type">소모할 자원 종류</param>
    /// <param name="amount">소모할 양</param>
    /// <returns>소모 성공 시 true, 보유량 부족 시 false</returns>
    public bool SpendResource(ResourceType type, int amount)
    {
        // 음수 값이 들어오면 무시합니다
        if (amount <= 0)
        {
            Debug.LogWarning($"[ResourceManager] SpendResource: amount는 양수여야 합니다. 입력값: {amount}");
            return false;
        }

        // 등록되지 않은 자원 종류이면 실패
        if (!_currentAmounts.ContainsKey(type))
        {
            Debug.LogWarning($"[ResourceManager] SpendResource: 등록되지 않은 자원 종류입니다: {type}");
            return false;
        }

        // 보유량이 소모량보다 적으면 실패
        if (_currentAmounts[type] < amount)
        {
            Debug.Log($"[ResourceManager] {type} 자원이 부족합니다. 보유: {_currentAmounts[type]}, 필요: {amount}");
            return false;
        }

        // 자원 소모
        _currentAmounts[type] -= amount;

        // 이벤트 발생: 소모 후 현재 보유량 전달
        OnResourceChanged?.Invoke(type, _currentAmounts[type]);

        return true;
    }

    /// <summary>
    /// 지정한 자원의 현재 보유량을 반환합니다.
    /// </summary>
    /// <param name="type">조회할 자원 종류</param>
    /// <returns>현재 보유량. 등록되지 않은 자원 종류이면 0을 반환합니다.</returns>
    public int GetAmount(ResourceType type)
    {
        // TryGetValue: 키가 없으면 KeyNotFoundException 대신 false를 반환하는 안전한 방법
        if (_currentAmounts.TryGetValue(type, out int amount))
            return amount;

        Debug.LogWarning($"[ResourceManager] GetAmount: 등록되지 않은 자원 종류입니다: {type}");
        return 0;
    }

    /// <summary>
    /// 지정한 자원의 최대 저장 한도를 반환합니다.
    /// </summary>
    /// <param name="type">조회할 자원 종류</param>
    /// <returns>최대 저장 한도. 등록되지 않은 자원 종류이면 0을 반환합니다.</returns>
    public int GetMaxStorage(ResourceType type)
    {
        if (_maxStorages.TryGetValue(type, out int maxStorage))
            return maxStorage;

        Debug.LogWarning($"[ResourceManager] GetMaxStorage: 등록되지 않은 자원 종류입니다: {type}");
        return 0;
    }

    /// <summary>
    /// 지정한 자원의 최대 저장 한도를 늘립니다.
    /// 창고(Warehouse) 건물이 지어질 때 호출됩니다.
    /// </summary>
    /// <param name="type">한도를 늘릴 자원 종류</param>
    /// <param name="additionalStorage">늘릴 추가 저장량</param>
    public void IncreaseMaxStorage(ResourceType type, int additionalStorage)
    {
        if (additionalStorage <= 0)
        {
            Debug.LogWarning($"[ResourceManager] IncreaseMaxStorage: 추가량은 양수여야 합니다. 입력값: {additionalStorage}");
            return;
        }

        // 등록되지 않은 자원 종류이면 무시합니다
        if (!_maxStorages.ContainsKey(type))
        {
            Debug.LogWarning($"[ResourceManager] IncreaseMaxStorage: 등록되지 않은 자원 종류입니다: {type}");
            return;
        }

        _maxStorages[type] += additionalStorage;

        Debug.Log($"[ResourceManager] {type} 최대 저장량 증가: {_maxStorages[type] - additionalStorage} → {_maxStorages[type]}");

        // 한도가 변경되었음을 UI에 알립니다 (현재 보유량은 그대로이지만 UI 갱신 필요)
        OnResourceChanged?.Invoke(type, _currentAmounts[type]);
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// 게임 시작 시 자원 딕셔너리를 초기화합니다.
    /// ResourceData 에셋에서 기본 최대 저장량을 읽어와 설정합니다.
    /// </summary>
    private void InitializeResources()
    {
        // 딕셔너리 새로 생성
        _currentAmounts = new Dictionary<ResourceType, int>();
        _maxStorages = new Dictionary<ResourceType, int>();

        // Inspector에 등록된 ResourceData가 없으면 경고
        if (_resourceDataList == null || _resourceDataList.Count == 0)
        {
            Debug.LogError("[ResourceManager] ResourceDataList가 비어있습니다! Inspector에서 ResourceData 에셋을 등록해주세요.");
            return;
        }

        // 등록된 ResourceData를 하나씩 읽어서 딕셔너리 초기화
        foreach (ResourceData data in _resourceDataList)
        {
            // null 체크: ResourceData 슬롯이 비어있을 경우를 대비합니다
            if (data == null)
            {
                Debug.LogWarning("[ResourceManager] ResourceDataList에 null 항목이 있습니다. 확인해주세요.");
                continue;
            }

            // 이미 같은 자원 타입이 등록되어 있으면 중복 방지
            if (_currentAmounts.ContainsKey(data.ResourceType))
            {
                Debug.LogWarning($"[ResourceManager] {data.ResourceType} 자원이 중복 등록되었습니다. 첫 번째 등록값을 사용합니다.");
                continue;
            }

            // 시작 시 보유량은 0, 최대 저장량은 ResourceData에서 읽어옵니다
            _currentAmounts[data.ResourceType] = 0;
            _maxStorages[data.ResourceType] = data.DefaultMaxStorage;

            Debug.Log($"[ResourceManager] 자원 초기화 완료: {data.ResourceName} (최대 저장량: {data.DefaultMaxStorage})");
        }
    }

    #endregion
}