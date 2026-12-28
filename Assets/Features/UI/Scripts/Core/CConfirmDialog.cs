using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
확인 창은 여러 곳(캠프 귀환, 해상도 변경, 키 초기화 등)에서 같이 쓴다.
"확인을 누르면 무엇을 할지"는 부르는 쪽마다 다르므로, 그 할 일을 함수(Action)로 넘겨받아
버튼이 눌렸을 때 대신 실행해 준다. 덕분에 이 창은 사용처를 하나도 몰라도 된다.

- countdown을 주면 시간이 끝났을 때 confirmOnTimeout에 따라 확인 또는 취소를 실행하고, 그 버튼 글자 옆에 남은 초를 보여 준다.
- 처음 선택되는 버튼은 시간이 끝났을 때 실행되는 쪽(카운트다운이 없으면 취소)이다.
  _selectConfirmFirst를 켠 창은 카운트다운이 없을 때 확인을 먼저 고른다. 보상 수령처럼 확인이 주된 행동이고 잃는 것이 없는 창에서 켠다.
- 확인 글자를 비워(null) 열면 확인 버튼을 숨기고 취소 버튼 하나만 가운데에 놓는다. 시간이 끝나면 취소를 실행한다.
  고를 수 있는 것이 하나뿐일 때 쓴다. 예) 마지막 층에서 이기면 다음 층이 없어 "현재 층 반복"만 남는다.
- 열린 채로 꺼지면(부모 패널이 닫히는 등) 취소로 처리한다. (해상도 확인 창은 이걸로 원래 해상도로 되돌린다)
  _cancelOnDisable을 끄면 아무것도 실행하지 않고 닫기만 한다. 전투 결과 창처럼 씬이 바뀌며 꺼질 때
  "반복·다시 도전" 같은 결과가 실행되면 안 되는 곳에서 끈다.
- 열려 있는 동안 CBackKeyStack에 올라가 뒤로가기를 취소로 받는다. 멈춘 상태(SetPaused)면 받지 않고 아래 창에 넘긴다.

모양
- 머리: 제목 + 색조 띠. 색조(EConfirmTone)는 안내·주의·위험 3가지이고, 머리 띠·확인 버튼·강조 글자 색이 함께 바뀐다.
- 본문 아래에 부가 문구 한 줄, 또는 상세 줄("현재 → 이후"나 값 하나)을 넣을 수 있다. 내용에 따라 본문 위치를 다시 잡는다.
  둘을 함께 쓰면 부가 문구를 _subWithDetailY에 놓고 창 높이를 _subWithDetailGrow만큼 늘린다.
- 상세 줄은 SetSecondDetail로 한 줄 더 넣을 수 있다. 두 번째 줄을 쓰면 창 높이를 _secondDetailGrow만큼 늘리고(버튼은 아래에 붙어 따라 내려감), 닫히면 원래 높이로 돌린다.
- 확인 버튼 안에 남은 시간을 보여 주는 창은 _timeNumber(숫자)와 _timeRing(줄어드는 테두리)을 연결한다.
- 본문에 <hl>강조</hl>를 쓰면 그 부분이 색조 색으로 보인다.
- 버튼 가로 묶음(_buttonRow)을 연결한 창(UIFrameDialog)은 본문과 버튼 자리를 레이아웃이 정한다. 버튼이 하나면 저절로 가운데에 온다.
  두 버튼 중 시간이 끝났을 때 실행되는 쪽을 오른쪽에 둔다. 카운트다운이 없으면 확인이 오른쪽이다.
- 고른 버튼에 모서리 테두리(_focusFrame)를 옮겨 단다.
- 버튼의 자리와 좌우 이동은 CConfirmDialogLayout이 정한다.
- 모양 설정(SetStyle, SetIcons, SetSubText, SetDetail)은 Open 전에 부르고, 창이 닫히면 기본값(제목 "확인", 안내 색조, 프리팹의 아이콘, 부가 없음)으로 돌아간다.
- 이미 열려 있을 때 Open을 부르면 무시한다. 답을 기다리는 창의 내용과 할 일이 바뀌지 않게 한다.
- 열려 있는 동안 값이 바뀌는 창(방치 보상 수령 등)은 SetDetail 뒤에 RefreshContent로 본문과 상세 줄만 다시 그린다.
  버튼, 선택, 카운트다운은 그대로 둔다.
