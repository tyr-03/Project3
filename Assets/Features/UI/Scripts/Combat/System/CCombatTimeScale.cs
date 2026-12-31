using System.Collections.Generic;
using UnityEngine;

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
