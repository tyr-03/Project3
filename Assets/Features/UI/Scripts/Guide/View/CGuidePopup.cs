using System.Threading;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Cysharp.Threading.Tasks;

/// <summary>
/// 화면 가운데 가이드 창 (제목, 그림, 설명 줄, 확인)
/// 사용 방법
///  - GuideUI 프리팹에 있다. PlayAsync(가이드, 진행 상태, 취소 토큰)를 기다리면 확인을 누른 뒤 돌아온다.
/// </summary>
public class CGuidePopup : CGuideWindow
{
    #region 인스펙터
    [SerializeField] private TMP_Text _titleLabel;
    [SerializeField] private CGuideTopicView _topicView;
    [SerializeField] private Button _confirmButton;
    [Tooltip("창이 뜬 직후 이 시간 동안은 누른 것을 받지 않는다")]
    [SerializeField] private float _ignoreSeconds = 0.5f;
    [Tooltip("자동 넘기기를 켰을 때 보여 주는 시간")]
    [SerializeField] private float _autoSeconds = 8f;
    #endregion

    #region 내부 변수
    private float _ignoreUntil;
    private bool _isConfirmed;
    #endregion

    #region 이벤트 함수
    protected override void Awake()
    {
        base.Awake();

        #region NullCheck
        if (_titleLabel == null || _topicView == null || _confirmButton == null)
        {
            Debug.LogError("[GuidePopup] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        _confirmButton.onClick.AddListener(OnClickConfirm);
    }
    #endregion

    /// <summary>
    /// 가이드를 띄우고 확인을 기다린다. 닫기는 부른 쪽이 Close로 한다.
    /// </summary>
    public async UniTask PlayAsync(CGuideTopicData topic, CGuideContext context, CancellationToken token)
    {
        _titleLabel.text = topic.Title;
        _topicView.Show(topic);
        _isConfirmed = false;
        _ignoreUntil = Time.unscaledTime + _ignoreSeconds;

        OpenGuide(_confirmButton.gameObject, true);
        context.BeginWait();

        while (!_isConfirmed && !(context.IsAutoAdvance && context.WaitSeconds >= _autoSeconds))
        {
            await UniTask.Yield(PlayerLoopTiming.Update, token);
        }
    }

    public void Close()
    {
        CloseGuide();
    }

    private void OnClickConfirm()
    {
        if (Time.unscaledTime >= _ignoreUntil)
        {
            _isConfirmed = true;
        }
    }
}
