using System;
using UnityEngine;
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
  "반복, 다시 도전" 같은 결과가 실행되면 안 되는 곳에서 끈다.
- 열려 있는 동안 CBackKeyStack에 올라가 뒤로가기를 취소로 받는다. 멈춘 상태(SetPaused)면 받지 않고 아래 창에 넘긴다.

모양
- 제목은 SetTitle, 본문 아래 상세 줄("현재 → 이후"나 값 하나)은 SetDetail과 SetSecondDetail로 정한다. 쓰지 않은 줄과 빈 본문은 숨긴다.
- 본문과 버튼의 자리는 프리팹의 레이아웃이 정한다. 버튼이 하나면 저절로 가운데에 온다.
  두 버튼 중 시간이 끝났을 때 실행되는 쪽을 오른쪽에 둔다. 카운트다운이 없으면 확인이 오른쪽이다.
- 좌우 이동은 창 안의 버튼끼리만 잇는다. 자동 이동이면 뒤의 화면으로 빠져나간다.
- 모양 설정(SetTitle, SetIcons, SetDetail, SetSecondDetail)은 Open 전에 부르고, 창이 닫히면 기본값(제목 "확인", 프리팹의 아이콘, 상세 줄 없음)으로 돌아간다.
- 이미 열려 있을 때 Open을 부르면 무시한다. 답을 기다리는 창의 내용과 할 일이 바뀌지 않게 한다.
- 열려 있는 동안 값이 바뀌는 창(방치 보상 수령 등)은 SetDetail 뒤에 RefreshContent로 본문과 상세 줄만 다시 그린다.
  버튼, 선택, 카운트다운은 그대로 둔다.
