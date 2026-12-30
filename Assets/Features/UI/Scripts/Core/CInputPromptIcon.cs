using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[그리는 순서]
Refresh()  : (액션 이름으로 쓰는 경우) 지금 장치에 맞는 바인딩 번호를 다시 찾고 Draw()를 부른다.
Draw()     : 바인딩 번호로 장치 이름, 컨트롤 이름을 얻어 아이콘 표에서 그림을 찾는다.
             그림이 있으면 그림만, 없으면 빈 키 그림 + 글자, 키가 없으면 아무것도 안 보여 준다.
장치 변경(OnDeviceChanged), 키 변경(OnBindingsChanged) 이벤트가 오면 Refresh()가 다시 불린다.
색만 바꿀 때(SetTextKeyColor)는 다시 찾지 않고 ApplyKeyColor()로 색만 칠한다.
- 아이콘 표에 없는 키는 빈 키 아이콘 위에 글자로 보여 준다.
- 키가 없는 칸(보조 조작키가 비어 있는 경우 등)은 아무것도 보여 주지 않는다.
*/
#endregion
/// <summary>
/// 키 하나를 아이콘으로 보여 주는 부품. (프리팹 UIInputPrompt) 장치나 키 설정이 바뀌면 스스로 다시 그린다.
/// 사용 방법
///  1) 인스펙터에서 액션 이름을 정한다. (예: Gameplay/Auto) 지금 쓰는 장치의 키를 스스로 찾아 보여 준다.
///  2) 코드에서 Setup(...)으로 액션을 정하거나, ShowBinding(action, bindingIndex)으로 바인딩 하나를 직접 정한다. (키 설정 화면)
///  - 장치 그룹을 고정하려면 SetGroup("Keyboard&Mouse" / "Gamepad")을 부른다.
/// </summary>
public class CInputPromptIcon : MonoBehaviour
{
    #region 상수
    // 장치 그룹 안에서 몇 번째 바인딩인지 (주 조작키 / 보조 조작키)
    private const int MainSlot = 0;
    private const int SubSlot = 1;
    #endregion

    #region 인스펙터
    [Header("아이콘")]
    [SerializeField] private CInputIconDatabase _iconDatabase;
    [SerializeField] private Image _image;
    [SerializeField] private TMP_Text _fallbackLabel;   // 표에 없는 키일 때 키 이름을 쓸 글자
    [Tooltip("키보드 단축키를 글자로 표시할 때 사용할 배경. 비어 있으면 기존 아이콘 사용")]
    [SerializeField] private Sprite _textKeyBackground;
    [Tooltip("글자 키의 배경 색 / 글자 색")]
    [SerializeField] private Color _textKeyColor = new Color32(12, 29, 44, 255);
    [SerializeField] private Color _textKeyLabelColor = Color.white;
    [Tooltip("글자 키의 좌우 여백(합계)과 폭 범위")]
    [SerializeField] private float _textKeyPadding = 14f;
    [SerializeField] private float _textKeyMinWidth = 30f;
    [SerializeField] private float _textKeyMaxWidth = 80f;
    [Tooltip("표에 없는 키를 빈 키 그림 위에 쓸 때 글자 색")]
    [SerializeField] private Color _iconLabelColor = Color.black;
    [Tooltip("켜면 아이콘 그림에도 SetTextKeyColor로 받은 색을 곱한다. 꺼진 버튼이나 쿨타임 중인 칸의 키를 흐리게 할 때 쓴다")]
    [SerializeField] private bool _tintIcon;
    [SerializeField] private bool _fitWidthToIcon = true; // 아이콘 비율에 맞춰 폭을 바꿀지 (Space처럼 긴 키 대비)

    [Header("보여 줄 입력 (코드에서 정할 때는 비워 둔다)")]
    [SerializeField] private InputActionAsset _inputActions;
    [SerializeField] private string _actionName;    // 예: Gameplay/Auto, Menu/Back
    [SerializeField] private string _partName;      // 방향 입력의 up/down/left/right, 일반 버튼은 비워 둔다
    [SerializeField] private bool _isSubKey;        // 체크하면 보조 조작키를 보여 준다
    #endregion

    #region 내부 변수
    private InputAction _action;        // 지금 보여 주는 액션
    private int _bindingIndex = -1;     // 그 액션의 바인딩 번호. -1이면 "보여 줄 키 없음"
    private string _fixedGroup;     // 비어 있으면 지금 쓰는 장치의 그룹을 따른다
    private bool _isTextKey;        // 지금 글자 키(배경 + 글자)로 그렸는지
    #endregion

