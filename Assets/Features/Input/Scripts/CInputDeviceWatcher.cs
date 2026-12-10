using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.InputSystem.Switch;
using UnityEngine.InputSystem.XInput;

/// <summary>
/// 마지막으로 입력한 장치의 종류를 기억하고, 바뀌면 이벤트로 알린다.
/// - 액션이 실행될 때(performed) 그 입력이 들어온 장치를 확인한다. 씬에 둘 필요 없이 게임 시작 때 자동으로 연결된다.
/// - 키보드와 마우스는 Keyboard 하나로 본다.
/// - GamepadType은 마지막으로 쓴 패드 종류이다. 패드를 한 번도 쓰지 않았으면 Xbox로 본다. (키 설정의 게임패드 탭에서 사용)
/// </summary>
public static class CInputDeviceWatcher
{
    #region 내부 변수
    private static EInputDeviceType _current = EInputDeviceType.Keyboard;
    private static EInputDeviceType _gamepadType = EInputDeviceType.Xbox;
    #endregion

    #region 프로퍼티
    public static EInputDeviceType Current => _current;
    public static EInputDeviceType GamepadType => _gamepadType;
    public static bool IsKeyboard => _current == EInputDeviceType.Keyboard;
    #endregion

    #region 이벤트
    public static event Action OnDeviceChanged;
    #endregion

    // 첫 씬이 열리기 전에 한 번 불린다. 에디터에서 여러 번 실행해도 중복 연결되지 않게 먼저 해제한다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        InputSystem.onActionChange -= OnActionChange;
        InputSystem.onActionChange += OnActionChange;
    }

    /// <summary>
    /// 장치가 어떤 종류인지 알려 준다. 키보드·마우스가 아니고 Xbox·PS·Switch 패드도 아니면 Generic이다.
    /// </summary>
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

    private static void OnActionChange(object target, InputActionChange change)
    {
        if (change != InputActionChange.ActionPerformed)
        {
            return;
        }

        InputAction action = target as InputAction;

        if (action == null || action.activeControl == null)
        {
            return;
        }

        EInputDeviceType type = GetDeviceType(action.activeControl.device);

        if (type != EInputDeviceType.Keyboard)
        {
            _gamepadType = type;
        }

        if (type == _current)
        {
            return;
        }

        _current = type;
        Debug.Log("[CInputDeviceWatcher] 입력 장치 변경: " + type);
        OnDeviceChanged?.Invoke();
    }
}
