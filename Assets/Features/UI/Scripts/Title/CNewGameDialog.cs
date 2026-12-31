using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 새 게임 확인 창. 확인 문구를 입력해야 [새 게임 시작]이 켜지고, 고른 결과만 이벤트로 알린다.
/// 사용 방법
///  - Open()으로 연다. 열 때마다 입력이 비워지고 [취소]가 먼저 선택된다.
///  - OnConfirmed / OnCancelled를 구독해 결과를 받는다. 뒤로가기는 취소로 처리한다.
/// </summary>
public class CNewGameDialog : CUIWindow
{
    #region 상수
    private const string Phrase = "RESET";
    #endregion

    #region 인스펙터
    [SerializeField] private TMP_InputField _inputField;
    [Tooltip("입력칸이 비었을 때 흐리게 보이는 문구")]
    [SerializeField] private TMP_Text _phraseLabel;
    [SerializeField] private Button _confirmButton;
    [SerializeField] private Button _cancelButton;
    [SerializeField] private Button[] _letterButtons;
    [SerializeField] private Button _eraseButton;

    [Header("새 게임 시작 버튼이 꺼져 있을 때")]
    [SerializeField] private CanvasGroup _confirmGroup;
    [SerializeField] private float _confirmOffAlpha = 0.4f;
    #endregion

    #region 이벤트
    public event Action OnConfirmed;
    public event Action OnCancelled;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_inputField == null || _phraseLabel == null || _confirmButton == null || _cancelButton == null || _confirmGroup == null
            || _eraseButton == null || _letterButtons == null || Array.IndexOf(_letterButtons, null) >= 0)
        {
            Debug.LogError("[NewGameDialog] 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        _phraseLabel.text = Phrase;

        #region BindEvents
        _inputField.onValueChanged.AddListener(HandleInputChanged);
        _confirmButton.onClick.AddListener(OnClickConfirm);
        _cancelButton.onClick.AddListener(OnClickCancel);
        _eraseButton.onClick.AddListener(OnClickErase);

        foreach (Button button in _letterButtons)
        {
            TMP_Text label = button.GetComponentInChildren<TMP_Text>();

            if (label == null)
            {
                Debug.LogError("[NewGameDialog] 글자 버튼 안에 TMP_Text가 없습니다.", button);
                continue;
            }

            string letter = label.text;
            button.onClick.AddListener(() => OnClickLetter(letter));
        }
        #endregion
    }

    private void OnDisable()
    {
        CloseWindow(false);
    }
    #endregion

    /// <summary>
    /// 이전 입력을 비우고 취소 버튼부터 선택한다.
    /// </summary>
    public void Open()
    {
        if (IsOpen)
        {
            return;
        }

        gameObject.SetActive(true);
        _inputField.SetTextWithoutNotify(string.Empty);
        SetConfirmReady(false);
        OpenWindow(_cancelButton.gameObject);
    }

    /// <summary>
    /// 뒤로가기는 입력 내용과 관계없이 취소한다.
    /// </summary>
    public override bool HandleBack()
    {
        if (!IsOpen)
        {
            return false;
        }

        OnClickCancel();
        return true;
    }

    private bool IsPhraseMatched(string text)
    {
        return string.Equals(text.Trim(), Phrase, StringComparison.OrdinalIgnoreCase);
    }

    private void HandleInputChanged(string text)
    {
        SetConfirmReady(IsPhraseMatched(text));
    }

    // 문구가 맞을 때만 버튼을 켜고, 꺼져 있으면 흐리게 한다
    private void SetConfirmReady(bool ready)
    {
        _confirmButton.interactable = ready;
        _confirmGroup.alpha = ready ? 1.0f : _confirmOffAlpha;
    }

    #region 버튼
    private void OnClickLetter(string letter)
    {
        _inputField.text += letter;
    }

    private void OnClickErase()
    {
        if (_inputField.text.Length > 0)
        {
            _inputField.text = _inputField.text.Substring(0, _inputField.text.Length - 1);
        }
    }

    private void OnClickConfirm()
    {
        if (!IsOpen || !IsPhraseMatched(_inputField.text))
        {
            return;
        }

        gameObject.SetActive(false);
        OnConfirmed?.Invoke();
    }

    private void OnClickCancel()
    {
        if (!IsOpen)
        {
            return;
        }

        gameObject.SetActive(false);
        OnCancelled?.Invoke();
    }
    #endregion
}