    #region 프로퍼티
    // 지금 장치에 보여 줄 키가 있는지. 없으면 빈 칸으로 그려져 있다
    public bool HasKey { get; private set; }
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_iconDatabase == null || _image == null || _fallbackLabel == null)
        {
            Debug.LogError("[CInputPromptIcon] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion
    }

    private void OnEnable()
    {
        // 장치나 키 설정이 바뀌면 다시 그림
        CInputDeviceWatcher.OnDeviceChanged += HandleInputChanged;
        CKeyBindingSettings.OnBindingsChanged += HandleInputChanged;

        // 꺼져 있는 동안 바뀌었을 수 있어 켜질 때 한 번 그림
        Refresh();
    }

    private void OnDisable()
    {
        CInputDeviceWatcher.OnDeviceChanged -= HandleInputChanged;
        CKeyBindingSettings.OnBindingsChanged -= HandleInputChanged;
    }
    #endregion

    /// <summary>
    /// 액션 이름으로 보여 줄 키를 정한다. (CInputPromptLabel이 사용)
    /// </summary>
    /// <param name="inputActions">게임 전체 입력 에셋</param>
    /// <param name="actionName">"맵/액션" 형식의 이름 (예: Menu/Back)</param>
    /// <param name="partName">방향 입력의 부분 이름 (일반 버튼은 빈 문자열)</param>
    /// <param name="isSubKey">보조 조작키를 보여 줄지</param>
    public void Setup(InputActionAsset inputActions, string actionName, string partName, bool isSubKey)
    {
        _inputActions = inputActions;
        _actionName = actionName;
        _partName = partName;
        _isSubKey = isSubKey;
        Refresh();
    }

    /// <summary>
    /// 바인딩 하나를 직접 정한다. bindingIndex가 -1이면 빈 칸. (키 설정 화면)
    /// </summary>
    public void ShowBinding(InputAction action, int bindingIndex)
    {
        // 액션 이름을 비워 이후 Refresh가 와도 정해 준 바인딩 그대로 그림
        _actionName = string.Empty;
        _action = action;
        _bindingIndex = bindingIndex;
        Draw();
    }

    /// <summary>
    /// 장치 그룹을 고정한다. 빈 문자열이면 지금 쓰는 장치를 따른다.
    /// </summary>
    public void SetGroup(string group)
    {
        _fixedGroup = group;
        Refresh();
    }

    /// <summary>
    /// 글자 키의 배경 색을 바꾼다. (버튼이 켜졌거나 스킬이 준비됐을 때 강조)
    /// _tintIcon을 켠 곳에서는 아이콘 그림에 곱하는 색이 된다. (흰색이면 그림 그대로)
    /// </summary>
    /// <param name="color">배경 색</param>
    public void SetTextKeyColor(Color color)
    {
        // 강조 상태를 자주 다시 알리는 곳이 있어 같은 색이면 넘어간다
        if (_textKeyColor == color)
        {
            return;
        }

        _textKeyColor = color;

        // NullCheck 실패로 꺼진 상태면 칠하지 않음
        if (enabled)
        {
            ApplyKeyColor();
        }
    }

    // 지금 그려진 모양에 맞게 색만 칠한다. (보여 줄 키를 다시 찾지 않음)
    private void ApplyKeyColor()
    {
        if (_isTextKey)
        {
            _image.color = _textKeyColor;
            _fallbackLabel.color = _textKeyLabelColor;
        }
        else if (_tintIcon)
        {
            _image.color = _textKeyColor;
            _fallbackLabel.color = _iconLabelColor * _textKeyColor;
        }
    }

    // OnDeviceChanged 이벤트를 받았을 때
    private void HandleInputChanged()
    {
        Refresh();
    }

    /// <summary>
    /// 필요하면 바인딩을 다시 찾고 그린다.
    /// </summary>
    private void Refresh()
    {
        // NullCheck 실패로 꺼진 상태면 그리지 않음 (Setup은 꺼져 있어도 불릴 수 있음)
        if (!enabled)
        {
            return;
        }

        // 액션 이름이 있으면 지금 장치에 맞는 바인딩을 다시 찾음
        if (!string.IsNullOrEmpty(_actionName))
        {
            FindBinding();
        }

        Draw();
    }

    /// <summary>
    /// 액션 이름, 장치 그룹, 주/보조 여부로 바인딩 번호를 찾는다.
    /// </summary>
    private void FindBinding()
    {
        // 먼저 없음으로 초기화
        _action = null;
        _bindingIndex = -1;

        if (_inputActions == null)
        {
            Debug.LogWarning("[CInputPromptIcon] InputActionAsset이 없습니다.", this);
            return;
        }

        _action = _inputActions.FindAction(_actionName);

        if (_action == null)
        {
            Debug.LogWarning("[CInputPromptIcon] 액션을 찾지 못했습니다: " + _actionName, this);
            return;
        }

        string group = _fixedGroup;

        // 그룹을 고정하지 않았으면 지금 장치의 그룹
        if (string.IsNullOrEmpty(group))
        {
            group = CInputDeviceWatcher.IsKeyboard ? CKeyBindingSettings.KeyboardGroup : CKeyBindingSettings.GamepadGroup;
        }

        int slot = _isSubKey ? SubSlot : MainSlot;
        List<int> indexes = CKeyBindingSettings.FindBindingIndexes(_action, _partName, group);

        // 원하는 칸이 있을 때만 (보조키가 없으면 빈 칸)
        if (indexes.Count > slot)
        {
            _bindingIndex = indexes[slot];
        }
    }

    /// <summary>
    /// 정해진 바인딩을 그린다. (아이콘 / 빈 키 + 글자 / 빈 칸)
    /// </summary>
    private void Draw()
    {
        if (_action == null || _bindingIndex < 0)
        {
            ShowEmpty();
            return;
        }

        /*
        GetBindingDisplayString: 사람이 읽는 키 이름(예: "Esc")을 돌려주고,
        out으로 장치 이름(예: Keyboard)과 컨트롤 이름(예: escape)도 채워 준다.
        */
        string deviceLayout;
        string controlPath;
        string displayText = _action.GetBindingDisplayString
        (
            _bindingIndex,
            out deviceLayout,
            out controlPath,
            InputBinding.DisplayStringOptions.DontIncludeInteractions
        );

        // 비어 있는 보조 조작키 칸 등
        if (string.IsNullOrEmpty(controlPath))
        {
            ShowEmpty();
            return;
        }

        HasKey = true;

        if (_textKeyBackground != null)
        {
            if (deviceLayout == "Keyboard")
            {
                _isTextKey = true;
                _image.type = Image.Type.Sliced;
                ApplyKeyColor();
                ShowText(_textKeyBackground, displayText.ToUpperInvariant());
                float width = Mathf.Clamp(_fallbackLabel.GetPreferredValues(_fallbackLabel.text).x + _textKeyPadding, _textKeyMinWidth, _textKeyMaxWidth);
                ((RectTransform)transform).SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
                // 버튼 안에서 글자와 나란히 놓인 경우 폭이 바뀐 만큼 다시 정렬
                LayoutRebuilder.MarkLayoutForRebuild((RectTransform)transform);
                return;
            }

            _image.type = Image.Type.Simple;
            _image.color = Color.white;
            _fallbackLabel.color = _iconLabelColor;
        }

        _isTextKey = false;

        ApplyKeyColor();

        Sprite icon = _iconDatabase.FindIcon(deviceLayout, controlPath);

        // 아이콘이 있으면 그림만
        if (icon != null)
        {
            _image.sprite = icon;
            _image.enabled = true;
            _fallbackLabel.gameObject.SetActive(false);
            FitWidth(icon);
            return;
        }

        // 표에 없는 키는 빈 키 모양 위에 키 이름
        ShowText(_iconDatabase.TextKeyIcon, displayText);
    }

    /// <summary>
    /// 빈 키 모양 위에 글자를 얹어 보여 준다.
    /// </summary>
    private void ShowText(Sprite background, string text)
    {
        _image.sprite = background;
        _image.enabled = true;
        _fallbackLabel.gameObject.SetActive(true);
        _fallbackLabel.text = text;
        FitWidth(background);
    }

    // 아이콘 비율대로 폭을 맞춤 (pivot이 왼쪽이면 오른쪽으로만 늘어남)
    private void FitWidth(Sprite sprite)
    {
        if (!_fitWidthToIcon || sprite == null)
        {
            return;
        }

        // Setup이 Awake보다 먼저 불릴 수 있어 여기서 가져옴
        RectTransform rectTransform = (RectTransform)transform;
        LayoutElement layoutElement = GetComponent<LayoutElement>();

        // 높이는 그대로, 폭 = 높이 × 비율
        float aspect = sprite.rect.width / sprite.rect.height;
        rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, rectTransform.rect.height * aspect);

        // Layout Group 안이면 LayoutElement의 희망 폭도 맞춤
        if (layoutElement != null && layoutElement.preferredHeight > 0.0f)
        {
            layoutElement.preferredWidth = layoutElement.preferredHeight * aspect;
        }
    }

    // 키가 없는 칸은 그림과 글자만 숨김 (오브젝트를 끄면 레이아웃 자리까지 사라짐)
    private void ShowEmpty()
    {
        HasKey = false;
        _image.enabled = false;
        _fallbackLabel.gameObject.SetActive(false);
    }
}