*/
#endregion
/// <summary>
/// 공용 확인 창 (확인 / 취소 버튼 2개, 카운트다운 선택. 필요하면 가운데 세 번째 버튼). 프리팹 UIConfirmDialog, UIFrameDialog.
/// 사용 방법
///  - 쓰는 창 안에 UIConfirmDialog를 넣고 인스펙터로 연결한 뒤, Open(문구, 확인 글자, 취소 글자, 확인 시 함수, 취소 시 함수, 초, 시간 끝나면 확인?)을 부른다.
///    예) _confirmDialog.Open("캠프로 돌아갈까요?", "확인", "취소", GoToCamp, null);
///  - 제목과 색조, 부가 줄은 Open 전에 정한다.
///    예) _confirmDialog.SetStyle("게임 종료", EConfirmTone.Danger).Open("게임을 종료하시겠습니까?", "종료", "취소", Quit, null);
///    예) _confirmDialog.SetStyle("총기 장착 변경", EConfirmTone.Info).SetDetail("에스퍼 장착 총기", "SSR 산탄총", "기본 총기").Open(...);
///  - 뒤로가기는 창이 스스로 취소로 처리한다. 일시정지 중에는 SetPaused(true)로 멈춘다. IsOpen으로 열려 있는지 확인한다.
/// </summary>
public class CConfirmDialog : CUIWindow
{
    #region 인스펙터
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private TMP_Text _messageLabel;
    [SerializeField] private Button _confirmButton;
    [SerializeField] private TMP_Text _confirmLabel;
    [SerializeField] private Button _cancelButton;
    [SerializeField] private TMP_Text _cancelLabel;

    [Header("세 번째 버튼 (없어도 된다. 버튼 3개로 열 때만 취소와 확인 사이에 보임)")]
    [SerializeField] private Button _altButton;
    [SerializeField] private TMP_Text _altLabel;

    [Header("버튼 가로 묶음 (없어도 된다. 연결하면 본문과 버튼 자리를 레이아웃이 정함)")]
    [SerializeField] private Transform _buttonRow;
    [SerializeField] private Image _confirmIcon;        // 버튼 왼쪽 칸의 아이콘 (SetIcons로 바꿈)
    [SerializeField] private Image _cancelIcon;
    [Tooltip("시간이 끝났을 때 실행될 버튼 글자 뒤에 붙는 남은 초. {0} = 초")]
    [SerializeField] private string _secondsSuffix = " ({0})";

    [Header("열린 채로 꺼질 때 취소 함수를 실행할지 (끄면 조용히 닫기만)")]
    [SerializeField] private bool _cancelOnDisable = true;

    [Header("카운트다운이 없을 때 확인 버튼을 먼저 고를지 (끄면 취소)")]
    [SerializeField] private bool _selectConfirmFirst;

    [Header("머리 (제목, 색조 띠)")]
    [SerializeField] private TMP_Text _titleLabel;
    [SerializeField] private Image _headerTone;          // 제목 뒤 색조 띠
    [SerializeField] private Image _headerSlash;         // 띠 옆 빗금 한 줄

    [Header("부가 줄 (없어도 된다)")]
    [SerializeField] private TMP_Text _subLabel;         // 본문 아래 회색 한 줄
    [SerializeField] private GameObject _detailRoot;     // "현재 → 이후" 상세 줄
    [SerializeField] private TMP_Text _detailLabel;      // 상세 줄 왼쪽 이름
    [SerializeField] private TMP_Text _detailValue;      // 상세 줄 오른쪽 값
    [SerializeField] private GameObject _detailRoot2;    // 두 번째 상세 줄 (첫 줄 아래)
    [SerializeField] private TMP_Text _detailLabel2;
    [SerializeField] private TMP_Text _detailValue2;
    [Tooltip("두 번째 상세 줄을 쓸 때 창이 늘어나는 높이 (줄 높이 + 줄 사이)")]
    [SerializeField] private float _secondDetailGrow = 56.0f;

    [Header("남은 시간 줄 · 시간 게이지 (없어도 된다. SetInfoRow로 켠다)")]
    [SerializeField] private GameObject _infoRoot;       // "다음 스테이지로 자동 이동  3초" 줄
    [SerializeField] private TMP_Text _infoLabel;        // 왼쪽 글자 (수동이면 가운데 안내 문구)
    [SerializeField] private TMP_Text _infoValue;        // 오른쪽 남은 초
    [SerializeField] private GameObject _timeGaugeRoot;  // 시간 게이지 바탕 (카운트다운일 때만 켬)
    [SerializeField] private Image _timeGauge;           // 창 아래 남은 시간 막대 (Filled)

