using System.Collections.Generic;
using UnityEngine;

#region 상세 설명
/*
[배속과 일시정지를 한 곳에서]
- 배속과 일시정지는 둘 다 Time.timeScale을 바꾼다. 따로 바꾸면 서로 덮어쓰므로 Time.timeScale은 이 클래스만 바꾼다.
- 일시정지 중이면 0, 아니면 배속 값이다. 그래서 x2에서 멈췄다 풀면 x2로 돌아간다.
- 멈추는 곳이 여럿(일시정지 메뉴, 안내 창)이라 누가 멈췄는지 목록으로 센다. 하나라도 남아 있으면 멈춰 있다.
  그래서 안내로 멈춘 동안 일시정지 메뉴를 열었다 닫아도 게임이 풀리지 않는다.
- 전투 로직(적, 투사체, 스킬 쿨타임, 애니메이션)은 Time.deltaTime, Time.time 기준이라 같이 빨라진다.
  결과 창, 확인 창, 일시정지 메뉴는 Time.unscaledDeltaTime 기준이라 실제 시간 그대로다.
- 효과음은 Time.timeScale의 영향을 받지 않아 원래 속도로 나고, 나는 횟수만 늘어난다.

[씬 전환]
- 씬 전환(CSceneManager)은 로딩하는 동안 Time.timeScale을 0으로 두었다가 끝나면 1로 되돌린다.
  그래서 전투 HUD(CCombatControlBar)가 로딩이 끝난 뒤 저장된 배속으로 SetSpeed를 부른다.
- 캠프로 돌아갈 때는 씬을 부르기 전에 Clear로 보통 속도로 되돌린다. 그래서 페이드가 배속 영향 없이 진행된다.
- AddPause, RemovePause, Clear는 상태가 바뀔 때만 Time.timeScale을 바꾼다.
  전투 씬이 내려갈 때 일시정지 해제(CPauseTimeScale)와 Clear(CCombatControlBar)가 다시 불려도,
  씬 매니저가 로딩 중에 둔 0을 덮어쓰지 않게 하기 위해서다.
*/
#endregion
/// <summary>
/// 전투의 게임 속도(Time.timeScale)를 배속과 일시정지에 맞춰 정한다.
/// 사용 방법
///  - 배속: CCombatTimeScale.SetSpeed(배속 값), 멈춤: AddPause(this), 풀기: RemovePause(this). 꺼질 때 꼭 푼다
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
    private static readonly List<MonoBehaviour> _pausers = new List<MonoBehaviour>();   // 지금 게임을 멈춘 쪽
    #endregion

    #region 프로퍼티
    public static float Speed => _speed;
    public static bool IsPaused => _pausers.Count > 0;
    #endregion

    // 게임 시작 때 비우기
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Init()
    {
        _speed = NormalSpeed;
        _pausers.Clear();
    }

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
    /// 게임을 멈춘다. 이미 이쪽에서 멈췄으면 아무것도 하지 않는다.
    /// </summary>
    /// <param name="pauser">멈추는 쪽 (보통 this)</param>
    public static void AddPause(MonoBehaviour pauser)
    {
        if (_pausers.Contains(pauser))
        {
            return;
        }

        _pausers.Add(pauser);

        if (_pausers.Count == 1)
        {
            Apply();
        }
    }

    /// <summary>
    /// 이쪽에서 멈춘 것을 푼다. 멈춘 쪽이 더 없으면 배속 값으로 돌아간다.
    /// </summary>
    /// <param name="pauser">멈췄던 쪽 (보통 this)</param>
    public static void RemovePause(MonoBehaviour pauser)
    {
        if (_pausers.Remove(pauser) && _pausers.Count == 0)
        {
            Apply();
        }
    }

    /// <summary>
    /// 배속과 일시정지를 풀고 보통 속도로 되돌린다. (전투를 떠날 때)
    /// </summary>
    public static void Clear()
    {
        // 이미 보통 속도면 그대로 둔다
        if (_speed == NormalSpeed && !IsPaused)
        {
            return;
        }

        _speed = NormalSpeed;
        _pausers.Clear();
        Apply();
    }

    // 일시정지면 0, 아니면 배속 값
    private static void Apply()
    {
        Time.timeScale = IsPaused ? PausedScale : _speed;
    }
}
