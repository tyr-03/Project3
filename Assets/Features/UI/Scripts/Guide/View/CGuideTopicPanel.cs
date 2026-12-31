using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 설정의 튜토리얼 화면. 본 가이드를 다시 보여 준다.
/// 사용 방법
///  - UISettingsBundle 프리팹에 있다. CSettingsMenu가 Open()과 Close()를 부른다.
/// </summary>
public class CGuideTopicPanel : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private CGuideDatabase _database;
    [SerializeField] private CGuideTopicRow _rowTemplate;   // 꺼 둔 원본 줄. 같은 부모에 복사한다
    [SerializeField] private CGuideTopicView _topicView;
    #endregion

    #region 내부 변수
    private readonly List<CGuideTopicRow> _rows = new List<CGuideTopicRow>();
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_database == null || _rowTemplate == null || _topicView == null)
        {
            Debug.LogError("[GuideTopicPanel] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
        }
        #endregion
    }
    #endregion

    public void Open()
    {
        gameObject.SetActive(true);
        DrawRows();
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }

    private void DrawRows()
    {
        int count = 0;

        for (int i = 0; i < _database.Topics.Count; i++)
        {
            CGuideTopicData topic = _database.Topics[i];

            if (topic != null && CGuideRecord.HasSeenTopic(topic.Id))
            {
                GetRow(count).Setup(topic, HandleRowChosen);
                count++;
            }
        }

        for (int i = count; i < _rows.Count; i++)
        {
            _rows[i].gameObject.SetActive(false);
        }

        LinkRows(count);
        _topicView.gameObject.SetActive(count > 0);

        if (count > 0)
        {
            HandleRowChosen(_rows[0]);
            CUISelection.Select(_rows[0].gameObject);
        }
    }

    private CGuideTopicRow GetRow(int index)
    {
        if (index == _rows.Count)
        {
            _rows.Add(Instantiate(_rowTemplate, _rowTemplate.transform.parent));
        }

        _rows[index].gameObject.SetActive(true);
        return _rows[index];
    }

    // 방향 입력으로 보이는 줄 사이를 위아래로 옮겨 다니게 잇는다
    private void LinkRows(int count)
    {
        for (int i = 0; i < count; i++)
        {
            Selectable up = i > 0 ? _rows[i - 1].Button : null;
            Selectable down = i < count - 1 ? _rows[i + 1].Button : null;
            _rows[i].Button.navigation = CUINavigation.Make(up, down, null, null);
        }
    }

    private void HandleRowChosen(CGuideTopicRow chosen)
    {
        _topicView.Show(chosen.Topic);

        for (int i = 0; i < _rows.Count; i++)
        {
            _rows[i].SetChosen(_rows[i] == chosen);
        }
    }
}
