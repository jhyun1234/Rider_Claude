/// <summary>
/// [스크립트 이름]: ResourceData
/// [역할]: 각 자원(나무, 돌, 식량, 금)의 기본 정보를 담는 데이터 컨테이너
/// [사용 방법]:
///   1. 유니티 에디터에서 우클릭 > Create > ResourceGame > Resource Data 로 에셋 생성
///   2. 자원 종류별로 에셋을 하나씩 만들어 Inspector에서 정보를 입력하세요.
///   3. ResourceManager에서 이 에셋을 참조해 자원 정보를 읽어옵니다.
/// [주의사항]: ScriptableObject이므로 게임 오브젝트에 직접 붙이지 않습니다.
/// </summary>

using UnityEngine;

// CreateAssetMenu: 에디터에서 이 ScriptableObject 에셋을 쉽게 만들 수 있게 해주는 어트리뷰트
// menuName에 적은 경로가 우클릭 메뉴에 나타납니다
[CreateAssetMenu(fileName = "NewResourceData", menuName = "ResourceGame/Resource Data")]

// ScriptableObject: 게임 오브젝트와 분리된 "데이터 저장용" 클래스입니다.
// MonoBehaviour와 다르게 씬에 오브젝트로 존재하지 않고, 에셋 파일로 저장됩니다.
public class ResourceData : ScriptableObject
{
    #region Variables

    // --- 자원 기본 정보 ---

    [Header("자원 기본 정보")]

    // 이 데이터가 어떤 자원 종류인지 지정합니다 (Wood, Stone, Food, Gold 중 선택)
    [SerializeField] private ResourceType _resourceType;

    // 게임 UI에 표시될 자원 이름 (예: "나무", "돌", "식량", "금")
    [SerializeField] private string _resourceName;

    // 자원 UI 아이콘으로 사용할 이미지
    // Sprite: 2D 게임에서 이미지를 표현하는 유니티 타입
    [SerializeField] private Sprite _icon;

    [Header("저장 한도")]

    // 창고 건물이 없을 때 기본으로 저장할 수 있는 최대 수량
    // 창고를 지으면 이 값 이상으로 한도가 늘어납니다
    [SerializeField] private int _defaultMaxStorage = 200;

    // --- 외부 읽기 전용 프로퍼티 ---
    // 다른 스크립트에서 값을 '읽기'만 허용합니다. 변경은 이 스크립트 내부에서만 가능합니다.

    // 자원 종류를 외부에서 읽을 수 있도록 공개
    public ResourceType ResourceType => _resourceType;

    // 자원 이름을 외부에서 읽을 수 있도록 공개
    public string ResourceName => _resourceName;

    // 아이콘 이미지를 외부에서 읽을 수 있도록 공개
    public Sprite Icon => _icon;

    // 기본 최대 저장량을 외부에서 읽을 수 있도록 공개
    public int DefaultMaxStorage => _defaultMaxStorage;

    #endregion
}