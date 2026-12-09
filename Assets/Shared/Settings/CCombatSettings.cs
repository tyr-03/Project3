using UnityEngine;

/// <summary>
/// 전투 설정(자동 진행) 값을 PlayerPrefs에 기록한다. 디스크 저장은 Save()로 한 번에 한다.
/// - 대기 시간은 AutoAdvanceDelays(즉시, 5초, 10초) 중 하나이며 기본값은 5초이다.
/// TODO: 스테이지 진행 로직(전투 담당)이 승리 시 Features\UI\Scripts\Combat\CStageClearPanel.ShowVictory()를 부르도록 연결한다.
/// </summary>
public static class CCombatSettings
{
    #region 상수
    public static readonly int[] AutoAdvanceDelays = { 0, 5, 10 };

    private const string AutoAdvanceKey = "UI_AutoAdvance";
    private const string AutoAdvanceDelayKey = "UI_AutoAdvanceDelay";
    private const int DefaultAutoAdvanceDelay = 5;
    #endregion

    #region 프로퍼티
    public static bool AutoAdvance
    {
        get 
        {
            return PlayerPrefs.GetInt(AutoAdvanceKey, 1) == 1;
        }
        set 
        { 
            PlayerPrefs.SetInt(AutoAdvanceKey, value ? 1 : 0);
        }
    }

    /// <summary>
    /// 승리 후 다음 스테이지로 넘어가기까지의 시간(초). 0이면 바로 넘어간다.
    /// 목록에 없는 값(예전에 저장한 1~10초 등)은 가장 가까운 값으로 맞춘다.
    /// </summary>
    public static int AutoAdvanceDelay
    {
        get 
        {
            return FindNearestDelay(PlayerPrefs.GetInt(AutoAdvanceDelayKey, DefaultAutoAdvanceDelay));
        }
        set
        {
            PlayerPrefs.SetInt(AutoAdvanceDelayKey, FindNearestDelay(value));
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

    private static int FindNearestDelay(int seconds)
    {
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
