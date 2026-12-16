using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

#region 상세 설명
/*
확인 창은 여러 곳(캠프 귀환, 해상도 변경, 키 초기화 등)에서 같이 쓴다.
"확인을 누르면 무엇을 할지"는 부르는 쪽마다 다르므로, 그 할 일을 함수(Action)로 넘겨받아
버튼이 눌렸을 때 대신 실행해 준다. 덕분에 이 창은 사용처를 하나도 몰라도 된다.

- countdown을 주면 시간이 끝났을 때 confirmOnTimeout에 따라 확인 또는 취소를 실행하고, 그 버튼 글자 옆에 남은 초를 보여 준다.
- 처음 선택되는 버튼은 시간이 끝났을 때 실행되는 쪽(카운트다운이 없으면 취소)이다.
- 열린 채로 꺼지면(부모 패널이 닫히는 등) 취소로 처리한다. (해상도 확인 창은 이걸로 원래 해상도로 되돌린다)
  _cancelOnDisable을 끄면 아무것도 실행하지 않고 닫기만 한다. 전투 결과 창처럼 씬이 바뀌며 꺼질 때
  "반복·다시 도전" 같은 결과가 실행되면 안 되는 곳에서 끈다.
- 열려 있는 동안 CBackKeyStack에 올라가 뒤로가기를 취소로 받는다. 멈춘 상태(SetPaused)면 받지 않고 아래 창에 넘긴다.
*/
#endregion
/// <summary>
/// 공용 확인 창 (확인 / 취소 버튼 2개, 카운트다운 선택. 필요하면 가운데 세 번째 버튼). 프리팹 UIConfirmDialog.
/// 사용 방법
///  - 쓰는 창 안에 UIConfirmDialog를 넣고 인스펙터로 연결한 뒤, Open(문구, 확인 글자, 취소 글자, 확인 시 함수, 취소 시 함수, 초, 시간 끝나면 확인?)을 부른다.
///    예) _confirmDialog.Open("캠프로 돌아갈까요?", "확인", "취소", GoToCamp, null);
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

    [Header("열린 채로 꺼질 때 취소 함수를 실행할지 (끄면 조용히 닫기만)")]
    [SerializeField] private bool _cancelOnDisable = true;
    #endregion

    #region 내부 변수
    // Open에서 받은 값 (버튼이 눌리거나 시간이 끝날 때까지 보관)
    private Action _onConfirm;          // 확인 시 실행할 함수
    private Action _onCancel;           // 취소 시 실행할 함수
    private Action _onAlt;              // 세 번째 버튼 시 실행할 함수
    // 버튼 2개일 때 자리 (버튼 3개로 열었다가 2개로 다시 열 때 되돌리기 위해 처음 한 번 기억)
    // 창이 꺼진 채 시작하면 Awake가 첫 Open 도중에야 불리므로, Awake가 아니라 처음 쓸 때 기억한다.
    private bool _hasLayout;
    private Vector2 _cancelAnchorMin, _cancelAnchorMax, _confirmAnchorMin, _confirmAnchorMax;
    private string _confirmText;        // 확인 버튼 원래 글자 (뒤에 남은 초를 붙이기 전)
    private string _cancelText;         // 취소 버튼 원래 글자
    private bool _isPaused;            // 잠시 멈춤 상태인지 (SetPaused)
    private bool _hasCountdown;         // 카운트다운을 쓰는지
    private bool _confirmOnTimeout;     // 시간이 끝나면 확인(true)인지 취소(false)인지
    private float _remainTime;          // 남은 시간(초, 소수)
    private int _shownSeconds;          // 화면에 표시 중인 남은 초(정수). 바뀔 때만 글자를 다시 쓴다.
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
        _confirmButton.onClick.AddListener(Confirm);
        _cancelButton.onClick.AddListener(Cancel);

        if (_altButton != null)
        {
            _altButton.onClick.AddListener(Alt);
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
        if (!IsOpen ||!_hasCountdown || _isPaused)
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
    /// </summary>
    /// <param name="message">본문 문구</param>
    /// <param name="confirmText">확인 버튼 글자</param>
    /// <param name="cancelText">취소 버튼 글자</param>
    /// <param name="onConfirm">확인 시 실행할 함수 (없으면 null)</param>
    /// <param name="onCancel">취소 시 실행할 함수 (없으면 null)</param>
    /// <param name="countdown">자동 실행까지 시간(초). 0이면 카운트다운 없음 (생략 가능)</param>
    /// <param name="confirmOnTimeout">시간이 끝나면 확인할지(true) 취소할지(false) (생략 가능)</param>
    public void Open(string message, string confirmText, string cancelText, Action onConfirm, Action onCancel,
        float countdown = 0.0f, bool confirmOnTimeout = false)
    {
        SetAltButton(null, null);
        _messageLabel.text = message;
        _confirmText = confirmText;
        _cancelText = cancelText;
        _onConfirm = onConfirm;
        _onCancel = onCancel;
        _hasCountdown = countdown > 0.0f;
        // 카운트다운이 없으면 시간 끝 확인도 없음
        _confirmOnTimeout = _hasCountdown && confirmOnTimeout;
        _remainTime = countdown;
        _shownSeconds = Mathf.CeilToInt(countdown);
        _isPaused = false;

        _canvasGroup.interactable = true;
        gameObject.SetActive(true);
        RefreshButtonTexts();

        // 뒤로가기를 이 창이 먼저 받도록 맨 위에 올리고, 닫을 때 되돌릴 이전 선택을 기억
        // (이미 열려 있으면 내용만 바뀌고 처음 기억한 선택은 그대로)
        OpenWindow(null);

        // 키보드·패드 조작용으로 버튼을 선택 (다시 열어 내용이 바뀌었을 때도)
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
        Open(message, confirmText, cancelText, onConfirm, onCancel);
        SetAltButton(altText, onAlt);
    }

    // 세 번째 버튼을 켜고(글자가 있을 때) 세 버튼이 같은 폭으로 나눠 서게 자리를 바꾼다. 글자가 없으면 끄고 2개 자리로 되돌린다.
    private void SetAltButton(string altText, Action onAlt)
    {
        if (_altButton == null)
        {
            return;
        }

        bool isUsed = !string.IsNullOrEmpty(altText);
        _onAlt = isUsed ? onAlt : null;
        _altButton.gameObject.SetActive(isUsed);
        SetNavigation(isUsed);

        RectTransform cancelRect = (RectTransform)_cancelButton.transform;
        RectTransform confirmRect = (RectTransform)_confirmButton.transform;

        if (!_hasLayout)
        {
            _hasLayout = true;
            _cancelAnchorMin = cancelRect.anchorMin;
            _cancelAnchorMax = cancelRect.anchorMax;
            _confirmAnchorMin = confirmRect.anchorMin;
            _confirmAnchorMax = confirmRect.anchorMax;
        }

        if (!isUsed)
        {
            cancelRect.anchorMin = _cancelAnchorMin;
            cancelRect.anchorMax = _cancelAnchorMax;
            confirmRect.anchorMin = _confirmAnchorMin;
            confirmRect.anchorMax = _confirmAnchorMax;
            return;
        }

        _altLabel.text = altText;

        // 왼쪽 끝(취소 시작)부터 오른쪽 끝(확인 끝)까지를 3칸으로 나눔. 칸 사이 간격은 2개일 때와 같게
        float left = _cancelAnchorMin.x;
        float right = _confirmAnchorMax.x;
        float gap = _confirmAnchorMin.x - _cancelAnchorMax.x;
        float width = (right - left - gap * 2.0f) / 3.0f;
        RectTransform altRect = (RectTransform)_altButton.transform;

        SetHorizontalAnchors(cancelRect, left, left + width);
        SetHorizontalAnchors(altRect, left + width + gap, left + width * 2.0f + gap);
        SetHorizontalAnchors(confirmRect, right - width, right);
    }

    // 좌우 이동을 창 안 버튼끼리만: 취소 ↔ (세 번째) ↔ 확인. 위아래는 없음 (자동 이동이면 뒤의 화면으로 빠져나감)
    private void SetNavigation(bool hasAlt)
    {
        Selectable middleOrConfirm = hasAlt ? _altButton : (Selectable)_confirmButton;
        Selectable middleOrCancel = hasAlt ? _altButton : (Selectable)_cancelButton;

        _cancelButton.navigation = MakeNavigation(null, middleOrConfirm);
        _confirmButton.navigation = MakeNavigation(middleOrCancel, null);
        _altButton.navigation = MakeNavigation(_cancelButton, _confirmButton);
    }

    private static Navigation MakeNavigation(Selectable left, Selectable right)
    {
        Navigation navigation = new Navigation();
        navigation.mode = Navigation.Mode.Explicit;
        navigation.selectOnLeft = left;
        navigation.selectOnRight = right;
        return navigation;
    }

    private static void SetHorizontalAnchors(RectTransform rect, float min, float max)
    {
        rect.anchorMin = new Vector2(min, rect.anchorMin.y);
        rect.anchorMax = new Vector2(max, rect.anchorMax.y);
    }

    /// <summary>세 번째 버튼을 실행하고 창을 닫는다.</summary>
    public void Alt()
    {
        if (IsOpen)
        {
            Finish(_onAlt, true);
        }
    }

    /// <summary>확인을 실행하고 창을 닫는다.</summary>
    public void Confirm()
    {
        if (IsOpen)
        {
            Finish(_onConfirm, true);
        }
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

        string countText = " (" + _shownSeconds + ")";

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
    /// </summary>
    private void SelectDefaultButton()
    {
        if (EventSystem.current == null)
        {
            return;
        }

        Button button = _confirmOnTimeout ? _confirmButton : _cancelButton;
        EventSystem.current.SetSelectedGameObject(button.gameObject);
    }
}
