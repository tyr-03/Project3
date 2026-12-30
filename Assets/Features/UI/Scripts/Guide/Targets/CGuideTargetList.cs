using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 지금 화면에 있는 안내 대상(CGuideTarget)의 목록
/// 사용 방법
///  - 이름표(CGuideTargetData)로 Find, IsVisible, WasPressedAfter를 부른다. 등록은 CGuideTarget이 스스로 한다.
/// </summary>
public static class CGuideTargetList
{
    #region 내부 변수
    private static readonly List<CGuideTarget> _targets = new List<CGuideTarget>();
    #endregion

    // 게임 시작 때 목록 비우기
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Init()
    {
        _targets.Clear();
    }

    public static void Add(CGuideTarget target)
    {
        if (!_targets.Contains(target))
        {
            _targets.Add(target);
        }
    }

    public static void Remove(CGuideTarget target)
    {
        _targets.Remove(target);
    }

    /// <summary>
    /// 켜져 있는 대상 중 그 이름표가 붙은 것. 없으면 null
    /// </summary>
    public static CGuideTarget Find(CGuideTargetData data)
    {
        if (data == null)
        {
            return null;
        }

        for (int i = 0; i < _targets.Count; i++)
        {
            if (_targets[i].Data == data)
            {
                return _targets[i];
            }
        }

        return null;
    }

    public static bool IsVisible(CGuideTargetData data)
    {
        CGuideTarget target = Find(data);
        return target != null && target.IsVisible;
    }

    /// <summary>
    /// 그 시각(Time.unscaledTime) 뒤에 눌린 적이 있는지
    /// </summary>
    public static bool WasPressedAfter(CGuideTargetData data, float time)
    {
        CGuideTarget target = Find(data);
        return target != null && target.LastPressedTime >= time;
    }
}
