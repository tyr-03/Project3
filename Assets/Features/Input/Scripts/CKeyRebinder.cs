using System;
using UnityEngine.InputSystem;

/// <summary>
/// 키 하나를 새 입력으로 바꾸는 작업(리바인딩)을 맡는다. UI 없이 결과만 이벤트로 알린다.
/// - 새 입력을 기다리는 동안에는 해당 액션과 메뉴 입력(일시정지, 뒤로가기)을 꺼 둔다.
/// - 뒤로가기(Back) 키를 누르면 취소되고, 같은 장치 그룹에서 이미 쓰는 입력이면 원래대로 되돌린다.
/// - 키보드 그룹은 키보드 입력만, 게임패드 그룹은 게임패드 입력만 받는다. (마우스 클릭이 잡히지 않게)
/// </summary>
public class CKeyRebinder
{
    #region 내부 변수
    // 한 번에 하나만 진행하므로 진행 중인 값을 필드로 들고 있는다.
    private InputActionRebindingExtensions.RebindingOperation _operation;
    private InputActionAsset _asset;
    private InputAction _action;
    private int _bindingIndex;
    private string _group;
    private string _previousOverride;
    private bool _wasActionEnabled;
    #endregion

    #region 프로퍼티
    public bool IsRunning => _operation != null;
    #endregion

    #region 이벤트
    public event Action<ERebindResult> OnFinished;
    #endregion

    public void Begin(InputActionAsset asset, InputAction action, int bindingIndex, string group)
    {
        if (IsRunning)
        {
            return;
        }

        _asset = asset;
        _action = action;
        _bindingIndex = bindingIndex;
        _group = group;
        _previousOverride = action.bindings[bindingIndex].overridePath;
        _wasActionEnabled = action.enabled;

        action.Disable();
        SetMenuInputEnabled(false);

        string device = group == CKeyBindingSettings.GamepadGroup ? "<Gamepad>" : "<Keyboard>";

        _operation = action.PerformInteractiveRebinding(bindingIndex)
            .WithControlsHavingToMatchPath(device)
            .WithMatchingEventsBeingSuppressed()
            .OnCancel(operation => Finish(false))
            .OnComplete(operation => Finish(true));

        string cancelPath = CKeyBindingSettings.GetBackKeyPath(asset, group);

        if (!string.IsNullOrEmpty(cancelPath))
        {
            _operation.WithCancelingThrough(cancelPath);
        }

        _operation.Start();
    }

    public void Cancel()
    {
        if (_operation != null)
        {
            // OnCancel에서 Finish가 호출된다.
            _operation.Cancel();
        }
    }

    private void Finish(bool isCompleted)
    {
        ERebindResult result = ERebindResult.Canceled;

        if (isCompleted)
        {
            if (CKeyBindingSettings.IsDuplicate(_asset, _action, _bindingIndex, _group))
            {
                RestorePreviousOverride();
                result = ERebindResult.Duplicate;
            }
            else
            {
                // Back을 바꿨다면 Cancel도 같은 키로 맞춘다.
                CKeyBindingSettings.SyncCancel(_asset);
                result = ERebindResult.Changed;
            }
        }

        // 화면이 닫히는 중이어도 액션은 다시 켜야 입력이 멈추지 않는다.
        if (_wasActionEnabled)
        {
            _action.Enable();
        }

        SetMenuInputEnabled(true);

        _operation.Dispose();
        _operation = null;
        _action = null;

        OnFinished?.Invoke(result);
    }

    private void RestorePreviousOverride()
    {
        if (string.IsNullOrEmpty(_previousOverride))
        {
            _action.RemoveBindingOverride(_bindingIndex);
        }
        else
        {
            _action.ApplyBindingOverride(_bindingIndex, _previousOverride);
        }
    }

    private void SetMenuInputEnabled(bool isEnabled)
    {
        var menuInput = CMenuInputHandler.Instance;

        if (menuInput != null)
        {
            menuInput.SetInputEnabled(isEnabled);
        }
    }
}
