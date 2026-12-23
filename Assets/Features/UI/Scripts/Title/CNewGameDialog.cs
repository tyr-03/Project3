using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
진행 기록이 있을 때 새 게임을 시작하면 기록이 지워지고 되돌릴 수 없다.
실수로 누르지 않도록, 정해진 확인 문구를 입력해야 [확인] 버튼이 켜진다.

- 문구는 입력칸에 직접 치거나, 글자 버튼(_letterButtons)과 지우기 버튼으로 입력한다.
  글자 버튼은 버튼 안 글자를 그대로 입력한다.
- 대소문자와 앞뒤 공백은 구분하지 않는다.
- 이 창은 결과(OnConfirmed / OnCancelled)만 알린다. 기록을 지우고 캠프로 가는 일은 CTitleMenu가 한다.
- 확인·취소 때는 창 오브젝트만 끈다. 창 닫기 등록은 OnDisable의 CloseWindow(false)가 하고,
  선택은 결과를 받은 CTitleMenu가 메뉴 버튼으로 옮긴다.
*/
#endregion
/// <summary>
/// 새 게임 확인 창. 확인 문구를 입력해야 [확인]이 켜지고, 고른 결과만 이벤트로 알린다.
/// 사용 방법
///  - Open()으로 연다. 열 때마다 입력이 비워지고 [취소]가 먼저 선택된다.
///  - OnConfirmed / OnCancelled를 구독해 결과를 받는다. 뒤로가기는 취소로 처리한다.
/// </summary>
public class CNewGameDialog : CUIWindow
{
    #region 상수
    private const string Phrase = "RESET";
    private const string GuideFormat = "계속하려면 <color=#{0}>{1}</color>을 입력하세요.";
    #endregion

    #region 인스펙터
    [SerializeField] private TMP_Text _guideLabel;
    [SerializeField] private TMP_InputField _inputField;
    [SerializeField] private Button _confirmButton;
    [SerializeField] private Button _cancelButton;
    [SerializeField] private Button[] _letterButtons;
    [SerializeField] private Button _eraseButton;
    [SerializeField] private Color32 _phraseColor = new Color32(130, 223, 255, 255);
    [Tooltip("고른 버튼에 붙는 모서리 테두리 (없어도 됨)")]
    [SerializeField] private RectTransform _focusFrame;
    [SerializeField] private float _focusPadding = 12.0f;

    [Header("확인 버튼 꺼짐/켜짐 모양 (없어도 됨)")]
    [SerializeField] private TMP_Text _confirmLabel;
    [SerializeField] private GameObject _confirmStripe;     // 켜졌을 때만 보이는 빗금
    [SerializeField] private Color _confirmOnText = new Color(0.051f, 0.114f, 0.169f, 1f);    // #0D1D2B
    [SerializeField] private Color _confirmOffText = new Color(0.498f, 0.576f, 0.639f, 1f);   // #7F93A3
    #endregion

    #region 이벤트
    public event Action OnConfirmed;
    public event Action OnCancelled;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_guideLabel == null || _inputField == null || _confirmButton == null || _cancelButton == null
            || _eraseButton == null || _letterButtons == null || Array.IndexOf(_letterButtons, null) >= 0)
        {
            Debug.LogError("[NewGameDialog] 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        _guideLabel.text = string.Format(GuideFormat, ColorUtility.ToHtmlStringRGB(_phraseColor), Phrase);

        #region BindEvents
        _inputField.onValueChanged.AddListener(OnInputChanged);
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

    private void LateUpdate()
    {
        UpdateFocusFrame();
    }
    #endregion

    // 고른 것이 이 창의 버튼이면 모서리 테두리를 그 버튼으로 옮긴다. (입력칸·다른 곳이면 숨김)
    private void UpdateFocusFrame()
    {
        if (_focusFrame == null)
        {
            return;
        }

        GameObject current = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        bool isMine = current != null && current.GetComponent<Button>() != null && current.transform.IsChildOf(transform);

        if (!isMine)
        {
            CFocusFrame.SetVisible(_focusFrame, false);
            return;
        }

        if (_focusFrame.parent != current.transform)
        {
            CFocusFrame.Attach(_focusFrame, current.transform, _focusPadding);
        }

        CFocusFrame.SetVisible(_focusFrame, true);
    }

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

    private void OnInputChanged(string text)
    {
        SetConfirmReady(IsPhraseMatched(text));
    }

    // 문구가 맞으면 확인 버튼을 켜고 글자색·빗금도 켜진 모양으로
    private void SetConfirmReady(bool ready)
    {
        _confirmButton.interactable = ready;

        if (_confirmLabel != null)
        {
            _confirmLabel.color = ready ? _confirmOnText : _confirmOffText;
        }

        if (_confirmStripe != null)
        {
            _confirmStripe.SetActive(ready);
        }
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
