using UnityEngine;

/// <summary>
/// 장치별 아이콘 데이터(CInputIconData) 5개를 묶은 데이터베이스. 아이콘을 보여 주는 UI는 이 에셋 하나만 연결한다.
/// - 키보드·마우스 바인딩은 Keyboard 표, 패드 바인딩은 지금 쓰는 패드 종류의 표에서 찾는다.
/// - 찾지 못하면 Generic 표에서 한 번 더 찾는다.
/// - 그래도 없으면 TextKeyIcon(빈 키 모양) 위에 글자를 얹어 보여 준다. (CInputPromptIcon에서 처리)
/// </summary>
[CreateAssetMenu(fileName = "InputIconDatabase", menuName = "InputData/Input Icon Database")]
public class CInputIconDatabase : ScriptableObject
{
    #region 상수
    private const string KeyboardLayout = "Keyboard";
    private const string MouseLayout = "Mouse";
    private const string JoystickLayout = "Joystick";
    #endregion

    #region 인스펙터
    [Header("장치별 표")]
    [SerializeField] private CInputIconData _keyboard;
    [SerializeField] private CInputIconData _xbox;
    [SerializeField] private CInputIconData _playStation;
    [SerializeField] private CInputIconData _switch;
    [SerializeField] private CInputIconData _generic;

    [Header("표에 없는 키")]
    [SerializeField] private Sprite _textKeyIcon;
    #endregion

    #region 프로퍼티
    public Sprite TextKeyIcon => _textKeyIcon;
    #endregion

    /// <summary>
    /// 바인딩의 장치 이름(deviceLayout)과 컨트롤 이름(controlPath)으로 아이콘을 찾는다. 없으면 null.
    /// 두 값은 InputAction.GetBindingDisplayString(index, out deviceLayout, out controlPath)로 얻는다.
    /// </summary>
    public Sprite FindIcon(string deviceLayout, string controlPath)
    {
        CInputIconData table = GetTable(deviceLayout);
        Sprite icon = table != null ? table.FindIcon(controlPath) : null;

        if (icon == null && _generic != null)
        {
            icon = _generic.FindIcon(controlPath);
        }

        return icon;
    }

    private CInputIconData GetTable(string deviceLayout)
    {
        if (deviceLayout == KeyboardLayout || deviceLayout == MouseLayout)
        {
            return _keyboard;
        }

        if (deviceLayout == JoystickLayout)
        {
            return _generic;
        }

        // 패드 바인딩은 <Gamepad>/buttonSouth처럼 공통 이름이라, 실제로 쓰는 패드 종류로 표를 고른다.
        switch (CInputDeviceWatcher.GamepadType)
        {
            case EInputDeviceType.Xbox:
                return _xbox;
            case EInputDeviceType.PlayStation:
                return _playStation;
            case EInputDeviceType.Switch:
                return _switch;
            default:
                return _generic;
        }
    }
}
