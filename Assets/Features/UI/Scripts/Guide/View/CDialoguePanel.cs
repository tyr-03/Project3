using System.Threading;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Cysharp.Threading.Tasks;

#region 상세 설명
/*
- 사람은 자리(왼쪽, 오른쪽)마다 한 명씩 보인다. 말하지 않는 사람은 어둡게 남는다.
- 대사 묶음에 두 자리가 모두 나오면 글 칸을 좁혀 양쪽 그림 사이에 둔다. 한 자리만 나오면 넓게 쓴다.
- 오른쪽 사람이 말할 때는 이름 칸과 글을 오른쪽에 맞춘다. 이름 칸은 이름 길이만큼만 넓어지고, 말하는 사람이 없으면 감춘다.
- 대사가 나오는 동안 전투 HUD(_hiddenGroups)를 감춘다. 일시정지 메뉴도 닫힐 때 HUD를 다시 보이게 하므로,
  대사가 끝날 때까지는 매 프레임 맨 마지막(LateUpdate)에 다시 감춘다. 캠프에는 감출 것이 없어 목록을 비워 둔다.
- 화면 전체를 덮은 투명한 버튼이 클릭과 확인 입력을 받아 다음 대사로 넘긴다.
*/
#endregion
/// <summary>
/// 아래쪽 대사창. 대사를 한 줄씩 보여 주고 누르면 넘어간다.
/// 사용 방법
///  - GuideUI 프리팹에 있다. PlayAsync(대사, 진행 상태, 취소 토큰)를 기다리면 끝까지 넘긴 뒤 돌아온다.
/// </summary>
public class CDialoguePanel : CGuideWindow
{
    #region 인스펙터
    [SerializeField] private Button _nextButton;
    [SerializeField] private Image _leftPortrait;
    [SerializeField] private Image _rightPortrait;
    [SerializeField] private RectTransform _textArea;       // 이름과 글을 담은 칸
    [SerializeField] private RectTransform _namePlate;      // 이름 뒤의 칸
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _textLabel;

    [Header("글 칸")]
    [Tooltip("혼자 말할 때 너비")]
    [SerializeField] private float _wideWidth = 1008f;
    [Tooltip("두 사람이 말할 때 너비")]
    [SerializeField] private float _narrowWidth = 704f;
    [Tooltip("그림이 있는 쪽 가장자리부터 글까지")]
    [SerializeField] private float _textInset = 368f;

    [Tooltip("이름 칸에서 이름을 뺀 너비 (양옆 여백의 합)")]
    [SerializeField] private float _namePadding = 48f;

    [Header("그 밖")]
    [Tooltip("대사가 나오는 동안 감출 화면 (전투 HUD 등). 없으면 비워 둔다")]
    [SerializeField] private CanvasGroup[] _hiddenGroups;
    [SerializeField] private Color _silentColor = Color.gray;       // 말하지 않는 사람 그림에 곱하는 색
    [Tooltip("창이 뜬 직후 이 시간 동안은 누른 것을 받지 않는다")]
    [SerializeField] private float _ignoreSeconds = 0.25f;
    [Tooltip("자동 넘기기를 켰을 때 한 줄을 보여 주는 시간")]
    [SerializeField] private float _autoSeconds = 4f;
    #endregion

    #region 내부 변수
    private float _ignoreUntil;
    private bool _isNextRequested;
    #endregion

