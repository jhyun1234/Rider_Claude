/// <summary>
/// [스크립트 이름]: ResourceType
/// [역할]: 게임에서 사용하는 자원의 종류를 정의하는 열거형(enum)
/// [사용 방법]: 자원을 구분할 때 ResourceType.Wood 처럼 사용합니다.
///             예) ResourceType.Wood, ResourceType.Stone, ResourceType.Food, ResourceType.Gold
/// </summary>

// enum은 "선택지 목록"을 만드는 데이터 타입입니다.
// 숫자 대신 이름으로 자원 종류를 표현할 수 있어 코드가 훨씬 읽기 쉬워집니다.
// 예) 1 대신 ResourceType.Wood 로 나무를 표현
public enum ResourceType
{
    Wood,   // 나무 - 벌목장에서 생산
    Stone,  // 돌   - 채석장에서 생산
    Food,   // 식량 - 농장에서 생산
    Gold    // 금   - 시장에서 획득 가능
}