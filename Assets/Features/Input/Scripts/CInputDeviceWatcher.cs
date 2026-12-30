using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.Switch;
using UnityEngine.InputSystem.XInput;

#region 상세 설명
/*
[왜 static 클래스인가]
장치 정보는 게임 전체에서 하나만 있으면 되고, 씬이 바뀌어도 유지돼야 한다.
MonoBehaviour 싱글톤으로 만들면 씬에 오브젝트를 두어야 하지만,
static 클래스 + RuntimeInitializeOnLoadMethod를 쓰면 오브젝트 없이 게임 시작 때 자동으로 준비된다.

- 액션이 실행될 때(performed) 그 입력이 들어온 장치를 확인한다.
- 키보드와 마우스는 Keyboard 하나로 본다.
- GamepadType은 마지막으로 쓴 패드 종류이다. 패드를 한 번도 쓰지 않았으면 Xbox로 본다. (키 설정의 게임패드 탭에서 사용)
*/
#endregion
/// <summary>
/// 마지막으로 입력한 장치 종류(키보드 / 패드 종류)를 기억하고, 바뀌면 알린다. 씬에 둘 필요 없이 게임 시작 때 자동으로 준비된다.
/// 사용 방법
///  - 지금 장치는 CInputDeviceWatcher.Current, 마지막 패드 종류는 GamepadType으로 읽는다.
///  - 장치가 바뀔 때 다시 그려야 하는 UI(키 아이콘 등)는 OnDeviceChanged를 구독한다.
/// </summary>
public static class CInputDeviceWatcher
{
    #region 내부 변수
    private static EInputDeviceType _current = EInputDeviceType.Keyboard;
    private static EInputDeviceType _gamepadType = EInputDeviceType.Xbox;
    #endregion

    #region 프로퍼티
    // 현재 쓰고 있는 장치 종류
    public static EInputDeviceType Current => _current;

    // 마지막으로 쓴 패드 종류
    public static EInputDeviceType GamepadType => _gamepadType;
    public static bool IsKeyboard => _current == EInputDeviceType.Keyboard;
    #endregion

    #region 이벤트
    /// <summary>
    /// 장치 종류가 바뀐 순간 한 번 호출
    /// </summary>
    public static event Action OnDeviceChanged;
    #endregion

    // 첫 씬이 열리기 전에 자동으로 준비
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        // InputSystem.onActionChange: 어떤 액션이든 상태가 바뀌면 불리는 전역 알림
        InputSystem.onActionChange -= HandleActionChange;
        InputSystem.onActionChange += HandleActionChange;
    }

    /// <summary>
    /// 장치가 어떤 종류인지 알려 준다. 키보드, 마우스가 아니고 Xbox, PS, Switch 패드도 아니면 Generic이다.
    /// </summary>
    /// <param name="device">확인할 입력 장치</param>
    public static EInputDeviceType GetDeviceType(InputDevice device)
    {
        if (device is Keyboard || device is Mouse)
        {
            return EInputDeviceType.Keyboard;
        }

        if (device is XInputController)
        {
            return EInputDeviceType.Xbox;
        }

        if (device is DualShockGamepad)
        {
            return EInputDeviceType.PlayStation;
        }

        if (device is SwitchProControllerHID)
        {
            return EInputDeviceType.Switch;
        }

        return EInputDeviceType.Generic;
    }

    /// <summary>
    /// InputSystem.onActionChange에 등록된 함수. 액션이 실행(performed)될 때마다 그 장치를 확인한다.
    /// </summary>
    /// <param name="target">상태가 바뀐 대상. 액션 변경이면 InputAction이 들어온다.</param>
    /// <param name="change">어떤 변화인지 (켜짐, 실행됨, 취소됨 등)</param>
    private static void HandleActionChange(object target, InputActionChange change)
    {
        // 실행됨(ActionPerformed) 외의 변화(켜짐/꺼짐 등)는 장치 판단에 필요 없으므로 무시
        if (change != InputActionChange.ActionPerformed)
        {
            return;
        }

        // target은 object 형이라 InputAction으로 바꿔 본다.
        InputAction action = target as InputAction;

        // activeControl: 이번 입력을 만든 실제 입력장치
        if (action == null || action.activeControl == null)
        {
            return;
        }

        EInputDeviceType type = GetDeviceType(action.activeControl.device);

        // 패드 입력 시 해당 타입 갱신
        if (type != EInputDeviceType.Keyboard)
        {
            _gamepadType = type;
        }

        // 장치가 그대로
        if (type == _current)
        {
            return;
        }

        _current = type;
        Debug.Log("[CInputDeviceWatcher] 입력 장치 변경: " + type);
        OnDeviceChanged?.Invoke();
    }
}
