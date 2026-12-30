using System.Collections.Generic;
using UnityEngine;

#region 상세 설명
/*
PlayerPrefs에 id를 이어 붙인 글자 하나로 저장한다. (예: camp_first|summon)
매 프레임 확인하므로 처음 한 번만 읽어 목록으로 들고 있는다.
세이브 파일과 따로 저장되므로 새 게임을 시작할 때 Clear로 함께 지운다.
*/
#endregion
/// <summary>
/// 어떤 안내와 가이드를 봤는지 기억한다.
/// 사용 방법
///  - 안내: HasSeenGuide / MarkGuideSeen, 가이드: HasSeenTopic / MarkTopicSeen. 새 게임에서는 Clear를 부른다.
/// </summary>
public static class CGuideRecord
{
    #region 상수
    private const string GuideKey = "UI_GuideSeen";
    private const string TopicKey = "UI_GuideTopicSeen";
    private const char Separator = '|';
    #endregion

    #region 내부 변수
    private static List<string> _guides;    // 처음 쓸 때 읽음
    private static List<string> _topics;
    #endregion

    // 게임 시작 때 다시 읽도록 비우기
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Init()
    {
        _guides = null;
        _topics = null;
    }

    public static bool HasSeenGuide(string id)
    {
        return GetList(ref _guides, GuideKey).Contains(id);
    }

    public static void MarkGuideSeen(string id)
    {
        Mark(GetList(ref _guides, GuideKey), GuideKey, id);
    }

    public static bool HasSeenTopic(string id)
    {
        return GetList(ref _topics, TopicKey).Contains(id);
    }

    public static void MarkTopicSeen(string id)
    {
        Mark(GetList(ref _topics, TopicKey), TopicKey, id);
    }

    /// <summary>
    /// 본 기록을 모두 지운다. (새 게임)
    /// </summary>
    public static void Clear()
    {
        PlayerPrefs.DeleteKey(GuideKey);
        PlayerPrefs.DeleteKey(TopicKey);
        PlayerPrefs.Save();
        Init();
    }

    private static List<string> GetList(ref List<string> list, string key)
    {
        if (list == null)
        {
            list = new List<string>(PlayerPrefs.GetString(key, string.Empty).Split(Separator));
        }

        return list;
    }

    private static void Mark(List<string> list, string key, string id)
    {
        if (string.IsNullOrEmpty(id) || list.Contains(id))
        {
            return;
        }

        list.Add(id);
        PlayerPrefs.SetString(key, string.Join(Separator.ToString(), list));
        PlayerPrefs.Save();
    }
}
