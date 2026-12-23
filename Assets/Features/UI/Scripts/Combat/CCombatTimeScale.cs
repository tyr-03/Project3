using UnityEngine;

#region 상세 설명
/*
[배속과 일시정지를 한 곳에서]
- 배속과 일시정지는 둘 다 Time.timeScale을 바꾼다. 따로 바꾸면 서로 덮어쓰므로 Time.timeScale은 이 클래스만 바꾼다.
- 일시정지 중이면 0, 아니면 배속 값이다. 그래서 x2에서 멈췄다 풀면 x2로 돌아간다.
- 전투 로직(적, 투사체, 스킬 쿨타임, 애니메이션)은 Time.deltaTime·Time.time 기준이라 같이 빨라진다.
  결과 창·확인 창·일시정지 메뉴는 Time.unscaledDeltaTime 기준이라 실제 시간 그대로다.
- 효과음은 Time.timeScale의 영향을 받지 않아 원래 속도로 나고, 나는 횟수만 늘어난다.

[씬 전환]
- 씬 전환(CSceneManager)은 로딩하는 동안 Time.timeScale을 0으로 두었다가 끝나면 1로 되돌린다.
  그래서 전투 HUD(CCombatControlBar)가 로딩이 끝난 뒤 저장된 배속으로 SetSpeed를 부른다.
- 캠프로 돌아갈 때는 씬을 부르기 전에 Clear로 보통 속도로 되돌린다. 그래서 페이드가 배속 영향 없이 진행된다.
- SetPaused와 Clear는 상태가 바뀔 때만 Time.timeScale을 바꾼다.
  전투 씬이 내려갈 때 일시정지 해제(CPauseTimeScale)와 Clear(CCombatControlBar)가 다시 불려도,
  씬 매니저가 로딩 중에 둔 0을 덮어쓰지 않게 하기 위해서다.
*/
#endregion
/// <summary>
/// 전투의 게임 속도(Time.timeScale)를 배속과 일시정지에 맞춰 정한다.
/// 사용 방법
///  - 배속: CCombatTimeScale.SetSpeed(배속 값), 일시정지: CCombatTimeScale.SetPaused(멈춤 여부)
///  - 전투를 떠날 때 Clear()로 보통 속도로 되돌린다.
/// </summary>
public static class CCombatTimeScale
{
    #region 상수
    public const float NormalSpeed = 1.0f;
    private const float PausedScale = 0.0f;
    #endregion

    #region 내부 변수
    private static float _speed = NormalSpeed;   // 일시정지가 아닐 때의 배속
    private static bool _isPaused;              // 일시정지 메뉴가 열려 있는지
    #endregion

    #region 프로퍼티
    public static float Speed => _speed;
    public static bool IsPaused => _isPaused;
    #endregion

    /// <summary>
    /// 배속을 정한다. 일시정지 중이면 값만 기억하고, 풀릴 때 적용된다.
    /// </summary>
    /// <param name="speed">배속 값 (1 = 보통)</param>
    public static void SetSpeed(float speed)
    {
        _speed = Mathf.Max(NormalSpeed, speed);
        Apply();
    }

    /// <summary>
    /// 일시정지 여부를 정한다. 멈추면 0, 풀면 배속 값으로 돌아간다.
    /// </summary>
    /// <param name="isPaused">멈출지 여부</param>
    public static void SetPaused(bool isPaused)
    {
        // 이미 같은 상태면 그대로 둔다
        if (_isPaused == isPaused)
        {
            return;
        }

        _isPaused = isPaused;
        Apply();
    }

    /// <summary>
    /// 배속과 일시정지를 풀고 보통 속도로 되돌린다. (전투를 떠날 때)
    /// </summary>
    public static void Clear()
    {
        // 이미 보통 속도면 그대로 둔다
        if (_speed == NormalSpeed && !_isPaused)
        {
            return;
        }

        _speed = NormalSpeed;
        _isPaused = false;
        Apply();
    }

    // 일시정지면 0, 아니면 배속 값
    private static void Apply()
    {
        Time.timeScale = _isPaused ? PausedScale : _speed;
    }
}