    [Header("확인 버튼 안의 남은 시간 (없어도 된다. 전투 결과 창에서 쓴다)")]
    [Tooltip("남은 초 숫자. 연결하면 버튼 글자 뒤에 초를 붙이지 않는다")]
    [SerializeField] private TMP_Text _timeNumber;
    [Tooltip("남은 시간만큼 줄어드는 테두리 (Image Type = Filled). 카운트다운이 없으면 끝까지 채운다")]
    [SerializeField] private Image _timeRing;

    [Header("고른 버튼에 붙는 모서리 테두리 (없어도 된다)")]
    [SerializeField] private RectTransform _focusFrame;
    [SerializeField] private float _focusPadding = 12.0f;

    [Header("색조별 모양 (안내, 주의, 위험 순서)")]
    [SerializeField] private ToneStyle[] _tones = new ToneStyle[3];

    [Header("본문 위치 (창 위에서 글자 가운데까지, 픽셀)")]
    [SerializeField] private float _messageY = 133.0f;          // 부가 줄 없음
    [SerializeField] private float _messageWithSubY = 110.0f;   // 부가 문구 있음
    [SerializeField] private float _subY = 160.0f;
    [SerializeField] private float _messageWithDetailY = 100.0f; // 상세 줄 있음
    [SerializeField] private float _subWithDetailY = 210.0f;     // 상세 줄과 함께 쓸 때 부가 문구
    [Tooltip("상세 줄과 부가 문구를 함께 쓸 때 창이 늘어나는 높이")]
    [SerializeField] private float _subWithDetailGrow = 40.0f;
    #endregion

    #region 내부 타입
    /// <summary>색조 하나의 색 묶음</summary>
    [Serializable]
    public struct ToneStyle
    {
        public Color main;                  // 머리 띠, 강조 글자, 상세 값 색
        public Color slash;                 // 띠 옆 빗금 색
        public ColorBlock confirmColors;    // 확인 버튼 색 (보통, 올림, 누름, 고름, 꺼짐)
    }
    #endregion

    #region 상수
    private const string DefaultTitle = "확인";
    private const string DetailFormat = "{0}  →  {1}";
    private const string SecondsFormat = "{0}초";
    private const string HighlightOpen = "<hl>";
    private const string HighlightClose = "</hl>";
    #endregion

    #region 내부 변수
    // Open에서 받은 값 (버튼이 눌리거나 시간이 끝날 때까지 보관)
    private Action _onConfirm;          // 확인 시 실행할 함수
    private Action _onCancel;           // 취소 시 실행할 함수
    private Action _onAlt;              // 세 번째 버튼 시 실행할 함수
    private CConfirmDialogLayout _layout;   // 버튼 자리와 이동
    private string _confirmText;        // 확인 버튼 원래 글자 (뒤에 남은 초를 붙이기 전)
    private string _cancelText;         // 취소 버튼 원래 글자
    private bool _isPaused;            // 잠시 멈춤 상태인지 (SetPaused)
    private bool _hasCountdown;         // 카운트다운을 쓰는지
    private bool _confirmOnTimeout;     // 시간이 끝나면 확인(true)인지 취소(false)인지
    private float _remainTime;          // 남은 시간(초, 소수)
    private int _shownSeconds;          // 화면에 표시 중인 남은 초(정수). 바뀔 때만 글자를 다시 쓴다.

    // 모양 설정 (Open 전에 정하고, 닫히면 기본값으로)
    private string _title = DefaultTitle;
    private EConfirmTone _tone = EConfirmTone.Info;
    private string _subText;
    private string _detailName;
    private string _detailText;
    private string _detailName2;
    private string _detailText2;
    private RectTransform _window;      // 상세 줄의 부모 창 (두 번째 줄을 쓸 때 높이를 늘림)
    private float _windowHeight;        // 창 원래 높이 (처음 쓸 때 기억)
    private GameObject _framedButton;   // 지금 테두리가 붙은 버튼
    private string _infoCountdownText;  // 카운트다운이 있을 때 남은 시간 줄 왼쪽 글자
    private string _infoManualText;     // 카운트다운이 없을 때 가운데 안내 문구
    private bool _hasInfoRow;           // 이번에 남은 시간 줄을 쓰는지 (쓰면 버튼 글자에 초를 붙이지 않음)
    private float _totalTime;           // 카운트다운 전체 시간 (게이지 비율용)
    private Sprite _confirmSprite;      // SetIcons로 받은 아이콘 (없으면 프리팹에 놓인 아이콘)
    private Sprite _cancelSprite;
    private bool _hasDefaultIcons;      // 프리팹에 놓인 아이콘을 기억했는지
    private Sprite _defaultConfirmSprite;
    private Sprite _defaultCancelSprite;
    #endregion