    #region 이벤트 함수
    protected override void Awake()
    {
        base.Awake();

        #region NullCheck
        if (_nextButton == null || _leftPortrait == null || _rightPortrait == null
            || _textArea == null || _namePlate == null || _nameLabel == null || _textLabel == null)
        {
            Debug.LogError("[DialoguePanel] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        _nextButton.onClick.AddListener(OnClickNext);
    }

    protected override void OnDisable()
    {
        Close();
        base.OnDisable();
    }

    private void LateUpdate()
    {
        if (IsOpen)
        {
            SetHiddenAlpha(0f);
        }
    }
    #endregion

    /// <summary>
    /// 대사를 처음부터 끝까지 보여 준다. 닫기는 부른 쪽이 Close로 한다.
    /// </summary>
    public async UniTask PlayAsync(CDialogueData dialogue, CGuideContext context, CancellationToken token)
    {
        PrepareSpeakers(dialogue);
        OpenGuide(_nextButton.gameObject, true);
        _ignoreUntil = Time.unscaledTime + _ignoreSeconds;

        for (int i = 0; i < dialogue.Lines.Count; i++)
        {
            DrawLine(dialogue.Lines[i]);
            _isNextRequested = false;
            context.BeginWait();

            while (!_isNextRequested && !(context.IsAutoAdvance && context.WaitSeconds >= _autoSeconds))
            {
                await UniTask.Yield(PlayerLoopTiming.Update, token);
            }
        }
    }

    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        SetHiddenAlpha(1f);
        CloseGuide();
    }

    private void OnClickNext()
    {
        if (Time.unscaledTime >= _ignoreUntil)
        {
            _isNextRequested = true;
        }
    }

    // 나오는 자리를 먼저 세어 글 칸 너비를 정하고, 자리마다 처음 말할 사람을 어둡게 세워 둔다
    private void PrepareSpeakers(CDialogueData dialogue)
    {
        _leftPortrait.gameObject.SetActive(false);
        _rightPortrait.gameObject.SetActive(false);

        for (int i = 0; i < dialogue.Lines.Count; i++)
        {
            CDialogueData.DialogueLine line = dialogue.Lines[i];

            if (line.speaker == null)
            {
                continue;
            }

            Image portrait = GetPortrait(line.speaker.Side);

            if (!portrait.gameObject.activeSelf)
            {
                portrait.gameObject.SetActive(true);
                portrait.sprite = line.speaker.GetCard(line.expression);
                portrait.color = _silentColor;
            }
        }

        bool isPair = _leftPortrait.gameObject.activeSelf && _rightPortrait.gameObject.activeSelf;
        _textArea.sizeDelta = new Vector2(isPair ? _narrowWidth : _wideWidth, _textArea.sizeDelta.y);
    }

    private void DrawLine(CDialogueData.DialogueLine line)
    {
        _textLabel.text = line.text;
        DrawName(line.speaker != null ? line.speaker.DisplayName : string.Empty);

        bool isRight = line.speaker != null && line.speaker.Side == ESpeakerSide.Right;
        _leftPortrait.color = isRight ? _silentColor : Color.white;
        _rightPortrait.color = isRight ? Color.white : _silentColor;
        AlignText(isRight);

        if (line.speaker != null)
        {
            GetPortrait(line.speaker.Side).sprite = line.speaker.GetCard(line.expression);
        }
    }

    // 이름을 쓰고 칸 너비를 이름 길이에 맞춘다
    private void DrawName(string speakerName)
    {
        _namePlate.gameObject.SetActive(!string.IsNullOrEmpty(speakerName));
        _nameLabel.text = speakerName;
        _namePlate.sizeDelta = new Vector2(_nameLabel.GetPreferredValues(speakerName).x + _namePadding, _namePlate.sizeDelta.y);
    }

    // 말하는 사람 그림 옆에 이름 칸과 글 칸을 붙인다
    private void AlignText(bool isRight)
    {
        float side = isRight ? 1f : 0f;
        _textArea.anchorMin = new Vector2(side, _textArea.anchorMin.y);
        _textArea.anchorMax = new Vector2(side, _textArea.anchorMax.y);
        _textArea.pivot = new Vector2(side, _textArea.pivot.y);
        _textArea.anchoredPosition = new Vector2(isRight ? -_textInset : _textInset, _textArea.anchoredPosition.y);

        _namePlate.anchorMin = new Vector2(side, _namePlate.anchorMin.y);
        _namePlate.anchorMax = new Vector2(side, _namePlate.anchorMax.y);
        _namePlate.pivot = new Vector2(side, _namePlate.pivot.y);

        _textLabel.horizontalAlignment = isRight ? HorizontalAlignmentOptions.Right : HorizontalAlignmentOptions.Left;
    }

    // 전투 HUD를 감추거나(0) 다시 보인다(1)
    private void SetHiddenAlpha(float alpha)
    {
        for (int i = 0; i < _hiddenGroups.Length; i++)
        {
            if (_hiddenGroups[i] != null)
            {
                _hiddenGroups[i].alpha = alpha;
            }
        }
    }

    private Image GetPortrait(ESpeakerSide side)
    {
        return side == ESpeakerSide.Right ? _rightPortrait : _leftPortrait;
    }
}
