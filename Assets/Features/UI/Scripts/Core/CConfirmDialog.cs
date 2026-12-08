using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 공용 확인 창 (확인 / 취소 버튼 2개).
/// - Open으로 문구와 버튼 글자, 확인·취소 시 실행할 함수를 넘긴다.
/// - countdown을 주면 시간이 끝났을 때 confirmOnTimeout에 따라 확인 또는 취소를 실행하고, 그 버튼 글자 옆에 남은 초를 보여 준다.
/// - 처음 선택되는 버튼은 시간이 끝났을 때 실행되는 쪽(카운트다운이 없으면 취소)이다.
/// - 뒤로가기 입력은 창을 연 쪽에서 Cancel()을 불러 처리한다.
/// - 열린 채로 꺼지면(부모 패널이 닫히는 등) 취소로 처리한다.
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
    private Action _onConfirm;
    private Action _onCancel;
    private string _confirmText;
    private string _cancelText;
    private bool _isOpen;
    private bool _isPaused;
    private bool _hasCountdown;
    private bool _confirmOnTimeout;
    private float _remainTime;
    private int _shownSeconds;
    private GameObject _previousSelected;
    #endregion

    #region 프로퍼티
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

        // 자기 자식 UI의 리스너는 패널과 수명이 같으므로 처음 한 번만 등록한다.
        _confirmButton.onClick.AddListener(Confirm);
        _cancelButton.onClick.AddListener(Cancel);
    }

    private void OnDisable()
    {
        // 열린 채로 꺼지면 취소로 처리한다. (꺼지는 중에는 SetActive를 부를 수 없어서 창은 그대로 둔다)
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

        // 일시정지로 Time.timeScale이 0이어도 흐르도록 unscaledDeltaTime을 쓴다.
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

        int seconds = Mathf.CeilToInt(_remainTime);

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
    public void Open(string message, string confirmText, string cancelText, Action onConfirm, Action onCancel,
        float countdown = 0.0f, bool confirmOnTimeout = false)
    {
        _messageLabel.text = message;
        _confirmText = confirmText;
        _cancelText = cancelText;
        _onConfirm = onConfirm;
        _onCancel = onCancel;
        _hasCountdown = countdown > 0.0f;
        _confirmOnTimeout = _hasCountdown && confirmOnTimeout;
        _remainTime = countdown;
        _shownSeconds = Mathf.CeilToInt(countdown);
        _isPaused = false;
        _isOpen = true;

        _canvasGroup.interactable = true;
        gameObject.SetActive(true);
        RefreshButtonTexts();

        if (EventSystem.current != null)
        {
            _previousSelected = EventSystem.current.currentSelectedGameObject;
            SelectDefaultButton();
        }
    }

    public void Confirm()
    {
        if (_isOpen)
        {
            Finish(_onConfirm, true);
        }
    }

    public void Cancel()
    {
        if (_isOpen)
        {
            Finish(_onCancel, true);
        }
    }

    /// <summary>
    /// 창을 잠시 멈춘다. 멈춘 동안에는 카운트다운이 흐르지 않고 버튼도 누를 수 없다. (예: 일시정지 메뉴가 열려 있을 때)
    /// </summary>
    public void SetPaused(bool isPaused)
    {
        _isPaused = isPaused;
        _canvasGroup.interactable = !isPaused;

        if (!isPaused && _isOpen)
        {
            SelectDefaultButton();
        }
    }

    // 창을 닫고 함수를 실행한다. 실행되는 함수가 다시 Open을 부를 수 있으므로 닫는 처리를 먼저 한다.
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

    private void SelectDefaultButton()
    {
        if (EventSystem.current == null)
        {
            return;
        }

        Button button = _confirmOnTimeout ? _confirmButton : _cancelButton;
        EventSystem.current.SetSelectedGameObject(button.gameObject);
    }

    // 창을 열기 전에 선택돼 있던 UI가 아직 보이면 다시 선택한다.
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
