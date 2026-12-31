/// <summary>
/// 입력 장치 종류 (키보드, 마우스는 하나로 봄)
/// </summary>
public enum EInputDeviceType
{
    // 키보드, 마우스
    Keyboard,
    // Xbox (XInput). 패드를 안 썼을 때 기본값
    Xbox,
    // PlayStation (DualShock / DualSense)
    PlayStation,
    // Switch Pro 컨트롤러
    Switch,
    // 그 외 패드, 조이스틱 (공통 아이콘 표)
    Generic
}
