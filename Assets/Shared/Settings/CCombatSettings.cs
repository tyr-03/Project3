using System;
using UnityEngine;

/// <summary>
/// 전투 설정(승리 후 자동 진행 켜기와 끄기, 대기 시간, 배속, AUTO, 튜토리얼 자동 넘기기) 값을 기록하고 읽는다.
/// 사용 방법
///  - 값 읽기, 쓰기: CCombatSettings.AutoAdvance (bool), AutoAdvanceDelay (초, 고를 수 있는 값은 AutoAdvanceDelays), BattleSpeed (배속),
///    AutoCast (스킬 자동 사용), GuideAutoAdvance (튜토리얼 자동 넘기기)
///  - 값이 바뀌면 OnChanged가 온다. 지금 받는 곳: CCombatUIBinder (전투 매니저에 넘김)
///  - 디스크 저장은 Save(). (전투 설정 패널이 닫힐 때 부름)
///  - 모든 값을 기본값으로 되돌릴 때는 ResetAll(). (새 게임)
/// </summary>
public static class CCombatSettings
{
    #region 상수
    // 고를 수 있는 자동 진행 대기 시간(초). 0은 즉시
    public static readonly int[] AutoAdvanceDelays = { 0, 5, 10 };

    // PlayerPrefs 저장 키
    private const string AutoAdvanceKey = "UI_AutoAdvance";
    private const string AutoAdvanceDelayKey = "UI_AutoAdvanceDelay";
    private const int DefaultAutoAdvanceDelay = 5;
    private const string BattleSpeedKey = "UI_BattleSpeed";
    private const string AutoCastKey = "UI_AutoCast";
    private const string GuideAutoAdvanceKey = "UI_GuideAutoAdvance";
    private const float MinBattleSpeed = 1.0f;
    private const float MaxBattleSpeed = 2.0f;
    #endregion

    #region 이벤트
    // 자동 진행, 대기 시간이 바뀌었을 때 (static 이벤트라 구독한 쪽이 꺼질 때 꼭 -= 해야 한다)
    public static event Action OnChanged;
    #endregion

    #region 프로퍼티
    // 승리 후 다음 스테이지로 자동 진행 여부 (기본 켜짐)
    public static bool AutoAdvance
    {
        get
        {
            // bool 대신 1 / 0으로 저장
            return PlayerPrefs.GetInt(AutoAdvanceKey, 1) == 1;
        }
        set
        {
            PlayerPrefs.SetInt(AutoAdvanceKey, value ? 1 : 0);
            OnChanged?.Invoke();
        }
    }

    // 자동 진행까지의 대기 시간(초). 0이면 즉시, 목록에 없는 값은 가장 가까운 값으로
    public static int AutoAdvanceDelay
    {
        get
        {
            return FindNearestDelay(PlayerPrefs.GetInt(AutoAdvanceDelayKey, DefaultAutoAdvanceDelay));
        }
        set
        {
            // 저장할 때도 목록 값으로 맞춤
            PlayerPrefs.SetInt(AutoAdvanceDelayKey, FindNearestDelay(value));
            OnChanged?.Invoke();
        }
    }

    // 전투 배속 (1 = 보통, 2 = 2배). 범위를 벗어난 값은 1~2로 맞춤
    public static float BattleSpeed
    {
        get
        {
            return Mathf.Clamp(PlayerPrefs.GetFloat(BattleSpeedKey, MinBattleSpeed), MinBattleSpeed, MaxBattleSpeed);
        }
        set
        {
            PlayerPrefs.SetFloat(BattleSpeedKey, Mathf.Clamp(value, MinBattleSpeed, MaxBattleSpeed));
            OnChanged?.Invoke();
        }
    }

    // 스킬 자동 사용(AUTO)을 켜 두었는지 (기본 꺼짐)
    public static bool AutoCast
    {
        get
        {
            return PlayerPrefs.GetInt(AutoCastKey, 0) == 1;
        }
        set
        {
            PlayerPrefs.SetInt(AutoCastKey, value ? 1 : 0);
            OnChanged?.Invoke();
        }
    }

    // 전투에서 나오는 튜토리얼을 누르지 않아도 넘길지 (기본 꺼짐)
    public static bool GuideAutoAdvance
    {
        get
        {
            return PlayerPrefs.GetInt(GuideAutoAdvanceKey, 0) == 1;
        }
        set
        {
            PlayerPrefs.SetInt(GuideAutoAdvanceKey, value ? 1 : 0);
            OnChanged?.Invoke();
        }
    }
    #endregion

    /// <summary>
    /// 기록해 둔 값을 디스크에 저장한다.
    /// </summary>
    public static void Save()
    {
        PlayerPrefs.Save();
    }

    /// <summary>
    /// 모든 전투 설정을 기본값으로 되돌리고 디스크에 저장한다. (새 게임)
    /// </summary>
    public static void ResetAll()
    {
        // 저장값이 없으면 각 프로퍼티가 기본값을 돌려준다
        PlayerPrefs.DeleteKey(AutoAdvanceKey);
        PlayerPrefs.DeleteKey(AutoAdvanceDelayKey);
        PlayerPrefs.DeleteKey(BattleSpeedKey);
        PlayerPrefs.DeleteKey(AutoCastKey);
        PlayerPrefs.DeleteKey(GuideAutoAdvanceKey);
        Save();
        OnChanged?.Invoke();
    }

    /// <summary>
    /// AutoAdvanceDelays 중 seconds와 가장 가까운 값을 찾는다. (예: 7 → 5, 8 → 10)
    /// </summary>
    private static int FindNearestDelay(int seconds)
    {
        // 첫 값을 기준으로 더 가까운 값을 찾음
        int nearest = AutoAdvanceDelays[0];

        for (int i = 1; i < AutoAdvanceDelays.Length; i++)
        {
            if (Mathf.Abs(AutoAdvanceDelays[i] - seconds) < Mathf.Abs(nearest - seconds))
            {
                nearest = AutoAdvanceDelays[i];
            }
        }

        return nearest;
    }
}
