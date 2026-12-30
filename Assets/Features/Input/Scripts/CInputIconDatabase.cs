using UnityEngine;

#region 상세 설명
/*
- 키보드, 마우스 바인딩은 Keyboard 표, 패드 바인딩은 지금 쓰는 패드 종류의 표에서 찾는다.
- 찾지 못하면 Generic 표에서 한 번 더 찾고, 그래도 없으면 TextKeyIcon(빈 키 모양) 위에 글자를 얹어 보여 준다. (CInputPromptIcon에서 처리)
*/
#endregion
/// <summary>
/// 장치별 아이콘 데이터(CInputIconData) 5개를 묶은 데이터베이스
/// 사용 방법
///  - 아이콘을 보여 주는 UI는 이 에셋 하나만 연결하고 FindIcon(장치 레이아웃 이름, 컨트롤 이름) 호출
/// </summary>
[CreateAssetMenu(fileName = "InputIconDatabase", menuName = "InputData/Input Icon Database")]
public class CInputIconDatabase : ScriptableObject
{
    #region 상수
    // Input System 장치 레이아웃 이름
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
    // 아이콘이 없는 키용 빈 키 모양 (위에 글자를 얹음)
    [SerializeField] private Sprite _textKeyIcon;
    #endregion

    #region 프로퍼티
    // 표에 없는 키를 그릴 빈 키 스프라이트
    public Sprite TextKeyIcon => _textKeyIcon;
    #endregion

    /// <summary>
    /// 바인딩의 장치 이름(deviceLayout)과 컨트롤 이름(controlPath)으로 아이콘 탐색
    /// 두 값은 InputAction.GetBindingDisplayString(index, out deviceLayout, out controlPath)로 얻는다.
    /// </summary>
    /// <param name="deviceLayout">장치 이름 (예: Keyboard, Gamepad)</param>
    /// <param name="controlPath">컨트롤 이름 (예: space, buttonSouth)</param>
    public Sprite FindIcon(string deviceLayout, string controlPath)
    {
        // 1. 장치에 맞는 표에서 찾기
        CInputIconData table = GetTable(deviceLayout);
        Sprite icon = table != null ? table.FindIcon(controlPath) : null;

        // 2. 없으면 Generic 표에서 찾기
        if (icon == null && _generic != null)
        {
            icon = _generic.FindIcon(controlPath);
        }

        // 3. 그래도 없으면 null (UI에서 글자로 그림)
        return icon;
    }

    /// <summary>
    /// 장치 이름을 보고 어느 표에서 찾을지 고른다.
    /// </summary>
    private CInputIconData GetTable(string deviceLayout)
    {
        // 키보드, 마우스는 같은 표
        if (deviceLayout == KeyboardLayout || deviceLayout == MouseLayout)
        {
            return _keyboard;
        }

        // 일반 조이스틱은 공통 표
        if (deviceLayout == JoystickLayout)
        {
            return _generic;
        }

        // 패드는 실제로 쓰는 패드 종류의 표 (같은 buttonSouth도 Xbox는 A, PS는 X)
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