    #region 프로퍼티
    // 버튼 자리. 창이 꺼진 채 시작하면 Awake보다 Open이 먼저 불리므로 처음 쓸 때 만든다
    private CConfirmDialogLayout Layout
    {
        get
        {
            if (_layout == null)
            {
                _layout = new CConfirmDialogLayout(_confirmButton, _cancelButton, _altButton, _buttonRow, _timeRing, _timeNumber);
            }

            return _layout;
        }
    }
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_canvasGroup == null || _messageLabel == null || _confirmButton == null
            || _confirmLabel == null || _cancelButton == null || _cancelLabel == null)
        {
            Debug.LogError("[ConfirmDialog] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        // 자식 버튼이라 처음 한 번만 등록
        _confirmButton.onClick.AddListener(OnClickConfirm);
        _cancelButton.onClick.AddListener(OnClickCancel);

        if (_altButton != null)
        {
            _altButton.onClick.AddListener(OnClickAlt);
            _altButton.gameObject.SetActive(false);
        }
    }

    private void OnDisable()
    {
        // 열린 채로 꺼지면 취소 처리 (꺼지는 중에는 SetActive를 못 부르므로 hide = false)
        // _cancelOnDisable이 꺼져 있으면 함수 없이 닫기만 (씬 전환 중 결과 실행 방지)
        if (IsOpen)
        {
            Finish(_cancelOnDisable ? _onCancel : null, false);
        }
    }

    private void Update()
    {
        if (!IsOpen)
        {
            return;
        }

        UpdateFocusFrame();

        if (!_hasCountdown || _isPaused)
        {
            return;
        }

        // 일시정지 중에도 흐르도록 unscaledDeltaTime
        _remainTime -= Time.unscaledDeltaTime;
        RefreshGauge();
        RefreshRing();

        if (_remainTime <= 0.0f)
        {
            if (_confirmOnTimeout)
            {
                Confirm();
            }
            else
            {
                Cancel();
            }

            return;
        }

        // 올림: 2.3초 남으면 "3" 표시
        int seconds = Mathf.CeilToInt(_remainTime);

        // 숫자가 바뀐 프레임에만 글자 갱신
        if (seconds != _shownSeconds)
        {
            _shownSeconds = seconds;
            RefreshButtonTexts();
        }
    }
    #endregion

    /// <summary>
    /// 창을 연다. countdown이 0보다 크면 그 시간(초)이 지난 뒤 confirmOnTimeout에 따라 확인 또는 취소를 실행한다.
    /// 이미 열려 있으면 아무것도 하지 않는다. 열린 채로 내용만 바꿀 때는 RefreshContent를 쓴다.
    /// </summary>
    /// <param name="message">본문 문구</param>
    /// <param name="confirmText">확인 버튼 글자. 비우면 취소 버튼 하나만 보임</param>
    /// <param name="cancelText">취소 버튼 글자</param>
    /// <param name="onConfirm">확인 시 실행할 함수 (없으면 null)</param>
    /// <param name="onCancel">취소 시 실행할 함수 (없으면 null)</param>
    /// <param name="countdown">자동 실행까지 시간(초). 0이면 카운트다운 없음 (생략 가능)</param>
    /// <param name="confirmOnTimeout">시간이 끝나면 확인할지(true) 취소할지(false) (생략 가능)</param>
    public void Open(string message, string confirmText, string cancelText, Action onConfirm, Action onCancel,
        float countdown = 0.0f, bool confirmOnTimeout = false)
    {
        // 답을 기다리는 창의 함수가 바뀌면 처음 연 쪽은 답을 받지 못한다
        if (IsOpen)
        {
            Debug.LogWarning("[ConfirmDialog] 이미 열려 있어 새 요청을 무시합니다.", this);
            return;
        }

        SetAltButton(null, null);
        Layout.ShowConfirm(!string.IsNullOrEmpty(confirmText));
        _confirmText = confirmText;
        _cancelText = cancelText;
        _onConfirm = onConfirm;
        _onCancel = onCancel;
        _hasCountdown = countdown > 0.0f;
        // 카운트다운이나 확인 버튼이 없으면 시간 끝 확인도 없음
        _confirmOnTimeout = _hasCountdown && Layout.HasConfirm && confirmOnTimeout;
        _remainTime = countdown;
        _totalTime = countdown;
        _shownSeconds = Mathf.CeilToInt(countdown);
        _isPaused = false;
        Layout.ArrangeRow(_hasCountdown && Layout.HasConfirm && !_confirmOnTimeout);
        ApplyIcons();
        ApplyStyle(message);

        _canvasGroup.interactable = true;
        gameObject.SetActive(true);
        RefreshButtonTexts();

        // 뒤로가기를 이 창이 먼저 받도록 맨 위에 올리고, 닫을 때 되돌릴 이전 선택을 기억
        OpenWindow(null);
        SelectDefaultButton();
    }

    /// <summary>
    /// 버튼 3개(취소 / 세 번째 / 확인)로 창을 연다. 예) 적용하지 않은 편성: 취소 / 버리기 / 적용
    /// 세 번째 버튼이 연결되지 않은 창이면 버튼 2개로 연다. 처음 선택은 취소. 카운트다운은 없다.
    /// </summary>
    /// <param name="message">본문 문구</param>
    /// <param name="confirmText">확인 버튼 글자 (오른쪽)</param>
    /// <param name="altText">세 번째 버튼 글자 (가운데)</param>
    /// <param name="cancelText">취소 버튼 글자 (왼쪽)</param>
    /// <param name="onConfirm">확인 시 실행할 함수</param>
    /// <param name="onAlt">세 번째 버튼 시 실행할 함수</param>
    /// <param name="onCancel">취소 시 실행할 함수</param>
    public void Open(string message, string confirmText, string altText, string cancelText,
        Action onConfirm, Action onAlt, Action onCancel)
    {
        // 이미 열려 있으면 세 번째 버튼도 바꾸지 않음
        if (IsOpen)
        {
            return;
        }

        Open(message, confirmText, cancelText, onConfirm, onCancel);
        SetAltButton(altText, onAlt);
    }

    /// <summary>
    /// 열려 있는 창의 본문과 상세 줄을 다시 그린다. 버튼·선택·카운트다운은 그대로. 상세 줄은 먼저 SetDetail로 바꾼다.
    /// 예) _confirmDialog.SetDetail("복제 물질", "100개", "160개").RefreshContent(message);
    /// </summary>
    public void RefreshContent(string message)
    {
        if (!IsOpen)
        {
            return;
        }

        ApplyStyle(message);
    }

    #region 모양 설정 (Open 전에 부름)
    /// <summary>제목과 색조를 정한다. Open 전에 부르고, 창이 닫히면 기본값으로 돌아간다.</summary>
    public CConfirmDialog SetStyle(string title, EConfirmTone tone)
    {
        _title = string.IsNullOrEmpty(title) ? DefaultTitle : title;
        _tone = tone;
        return this;
    }

    /// <summary>버튼 왼쪽 칸의 아이콘. 같은 창을 여러 확인에 쓸 때 부르고, 창이 닫히면 원래 아이콘으로 돌아간다. (아이콘 칸이 없는 창은 무시)</summary>
    public CConfirmDialog SetIcons(Sprite confirm, Sprite cancel)
    {
        _confirmSprite = confirm;
        _cancelSprite = cancel;

        return this;
    }

    /// <summary>본문 아래 회색 부가 문구 한 줄. 상세 줄이 있으면 _subWithDetailY 자리에 놓인다.</summary>
    public CConfirmDialog SetSubText(string text)
    {
        _subText = text;
        return this;
    }

    /// <summary>"이름 · 현재 → 이후" 상세 줄. 예) 복제 코어 4,805개 → 3,805개</summary>
    public CConfirmDialog SetDetail(string name, string before, string after)
    {
        _detailName = name;
        _detailText = string.Format(DetailFormat, before, after);
        return this;
    }

    /// <summary>"이름 · 값" 상세 줄. 예) 획득한 복제 물질 120개</summary>
    public CConfirmDialog SetDetail(string name, string value)
    {
        _detailName = name;
        _detailText = value;
        return this;
    }

    /// <summary>"이름 · 현재 → 이후" 두 번째 상세 줄. SetDetail 없이 이 줄만 써도 된다. 예) 복제 코어 840개 → 860개</summary>
    public CConfirmDialog SetSecondDetail(string name, string before, string after)
    {
        _detailName2 = name;
        _detailText2 = string.Format(DetailFormat, before, after);
        return this;
    }

    /// <summary>
    /// 버튼 위 남은 시간 줄. 카운트다운이 있으면 "왼쪽 글자 ··· 3초"와 창 아래 시간 게이지를,
    /// 없으면 manualText를 가운데에 보여 준다. 이 줄을 쓰면 버튼 글자 뒤에는 초를 붙이지 않는다.
    /// </summary>
    public CConfirmDialog SetInfoRow(string countdownText, string manualText)
    {
        _infoCountdownText = countdownText;
        _infoManualText = manualText;
        return this;
    }

    /// <summary>"이름 · 값" 두 번째 상세 줄. SetDetail 없이 이 줄만 써도 된다. 예) 획득한 복제 코어 3개</summary>
    public CConfirmDialog SetSecondDetail(string name, string value)
    {
        _detailName2 = name;
        _detailText2 = value;
        return this;
    }

    // 설정한 모양을 화면에 반영하고 본문 위치를 잡는다.
    private void ApplyStyle(string message)
    {
        ToneStyle tone = GetTone();
        string color = "<color=#" + ColorUtility.ToHtmlStringRGB(tone.main) + ">";
        _messageLabel.text = string.IsNullOrEmpty(message)
            ? string.Empty
            : message.Replace(HighlightOpen, color).Replace(HighlightClose, "</color>");

        if (_titleLabel != null)
        {
            _titleLabel.text = _title;
        }

        if (_headerTone != null)
        {
            _headerTone.color = tone.main;
        }

        if (_headerSlash != null)
        {
            _headerSlash.color = tone.slash;
        }

        _confirmButton.colors = tone.confirmColors;

        bool hasDetail = _detailRoot != null && !string.IsNullOrEmpty(_detailText);
        bool hasSecond = _detailRoot2 != null && !string.IsNullOrEmpty(_detailText2);
        bool hasSub = _subLabel != null && !string.IsNullOrEmpty(_subText);

        if (_detailRoot != null)
        {
            _detailRoot.SetActive(hasDetail);
        }

        if (hasDetail)
        {
            if (_detailLabel != null)
            {
                _detailLabel.text = _detailName;
            }

            _detailValue.text = _detailText;
            _detailValue.color = tone.main;
        }

        ApplySecondDetail(hasSecond, tone);

        // 레이아웃이 자리를 정하는 창은 창 높이와 본문 위치를 바꾸지 않음
        if (_buttonRow != null)
        {
            _messageLabel.gameObject.SetActive(!string.IsNullOrEmpty(message));
            return;
        }

        ApplyWindowHeight(hasSecond, hasDetail && hasSub);

        if (_subLabel != null)
        {
            _subLabel.gameObject.SetActive(hasSub);
            _subLabel.text = hasSub ? _subText : string.Empty;
            PlaceFromTop(_subLabel.rectTransform, hasDetail ? _subWithDetailY : _subY);
        }

        // 남은 시간 줄: 카운트다운이면 글자 + 초, 아니면 가운데 안내 문구
        string infoText = _hasCountdown ? _infoCountdownText : _infoManualText;
        _hasInfoRow = _infoRoot != null && !string.IsNullOrEmpty(infoText);

        if (_infoRoot != null)
        {
            _infoRoot.SetActive(_hasInfoRow);
        }

        if (_hasInfoRow)
        {
            _infoLabel.text = infoText;
            _infoLabel.alignment = _hasCountdown ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Center;
            _infoValue.gameObject.SetActive(_hasCountdown);
            _infoValue.color = tone.main;
        }

        if (_timeGauge != null)
        {
            GameObject gaugeRoot = _timeGaugeRoot != null ? _timeGaugeRoot : _timeGauge.gameObject;
            gaugeRoot.SetActive(_hasInfoRow && _hasCountdown);
            _timeGauge.color = tone.main;
            RefreshGauge();
        }

        if (_timeNumber != null)
        {
            _timeNumber.gameObject.SetActive(_hasCountdown);
        }

        RefreshRing();

        bool isCrowded = hasDetail || _hasInfoRow;
        float messageY = hasSub && !hasDetail ? _messageWithSubY : isCrowded ? _messageWithDetailY : _messageY;
        PlaceFromTop(_messageLabel.rectTransform, messageY);
    }

    // 두 번째 상세 줄을 켜고 끈다
    private void ApplySecondDetail(bool hasSecond, ToneStyle tone)
    {
        if (_detailRoot2 == null || _detailValue2 == null)
        {
            return;
        }

        _detailRoot2.SetActive(hasSecond);

        if (hasSecond)
        {
            if (_detailLabel2 != null)
            {
                _detailLabel2.text = _detailName2;
            }

            _detailValue2.text = _detailText2;
            _detailValue2.color = tone.main;
        }
    }

    // 내용이 한 줄 늘어난 만큼 창 높이를 늘리고, 아니면 원래 높이로 되돌린다 (버튼은 아래에 붙어 따라 내려감)
    private void ApplyWindowHeight(bool hasSecond, bool hasSubUnderDetail)
    {
        if (_detailRoot == null)
        {
            return;
        }

        if (_window == null)
        {
            _window = (RectTransform)_detailRoot.transform.parent;
            _windowHeight = _window.sizeDelta.y;
        }

        float grow = hasSecond ? _secondDetailGrow : hasSubUnderDetail ? _subWithDetailGrow : 0.0f;
        _window.sizeDelta = new Vector2(_window.sizeDelta.x, _windowHeight + grow);
    }

    // 창 아래 시간 게이지 = 남은 시간 비율 (막대 오른쪽 끝을 비율만큼 당긴다. 이미지 없이 단색으로 그리고 앵커로 길이를 정한다)
    private void RefreshGauge()
    {
        if (_timeGauge != null && _totalTime > 0.0f)
        {
            RectTransform rect = _timeGauge.rectTransform;
            rect.anchorMax = new Vector2(Mathf.Clamp01(_remainTime / _totalTime), rect.anchorMax.y);
        }
    }

    // 확인 버튼 테두리 = 남은 시간 비율. 카운트다운이 없으면 끝까지 채운다
    private void RefreshRing()
    {
        if (_timeRing != null)
        {
            _timeRing.fillAmount = _hasCountdown ? Mathf.Clamp01(_remainTime / _totalTime) : 1.0f;
        }
    }

    // 글자 칸의 세로 가운데를 창 위에서 y 픽셀 아래에 둔다. (칸 높이는 그대로)
    private static void PlaceFromTop(RectTransform rect, float y)
    {
        rect.anchorMin = new Vector2(rect.anchorMin.x, 1.0f);
        rect.anchorMax = new Vector2(rect.anchorMax.x, 1.0f);
        rect.pivot = new Vector2(rect.pivot.x, 0.5f);
        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -y);
    }

    private ToneStyle GetTone()
    {
        int index = (int)_tone;
        return _tones != null && index < _tones.Length ? _tones[index] : default;
    }

    // 닫힐 때 모양을 기본값으로 (다음에 여는 쪽이 설정하지 않아도 이전 모양이 남지 않게)
    private void ResetStyle()
    {
        _title = DefaultTitle;
        _tone = EConfirmTone.Info;
        _subText = null;
        _detailName = null;
        _detailText = null;
        _detailName2 = null;
        _detailText2 = null;
        _infoCountdownText = null;
        _infoManualText = null;
        _confirmSprite = null;
        _cancelSprite = null;
    }

    // SetIcons로 정한 아이콘을 넣는다. 정하지 않은 쪽은 프리팹에 놓인 아이콘을 쓴다
    private void ApplyIcons()
    {
        if (_confirmIcon == null || _cancelIcon == null)
        {
            return;
        }

        if (!_hasDefaultIcons)
        {
            _hasDefaultIcons = true;
            _defaultConfirmSprite = _confirmIcon.sprite;
            _defaultCancelSprite = _cancelIcon.sprite;
        }

        _confirmIcon.sprite = _confirmSprite != null ? _confirmSprite : _defaultConfirmSprite;
        _cancelIcon.sprite = _cancelSprite != null ? _cancelSprite : _defaultCancelSprite;
    }

    // 고른 버튼이 이 창의 버튼이면 모서리 테두리를 그 버튼으로 옮긴다.
    private void UpdateFocusFrame()
    {
        if (_focusFrame == null)
        {
            return;
        }

        GameObject current = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        bool isMine = current != null && (current == _confirmButton.gameObject || current == _cancelButton.gameObject
            || (_altButton != null && current == _altButton.gameObject));

        if (!isMine)
        {
            current = null;
        }

        if (current == _framedButton)
        {
            return;
        }

        _framedButton = current;

        if (current == null)
        {
            CFocusFrame.SetVisible(_focusFrame, false);
            return;
        }

        CFocusFrame.Attach(_focusFrame, current.transform, _focusPadding);
    }
    #endregion

    // 세 번째 버튼을 켠다. 글자가 없으면 끈다
    private void SetAltButton(string altText, Action onAlt)
    {
        if (_altButton == null)
        {
            return;
        }

        bool isUsed = !string.IsNullOrEmpty(altText);
        _onAlt = isUsed ? onAlt : null;

        if (isUsed)
        {
            _altLabel.text = altText;
        }

        Layout.ShowAlt(isUsed);
    }

    // 버튼을 눌렀을 때
    private void OnClickAlt()
    {
        Alt();
    }

    /// <summary>세 번째 버튼을 실행하고 창을 닫는다.</summary>
    public void Alt()
    {
        if (IsOpen)
        {
            Finish(_onAlt, true);
        }
    }

    // 버튼을 눌렀을 때
    private void OnClickConfirm()
    {
        Confirm();
    }

    /// <summary>확인을 실행하고 창을 닫는다.</summary>
    public void Confirm()
    {
        if (IsOpen)
        {
            Finish(_onConfirm, true);
        }
    }

    // 버튼을 눌렀을 때
    private void OnClickCancel()
    {
        Cancel();
    }

    /// <summary>취소를 실행하고 창을 닫는다. 연 쪽이 뒤로가기 입력을 받았을 때도 부른다.</summary>
    public void Cancel()
    {
        if (IsOpen)
        {
            Finish(_onCancel, true);
        }
    }

    /// <summary>
    /// 뒤로가기는 취소. 멈춘 상태면 처리하지 않고 아래 창(일시정지 메뉴 등)에 넘긴다.
    /// </summary>
    public override bool HandleBack()
    {
        if (!IsOpen || _isPaused)
        {
            return false;
        }

        Cancel();
        return true;
    }

    /// <summary>
    /// 창을 잠시 멈춘다. 카운트다운이 멈추고 버튼도 누를 수 없다. (예: 일시정지 메뉴가 열려 있을 때)
    /// </summary>
    public void SetPaused(bool isPaused)
    {
        _isPaused = isPaused;
        _canvasGroup.interactable = !isPaused;

        // 다시 이어갈 때 기본 버튼을 다시 선택
        if (!isPaused && IsOpen)
        {
            SelectDefaultButton();
        }
    }

    // 창을 닫고 함수 실행. 실행되는 함수가 다시 Open을 부를 수 있어 닫기를 먼저 한다.
    private void Finish(Action action, bool hide)
    {
        _onConfirm = null;
        _onCancel = null;
        _onAlt = null;
        ResetStyle();

        // 닫힘으로 먼저 등록해야 아래 SetActive(false)의 OnDisable이 또 Finish를 부르지 않는다.
        // 꺼지는 중(hide = false)에는 선택을 되돌리지 않는다.
        CloseWindow(hide);

        if (hide)
        {
            gameObject.SetActive(false);
        }

        action?.Invoke();
    }

    /// <summary>
    /// 버튼 글자 갱신. 카운트다운이 있으면 시간 끝에 실행될 버튼 뒤에 " (3)"처럼 남은 초를 붙인다.
    /// </summary>
    private void RefreshButtonTexts()
    {
        _confirmLabel.text = _confirmText;
        _cancelLabel.text = _cancelText;

        if (!_hasCountdown)
        {
            return;
        }

        // 부가 문구에 {0}이 있으면 남은 초를 넣는다. 예) "<hl>{0}초</hl> 후 이전 설정으로 돌아갑니다."
        RefreshSubSeconds();

        // 남은 시간 줄이 있으면 초는 그 줄에만
        if (_hasInfoRow)
        {
            _infoValue.text = string.Format(SecondsFormat, _shownSeconds);
            return;
        }

        // 버튼 안에 숫자 칸이 있으면 초는 그 칸에만
        if (_timeNumber != null)
        {
            _timeNumber.text = string.Format(SecondsFormat, _shownSeconds);
            return;
        }

        string countText = string.Format(_secondsSuffix, _shownSeconds);

        if (_confirmOnTimeout)
        {
            _confirmLabel.text += countText;
        }
        else
        {
            _cancelLabel.text += countText;
        }
    }

    // 부가 문구의 {0} 자리에 남은 초, <hl>…</hl>은 색조 색으로
    private void RefreshSubSeconds()
    {
        if (_subLabel == null || !_subLabel.gameObject.activeSelf || string.IsNullOrEmpty(_subText) || !_subText.Contains("{0}"))
        {
            return;
        }

        string color = "<color=#" + ColorUtility.ToHtmlStringRGB(GetTone().main) + ">";
        _subLabel.text = string.Format(_subText, _shownSeconds).Replace(HighlightOpen, color).Replace(HighlightClose, "</color>");
    }

    /// <summary>
    /// 처음 선택할 버튼. 실수로 확인하지 않게 시간 끝에 실행될 버튼(기본은 취소)을 고른다.
    /// 카운트다운이 없고 _selectConfirmFirst가 켜져 있으면 확인을 고른다.
    /// </summary>
    private void SelectDefaultButton()
    {
        bool isConfirmFirst = Layout.HasConfirm && (_hasCountdown ? _confirmOnTimeout : _selectConfirmFirst);
        CUISelection.Select(isConfirmFirst ? _confirmButton.gameObject : _cancelButton.gameObject);
    }
}
