using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 게임에 나오는 안내와 설정에서 다시 보는 가이드의 목록
/// 사용 방법
///  - 안내 에셋과 가이드 에셋을 만들면 여기에 넣는다. 같은 순간에 시작하는 안내는 위에 있는 것이 먼저 나온다.
/// </summary>
[CreateAssetMenu(fileName = "GuideDatabase", menuName = "UI/Guide/Database")]
public class CGuideDatabase : ScriptableObject
{
    #region 인스펙터
    [Tooltip("위에 있을수록 먼저 나온다")]
    [SerializeField] private List<CGuideData> _guides = new List<CGuideData>();
    [Tooltip("설정의 튜토리얼 목록에 이 순서로 보인다")]
    [SerializeField] private List<CGuideTopicData> _topics = new List<CGuideTopicData>();
    #endregion

    #region 프로퍼티
    public IReadOnlyList<CGuideData> Guides => _guides;
    public IReadOnlyList<CGuideTopicData> Topics => _topics;
    #endregion

    #region 이벤트 함수
    // 인스펙터에서 값을 바꿀 때 빈 칸과 겹친 이름을 알려 준다
    private void OnValidate()
    {
        List<string> ids = new List<string>();

        for (int i = 0; i < _guides.Count; i++)
        {
            CheckEntry(_guides[i], _guides[i] != null ? _guides[i].Id : null, "안내 " + i, ids);
        }

        ids.Clear();

        for (int i = 0; i < _topics.Count; i++)
        {
            CheckEntry(_topics[i], _topics[i] != null ? _topics[i].Id : null, "가이드 " + i, ids);
        }
    }
    #endregion

    private void CheckEntry(ScriptableObject entry, string id, string label, List<string> ids)
    {
        if (entry == null)
        {
            Debug.LogWarning("[GuideDatabase] " + label + "번 칸이 비어 있습니다.", this);
            return;
        }

        if (string.IsNullOrEmpty(id))
        {
            Debug.LogWarning("[GuideDatabase] id가 없습니다: " + entry.name, entry);
            return;
        }

        if (ids.Contains(id))
        {
            Debug.LogWarning("[GuideDatabase] id가 겹칩니다: " + id, entry);
            return;
        }

        ids.Add(id);
    }
}
