using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 키 하나를 아이콘으로 보여 주는 부품. (프리팹 UIInputPrompt)
/// 쓰는 방법은 두 가지이다.
/// 1) 인스펙터에서 액션 이름을 정한다. (예: Combat/Auto) 지금 쓰는 장치의 키를 스스로 찾아 보여 준다.
/// 2) 코드에서 ShowBinding(action, bindingIndex)으로 바인딩 하나를 직접 정한다. (키 설정 화면)
/// - 키가 없는 칸(보조 조작키가 비어 있는 경우 등)은 아무것도 보여 주지 않는다.
/// - 장치가 바뀌거나 키 설정이 바뀌면 자동으로 다시 그린다.
/// - 아이콘 표에 없는 키는 빈 키 아이콘 위에 글자로 보여 준다.
/// </summary>
public class CInputPromptIcon : MonoBehaviour
{
    #region 상수
    private const int MainSlot = 0;
    private const int SubSlot = 1;
    #endregion

    #region 인스펙터
    [Header("아이콘")]
    [SerializeField] private CInputIconDatabase _iconDatabase;
    [SerializeField] private Image _image;
    [SerializeField] private TMP_Text _fallbackLabel;

    [Header("보여 줄 입력 (코드에서 정할 때는 비워 둔다)")]
    [SerializeField] private InputActionAsset _inputActions;
    [SerializeField] private string _actionName;    // 예: Combat/Auto, Menu/Back
    [SerializeField] private string _partName;      // 방향 입력의 up/down/left/right, 일반 버튼은 비워 둔다
    [SerializeField] private bool _isSubKey;        // 체크하면 보조 조작키를 보여 준다
    #endregion

    #region 내부 변수
    private InputAction _action;
    private int _bindingIndex = -1;
    private string _fixedGroup;     // 비어 있으면 지금 쓰는 장치의 그룹을 따른다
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
        CInputDeviceWatcher.OnDeviceChanged += Refresh;
        CKeyBindingSettings.OnBindingsChanged += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        CInputDeviceWatcher.OnDeviceChanged -= Refresh;
        CKeyBindingSettings.OnBindingsChanged -= Refresh;
    }
    #endregion

    /// <summary>
    /// 액션 이름으로 보여 줄 키를 정한다. (CInputPromptLabel이 문장 속 {액션}을 만들 때 사용)
    /// </summary>
    public void Setup(InputActionAsset inputActions, string actionName, string partName, bool isSubKey)
    {
        _inputActions = inputActions;
        _actionName = actionName;
        _partName = partName;
        _isSubKey = isSubKey;
        Refresh();
    }

    /// <summary>
    /// 바인딩 하나를 직접 정한다. bindingIndex가 -1이면 빈 칸으로 둔다. (키 설정 화면의 칸)
    /// </summary>
    public void ShowBinding(InputAction action, int bindingIndex)
    {
        _actionName = string.Empty;
        _action = action;
        _bindingIndex = bindingIndex;
        Draw();
    }

    /// <summary>
    /// 장치 그룹(CKeyBindingSettings.KeyboardGroup / GamepadGroup)을 고정한다. 빈 문자열이면 지금 쓰는 장치를 따른다.
    /// </summary>
    public void SetGroup(string group)
    {
        _fixedGroup = group;
        Refresh();
    }

    private void Refresh()
    {
        if (!enabled)
        {
            return;
        }

        // 액션 이름이 있으면 지금 장치에 맞는 바인딩을 다시 찾는다.
        if (!string.IsNullOrEmpty(_actionName))
        {
            FindBinding();
        }

        Draw();
    }

    private void FindBinding()
    {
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

        if (string.IsNullOrEmpty(group))
        {
            group = CInputDeviceWatcher.IsKeyboard ? CKeyBindingSettings.KeyboardGroup : CKeyBindingSettings.GamepadGroup;
        }

        int slot = _isSubKey ? SubSlot : MainSlot;
        var indexes = CKeyBindingSettings.FindBindingIndexes(_action, _partName, group);

        if (indexes.Count > slot)
        {
            _bindingIndex = indexes[slot];
        }
    }

    private void Draw()
    {
        if (_action == null || _bindingIndex < 0)
        {
            ShowEmpty();
            return;
        }

        string deviceLayout;
        string controlPath;
        string displayText = _action.GetBindingDisplayString
        (
            _bindingIndex,
            out deviceLayout,
            out controlPath,
            InputBinding.DisplayStringOptions.DontIncludeInteractions
        );

        // 비어 있는 보조 조작키 칸처럼 키가 정해지지 않은 바인딩
        if (string.IsNullOrEmpty(controlPath))
        {
            ShowEmpty();
            return;
        }

        Sprite icon = _iconDatabase.FindIcon(deviceLayout, controlPath);

        if (icon != null)
        {
            _image.sprite = icon;
            _image.enabled = true;
            _fallbackLabel.gameObject.SetActive(false);
            return;
        }

        // 표에 없는 키: 빈 키 모양 위에 키 이름을 쓴다.
        ShowText(_iconDatabase.TextKeyIcon, displayText);
    }

    private void ShowText(Sprite background, string text)
    {
        _image.sprite = background;
        _image.enabled = true;
        _fallbackLabel.gameObject.SetActive(true);
        _fallbackLabel.text = text;
    }

    // 키가 없는 칸은 비워 둔다.
    private void ShowEmpty()
    {
        _image.enabled = false;
        _fallbackLabel.gameObject.SetActive(false);
    }
}
