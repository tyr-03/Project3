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
- 열린 채로 꺼지면(부모 패널이 닫히는 등) 취소로 처리한다.
*/
#endregion
/// <summary>
/// 공용 확인 창 (확인 / 취소 버튼 2개, 카운트다운 선택). 프리팹 UIConfirmDialog.
/// 사용 방법
///  - 쓰는 창 안에 UIConfirmDialog를 넣고 인스펙터로 연결한 뒤, Open(문구, 확인 글자, 취소 글자, 확인 시 함수, 취소 시 함수, 초, 시간 끝나면 확인?)을 부른다.
///    예) _confirmDialog.Open("캠프로 돌아갈까요?", "확인", "취소", GoToCamp, null);
///  - 뒤로가기는 연 쪽에서 Cancel()을 부른다. 일시정지 중에는 SetPaused(true)로 멈춘다. IsOpen으로 열려 있는지 확인한다.
/// </summary>
public class CConfirmDialog : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private TMP_Text _messageLabel;
    [SerializeField] private Button _confirmButton;
    [SerializeField] private TMP_Text _confirmLabel;
    [SerializeField] private Button _cancelButton;
    [SerializeField] private TMP_Text _cancelLabel;
    #endregion

    #region 내부 변수
    // Open에서 받은 값 (버튼이 눌리거나 시간이 끝날 때까지 보관)
    private Action _onConfirm;          // 확인 시 실행할 함수
    private Action _onCancel;           // 취소 시 실행할 함수
    private string _confirmText;        // 확인 버튼 원래 글자 (뒤에 남은 초를 붙이기 전)
    private string _cancelText;         // 취소 버튼 원래 글자
    private bool _isOpen;               // 창이 열려 있는지
    private bool _isPaused;             // 잠시 멈춤 상태인지 (SetPaused)
    private bool _hasCountdown;         // 카운트다운을 쓰는지
    private bool _confirmOnTimeout;     // 시간이 끝나면 확인(true)인지 취소(false)인지
    private float _remainTime;          // 남은 시간(초, 소수)
    private int _shownSeconds;          // 화면에 표시 중인 남은 초(정수). 바뀔 때만 글자를 다시 쓴다.
    private GameObject _previousSelected; // 창을 열기 전에 선택돼 있던 UI. 닫을 때 다시 선택한다.
    #endregion

    #region 프로퍼티
    // 창이 열려 있으면 true (뒤로가기 처리 순서 판단용)
    public bool IsOpen => _isOpen;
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
    }

    private void OnDisable()
    {
        // 열린 채로 꺼지면 취소 처리 (꺼지는 중에는 SetActive를 못 부르므로 hide = false)
        if (_isOpen)
        {
            Finish(_onCancel, false);
        }
    }

    private void Update()
    {
        if (!_isOpen || !_hasCountdown || _isPaused)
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
        _isOpen = true;

        _canvasGroup.interactable = true;
        gameObject.SetActive(true);
        RefreshButtonTexts();

        // 키보드·패드 조작용으로 버튼을 선택하고, 닫을 때 되돌릴 이전 선택을 기억
        if (EventSystem.current != null)
        {
            _previousSelected = EventSystem.current.currentSelectedGameObject;
            SelectDefaultButton();
        }
    }

    /// <summary>확인을 실행하고 창을 닫는다.</summary>
    public void Confirm()
    {
        if (_isOpen)
        {
            Finish(_onConfirm, true);
        }
    }

    /// <summary>취소를 실행하고 창을 닫는다. 연 쪽이 뒤로가기 입력을 받았을 때도 부른다.</summary>
    public void Cancel()
    {
        if (_isOpen)
        {
            Finish(_onCancel, true);
        }
    }

    /// <summary>
    /// 창을 잠시 멈춘다. 카운트다운이 멈추고 버튼도 누를 수 없다. (예: 일시정지 메뉴가 열려 있을 때)
    /// </summary>
    public void SetPaused(bool isPaused)
    {
        _isPaused = isPaused;
        _canvasGroup.interactable = !isPaused;

        // 다시 이어갈 때 기본 버튼을 다시 선택
        if (!isPaused && _isOpen)
        {
            SelectDefaultButton();
        }
    }

    // 창을 닫고 함수 실행. 실행되는 함수가 다시 Open을 부를 수 있어 닫기를 먼저 한다.
    private void Finish(Action action, bool hide)
    {
        _isOpen = false;
        _onConfirm = null;
        _onCancel = null;

        if (hide)
        {
            gameObject.SetActive(false);
            RestoreSelection();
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

    // 열기 전 선택했던 UI가 아직 보이면 다시 선택
    private void RestoreSelection()
    {
        if (EventSystem.current == null)
        {
            return;
        }

        if (_previousSelected != null && _previousSelected.activeInHierarchy)
        {
            EventSystem.current.SetSelectedGameObject(_previousSelected);
        }

        _previousSelected = null;
    }
}
