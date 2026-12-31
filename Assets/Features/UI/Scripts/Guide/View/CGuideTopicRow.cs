using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 설정 튜토리얼 목록의 한 줄
/// 사용 방법
///  - 목록(CGuideTopicPanel)이 Setup으로 채운다. 커서가 오면 넘겨받은 함수를 부른다.
/// </summary>
[RequireComponent(typeof(Button))]
public class CGuideTopicRow : MonoBehaviour, ISelectHandler
{
    #region 인스펙터
    [SerializeField] private TMP_Text _label;
    [SerializeField] private CUIRowStateView _stateView;
    #endregion

    #region 내부 변수
    private Action<CGuideTopicRow> _onChosen;
    #endregion

    #region 프로퍼티
    public CGuideTopicData Topic { get; private set; }
    public Button Button { get; private set; }
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_label == null || _stateView == null)
        {
            Debug.LogError("[GuideTopicRow] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
        }
        #endregion

        Button = GetComponent<Button>();
    }
    #endregion

    public void Setup(CGuideTopicData topic, Action<CGuideTopicRow> onChosen)
    {
        Topic = topic;
        _label.text = topic.Title;
        _onChosen = onChosen;
    }

    /// <summary>
    /// 지금 내용을 보고 있는 줄로 표시할지 정한다.
    /// </summary>
    public void SetChosen(bool isChosen)
    {
        _stateView.SetNotice(isChosen);
    }

    public void OnSelect(BaseEventData eventData)
    {
        _onChosen?.Invoke(this);
    }
}
