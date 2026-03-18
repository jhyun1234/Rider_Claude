/// <summary>
/// [스크립트 이름]: GameManager
/// [역할]: 게임 전체의 흐름을 관리하는 최상위 매니저입니다.
///         게임 속도 조절(1배속/2배속/일시정지)과 게임 시작 시 초기화를 담당합니다.
/// [사용 방법]:
///   1. 씬에 빈 게임 오브젝트를 만들고 이름을 "GameManager"로 변경하세요.
///   2. 이 스크립트를 해당 오브젝트에 붙입니다.
///   3. 게임 속도 버튼 UI에서 GameManager.Instance.SetGameSpeed(...) 를 호출하세요.
/// [주의사항]:
///   - 씬에 반드시 하나만 존재해야 합니다 (싱글턴).
///   - ResourceManager도 씬에 함께 있어야 합니다.
/// </summary>

using System;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    #region Variables

    // --- 싱글턴 ---
    // 어디서든 GameManager.Instance.SetGameSpeed() 처럼 접근 가능합니다
    public static GameManager Instance { get; private set; }

    // --- 게임 속도 상수 ---
    // 매직 넘버(의미 없는 숫자)를 직접 쓰지 않고 이름 있는 상수로 정의합니다
    private const float SPEED_PAUSED = 0f;    // 일시정지: 시간이 멈춤
    private const float SPEED_NORMAL = 1f;    // 1배속: 정상 속도
    private const float SPEED_FAST   = 2f;    // 2배속: 2배 빠름

    // --- 게임 속도 상태 ---
    // GameSpeed: 현재 게임 속도를 나타내는 열거형
    // 숫자 대신 이름으로 구분해 코드 가독성을 높입니다
    public enum GameSpeed
    {
        Paused, // 일시정지
        Normal, // 1배속
        Fast    // 2배속
    }

    // 현재 게임 속도 상태 (외부에서 읽기만 가능)
    public GameSpeed CurrentSpeed { get; private set; } = GameSpeed.Normal;

    // --- 이벤트 ---
    // 게임 속도가 변경될 때 발생하는 이벤트
    // UI 버튼 등이 이 이벤트를 구독해 현재 속도를 표시할 수 있습니다
    public event Action<GameSpeed> OnGameSpeedChanged;

    #endregion

    #region Unity Lifecycle

    private void Awake()
    {
        // --- 싱글턴 초기화 ---
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning($"[GameManager] 씬에 GameManager가 이미 존재합니다. 중복 오브젝트를 제거합니다: {gameObject.name}");
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // 씬이 바뀌어도 GameManager는 파괴되지 않습니다
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        // 게임 시작 시 초기화
        InitializeGame();
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// 게임을 일시정지합니다.
    /// Time.timeScale을 0으로 설정해 모든 Update, 코루틴, 물리 연산이 멈춥니다.
    /// </summary>
    public void PauseGame()
    {
        SetGameSpeed(GameSpeed.Paused);
    }

    /// <summary>
    /// 게임을 1배속(정상 속도)으로 실행합니다.
    /// </summary>
    public void SetNormalSpeed()
    {
        SetGameSpeed(GameSpeed.Normal);
    }

    /// <summary>
    /// 게임을 2배속으로 실행합니다.
    /// 자원 생산 코루틴 등 모든 시간 기반 처리가 2배 빠르게 진행됩니다.
    /// </summary>
    public void SetFastSpeed()
    {
        SetGameSpeed(GameSpeed.Fast);
    }

    /// <summary>
    /// 게임 속도를 직접 지정합니다.
    /// UI 버튼에서 원하는 속도를 골라 호출할 때 사용합니다.
    /// </summary>
    /// <param name="speed">설정할 게임 속도 (Paused / Normal / Fast)</param>
    public void SetGameSpeed(GameSpeed speed)
    {
        // 이미 같은 속도라면 아무것도 하지 않습니다 (불필요한 이벤트 방지)
        if (CurrentSpeed == speed)
            return;

        CurrentSpeed = speed;

        // GameSpeed 열거형에 따라 Time.timeScale 값을 설정합니다
        // Time.timeScale: 유니티에서 게임 시간의 흐름 속도를 조절하는 변수
        //   0 = 완전 정지, 1 = 정상 속도, 2 = 2배 빠름
        switch (speed)
        {
            case GameSpeed.Paused:
                Time.timeScale = SPEED_PAUSED;
                break;

            case GameSpeed.Normal:
                Time.timeScale = SPEED_NORMAL;
                break;

            case GameSpeed.Fast:
                Time.timeScale = SPEED_FAST;
                break;

            // 정의되지 않은 속도가 들어왔을 때 기본값(1배속)으로 처리합니다
            default:
                Debug.LogWarning($"[GameManager] 알 수 없는 게임 속도: {speed}. 1배속으로 설정합니다.");
                Time.timeScale = SPEED_NORMAL;
                break;
        }

        Debug.Log($"[GameManager] 게임 속도 변경: {speed} (timeScale = {Time.timeScale})");

        // 속도 변경 이벤트 발생: 구독한 UI 버튼 등이 현재 속도를 표시할 수 있습니다
        OnGameSpeedChanged?.Invoke(CurrentSpeed);
    }

    #endregion

    #region Private Methods

    /// <summary>
    /// 게임 시작 시 초기 상태를 설정합니다.
    /// </summary>
    private void InitializeGame()
    {
        // 게임 시작 시 1배속으로 시작합니다
        // Time.timeScale이 이전 씬에서 바뀌었을 경우를 대비해 명시적으로 리셋합니다
        Time.timeScale = SPEED_NORMAL;
        CurrentSpeed = GameSpeed.Normal;

        Debug.Log("[GameManager] 게임 초기화 완료. 1배속으로 시작합니다.");
    }

    #endregion
}