*/
#endregion
/// <summary>
/// 공용 확인 창 (확인 / 취소 버튼 2개, 카운트다운 선택). 프리팹 UIFrameDialog.
/// 사용 방법
///  - 쓰는 창 안에 UIFrameDialog를 넣고 인스펙터로 연결한 뒤, Open(문구, 확인 글자, 취소 글자, 확인 시 함수, 취소 시 함수, 초, 시간 끝나면 확인?)을 부른다.
///    예) _confirmDialog.Open("캠프로 돌아갈까요?", "확인", "취소", GoToCamp, null);
///  - 제목과 상세 줄은 Open 전에 정한다.
///    예) _confirmDialog.SetTitle("게임 종료").Open("게임을 종료하시겠습니까?", "종료", "취소", Quit, null);
///    예) _confirmDialog.SetTitle("동료 소환").SetDetail("840개", "740개").Open(...);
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

    [Header("버튼 아이콘, 남은 초")]
    [SerializeField] private Image _confirmIcon;        // 버튼 왼쪽 칸의 아이콘 (SetIcons로 바꿈. 없어도 된다)
    [SerializeField] private Image _cancelIcon;
    [Tooltip("시간이 끝났을 때 실행될 버튼 글자 뒤에 붙는 남은 초. {0} = 초")]
    [SerializeField] private string _secondsSuffix = " ({0})";

    [Header("열린 채로 꺼질 때 취소 함수를 실행할지 (끄면 조용히 닫기만)")]
    [SerializeField] private bool _cancelOnDisable = true;

    [Header("카운트다운이 없을 때 확인 버튼을 먼저 고를지 (끄면 취소)")]
    [SerializeField] private bool _selectConfirmFirst;

    [Header("제목, 상세 줄 (없어도 된다)")]
    [SerializeField] private TMP_Text _titleLabel;
    [SerializeField] private GameObject _detailRoot;     // 상세 줄 (아이콘 + 값)
    [SerializeField] private TMP_Text _detailValue;
    [SerializeField] private GameObject _detailRoot2;    // 두 번째 상세 줄
    [SerializeField] private TMP_Text _detailValue2;
    #endregion

    #region 상수
    private const string DefaultTitle = "확인";
    private const string DetailFormat = "{0}  →  {1}";
    #endregion

    #region 내부 변수
    // Open에서 받은 값 (버튼이 눌리거나 시간이 끝날 때까지 보관)
    private Action _onConfirm;          // 확인 시 실행할 함수
    private Action _onCancel;           // 취소 시 실행할 함수
    private bool _hasConfirm;           // 확인 버튼을 쓰는지 (글자를 비워 열면 취소만)
    private string _confirmText;        // 확인 버튼 원래 글자 (뒤에 남은 초를 붙이기 전)
    private string _cancelText;         // 취소 버튼 원래 글자
    private bool _isPaused;            // 잠시 멈춤 상태인지 (SetPaused)
    private bool _hasCountdown;         // 카운트다운을 쓰는지
    private bool _confirmOnTimeout;     // 시간이 끝나면 확인(true)인지 취소(false)인지
    private float _remainTime;          // 남은 시간(초, 소수)
    private int _shownSeconds;          // 화면에 표시 중인 남은 초(정수). 바뀔 때만 글자를 다시 쓴다.

    // 모양 설정 (Open 전에 정하고, 닫히면 기본값으로)
    private string _title = DefaultTitle;
    private string _detailText;
    private string _detailText2;
    private Sprite _confirmSprite;      // SetIcons로 받은 아이콘 (없으면 프리팹에 놓인 아이콘)
    private Sprite _cancelSprite;
    private bool _hasDefaultIcons;      // 프리팹에 놓인 아이콘을 기억했는지
    private Sprite _defaultConfirmSprite;
    private Sprite _defaultCancelSprite;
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
        if (!IsOpen || !_hasCountdown || _isPaused)
        {
            return;
        }

        // 일시정지 중에도 흐르도록 unscaledDeltaTime
        _remainTime -= Time.unscaledDeltaTime;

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

        _hasConfirm = !string.IsNullOrEmpty(confirmText);
        _confirmText = confirmText;
        _cancelText = cancelText;
        _onConfirm = onConfirm;
        _onCancel = onCancel;
        _hasCountdown = countdown > 0.0f;
        // 카운트다운이나 확인 버튼이 없으면 시간 끝 확인도 없음
        _confirmOnTimeout = _hasCountdown && _hasConfirm && confirmOnTimeout;
        _remainTime = countdown;
        _shownSeconds = Mathf.CeilToInt(countdown);
        _isPaused = false;
        ArrangeButtons();
        ApplyIcons();
        ApplyContent(message);

        _canvasGroup.interactable = true;
        gameObject.SetActive(true);
        RefreshButtonTexts();

        // 뒤로가기를 이 창이 먼저 받도록 맨 위에 올리고, 닫을 때 되돌릴 이전 선택을 기억
        OpenWindow(null);
        SelectDefaultButton();
    }

    /// <summary>
    /// 열려 있는 창의 본문과 상세 줄을 다시 그린다. 버튼, 선택, 카운트다운은 그대로. 상세 줄은 먼저 SetDetail로 바꾼다.
    /// 예) _confirmDialog.SetDetail("+160").RefreshContent(message);
    /// </summary>
    public void RefreshContent(string message)
    {
        if (!IsOpen)
        {
            return;
        }

        ApplyContent(message);
    }

    #region 모양 설정 (Open 전에 부름)
    /// <summary>제목을 정한다. Open 전에 부르고, 창이 닫히면 기본값으로 돌아간다.</summary>
    public CConfirmDialog SetTitle(string title)
    {
        _title = title;
        return this;
    }

    /// <summary>버튼 왼쪽 칸의 아이콘. 같은 창을 여러 확인에 쓸 때 부르고, 창이 닫히면 원래 아이콘으로 돌아간다. (아이콘 칸이 없는 창은 무시)</summary>
    public CConfirmDialog SetIcons(Sprite confirm, Sprite cancel)
    {
        _confirmSprite = confirm;
        _cancelSprite = cancel;
        return this;
    }

    /// <summary>"현재 → 이후" 상세 줄. 예) 4,805 → 3,805</summary>
    public CConfirmDialog SetDetail(string before, string after)
    {
        _detailText = string.Format(DetailFormat, before, after);
        return this;
    }

    /// <summary>값 하나를 쓰는 상세 줄. 예) +120</summary>
    public CConfirmDialog SetDetail(string value)
    {
        _detailText = value;
        return this;
    }

    /// <summary>두 번째 상세 줄. SetDetail 없이 이 줄만 써도 된다. 예) +3</summary>
    public CConfirmDialog SetSecondDetail(string value)
    {
        _detailText2 = value;
        return this;
    }

    // 제목, 본문, 상세 줄을 화면에 쓴다. 비어 있는 본문과 상세 줄은 숨긴다
    private void ApplyContent(string message)
    {
        if (_titleLabel != null)
        {
            _titleLabel.text = _title;
        }

        _messageLabel.text = message;
        _messageLabel.gameObject.SetActive(!string.IsNullOrEmpty(message));
        ApplyDetail(_detailRoot, _detailValue, _detailText);
        ApplyDetail(_detailRoot2, _detailValue2, _detailText2);
    }

    private static void ApplyDetail(GameObject root, TMP_Text valueLabel, string value)
    {
        if (root == null || valueLabel == null)
        {
            return;
        }

        root.SetActive(!string.IsNullOrEmpty(value));
        valueLabel.text = value;
    }

    // 닫힐 때 모양을 기본값으로 (다음에 여는 쪽이 설정하지 않아도 이전 모양이 남지 않게)
    private void ResetStyle()
    {
        _title = DefaultTitle;
        _detailText = null;
        _detailText2 = null;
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

    // 확인 버튼을 보이거나 숨기고, 두 버튼의 좌우 순서와 이동을 정한다
    private void ArrangeButtons()
    {
        _confirmButton.gameObject.SetActive(_hasConfirm);

        // 시간이 끝나면 취소가 실행되는 창은 취소가 오른쪽
        bool isCancelRight = _hasCountdown && !_confirmOnTimeout;
        Button left = isCancelRight ? _confirmButton : _cancelButton;
        Button right = isCancelRight ? _cancelButton : _confirmButton;

        left.transform.SetAsFirstSibling();
        right.transform.SetAsLastSibling();
        left.navigation = CUINavigation.Make(null, null, null, right);
        right.navigation = CUINavigation.Make(null, null, left, null);
    }
    #endregion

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

    /// <summary>
    /// 처음 선택할 버튼. 실수로 확인하지 않게 시간 끝에 실행될 버튼(기본은 취소)을 고른다.
    /// 카운트다운이 없고 _selectConfirmFirst가 켜져 있으면 확인을 고른다.
    /// </summary>
    private void SelectDefaultButton()
    {
        bool isConfirmFirst = _hasConfirm && (_hasCountdown ? _confirmOnTimeout : _selectConfirmFirst);
        CUISelection.Select(isConfirmFirst ? _confirmButton.gameObject : _cancelButton.gameObject);
    }
}
