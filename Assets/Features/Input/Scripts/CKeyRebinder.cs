using System;
using UnityEngine.InputSystem;

#region 상세 설명
/*
[리바인딩 흐름]
1. Begin()   : 바꿀 액션을 잠시 끄고, "다음에 누르는 키를 기다리는" 작업(RebindingOperation)을 시작한다.
2. 사용자가 키를 누르면 OnComplete, 뒤로가기 키를 누르거나 Cancel()을 부르면 OnCancel이 불린다.
3. Finish()  : 중복 검사 → 결과 결정 → 꺼 둔 입력 되돌리기 → 작업 정리 → OnFinished로 결과 알림.
MonoBehaviour가 아닌 일반 클래스라 new CKeyRebinder()로 만들어 쓴다. (키 설정 화면이 하나 들고 있음)

- 새 입력을 기다리는 동안에는 해당 액션과 메뉴 입력(일시정지, 뒤로가기)을 꺼 둔다.
- 뒤로가기(Back) 키를 누르면 취소되고, 같은 장치 그룹에서 이미 쓰는 입력이면 원래대로 되돌린다.
- 키보드 그룹은 키보드 입력만, 게임패드 그룹은 게임패드 입력만 받는다. (마우스 클릭이 잡히지 않게)
*/
#endregion
/// <summary>
/// 키 하나를 새 입력으로 바꾸는 작업(리바인딩). UI 없이 결과만 이벤트로 알린다.
/// 사용 방법
///  - new CKeyRebinder()로 만들고 Begin(에셋, 액션, 바인딩 번호, 그룹)으로 시작한다. 중간에 멈추려면 Cancel().
///  - 결과는 OnFinished(ERebindResult)로 온다. 진행 중인지는 IsRunning으로 읽는다.
/// </summary>
public class CKeyRebinder
{
    #region 내부 변수
    // Finish()는 키를 누른 뒤 불리므로 Begin에서 받은 값을 보관
    private InputActionRebindingExtensions.RebindingOperation _operation; // 진행 중인 리바인딩 작업 (없으면 null)
    private InputActionAsset _asset;        // 중복 검사, Cancel 맞추기에 쓸 전체 액션 에셋
    private InputAction _action;            // 바꾸는 중인 액션
    private int _bindingIndex;              // 그 액션의 몇 번째 바인딩인지
    private string _group;                  // 장치 그룹 (Keyboard&Mouse / Gamepad)
    private string _previousOverride;       // 바꾸기 전 변경값. 중복일 때 되돌리는 데 쓴다.
    private bool _wasActionEnabled;         // 시작 전에 액션이 켜져 있었는지. 끝나고 원래 상태로 돌린다.
    #endregion

    #region 프로퍼티
    // 새 입력을 기다리는 중이면 true
    public bool IsRunning => _operation != null;
    #endregion

    #region 이벤트
    // 리바인딩 결과(바뀜 / 취소 / 중복)와 함께 한 번 호출
    public event Action<ERebindResult> OnFinished;
    #endregion

    /// <summary>
    /// 리바인딩을 시작한다. 이미 진행 중이면 아무것도 하지 않는다.
    /// </summary>
    /// <param name="asset">게임 전체 입력 액션 에셋</param>
    /// <param name="action">바꿀 액션</param>
    /// <param name="bindingIndex">바꿀 바인딩 번호 (CKeyBindingSettings.FindBindingIndexes로 얻는다)</param>
    /// <param name="group">장치 그룹 (CKeyBindingSettings.KeyboardGroup / GamepadGroup)</param>
    public void Begin(InputActionAsset asset, InputAction action, int bindingIndex, string group)
    {
        // 동시에 진행하면 필드 값이 섞이므로 막음
        if (IsRunning)
        {
            return;
        }

        _asset = asset;
        _action = action;
        _bindingIndex = bindingIndex;
        _group = group;
        // overridePath: 사용자가 바꾼 값 (안 바꿨으면 비어 있음)
        _previousOverride = action.bindings[bindingIndex].overridePath;
        _wasActionEnabled = action.enabled;

        // 켜진 액션은 리바인딩할 수 없고, 대기 중 메뉴 키가 반응하면 안 되므로 둘 다 끔
        action.Disable();
        SetMenuInputEnabled(false);

        // 받을 장치 입력 지정
        string device = group == CKeyBindingSettings.GamepadGroup ? "<Gamepad>" : "<Keyboard>";

        /*
        PerformInteractiveRebinding: "다음에 누르는 입력으로 바꾸기" 작업
        - WithControlsHavingToMatchPath : 지정한 장치 입력만 받음
        - WithMatchingEventsBeingSuppressed : 새 키 입력이 다른 액션에 전달되지 않게 막음
        - OnCancel / OnComplete : 취소, 완료 때 부를 함수
        */
        _operation = action.PerformInteractiveRebinding(bindingIndex)
            .WithControlsHavingToMatchPath(device)
            .WithMatchingEventsBeingSuppressed()
            .OnCancel(operation => Finish(false))
            .OnComplete(operation => Finish(true));

        // 현재 뒤로가기 키로 취소 (Back을 바꿨으면 그 키)
        string cancelPath = CKeyBindingSettings.GetBackKeyPath(asset, group);

        if (!string.IsNullOrEmpty(cancelPath))
        {
            _operation.WithCancelingThrough(cancelPath);
        }

        // 입력 대기 시작
        _operation.Start();
    }

    /// <summary>
    /// 진행 중인 리바인딩을 취소한다. (예: 화면이 닫힐 때)
    /// </summary>
    public void Cancel()
    {
        if (_operation != null)
        {
            // OnCancel에서 Finish 호출
            _operation.Cancel();
        }
    }

    /// <summary>
    /// 완료, 취소 공통 마무리. 결과를 정하고, 꺼 둔 입력을 되돌리고, 작업을 정리한 뒤 알린다.
    /// </summary>
    /// <param name="isCompleted">새 키를 받았으면 true, 취소됐으면 false</param>
    private void Finish(bool isCompleted)
    {
        // 기본은 취소, 완료된 경우만 바뀜/중복으로
        ERebindResult result = ERebindResult.Canceled;

        if (isCompleted)
        {
            // 같은 그룹에서 이미 쓰는 키면 되돌림
            if (CKeyBindingSettings.IsDuplicate(_asset, _action, _bindingIndex, _group))
            {
                RestorePreviousOverride();
                result = ERebindResult.Duplicate;
            }
            else
            {
                // Back을 바꿨다면 Cancel도 맞춤
                CKeyBindingSettings.SyncCancel(_asset);
                result = ERebindResult.Changed;
            }
        }

        // 화면이 닫히는 중이어도 액션은 다시 켜야 함
        if (_wasActionEnabled)
        {
            _action.Enable();
        }

        SetMenuInputEnabled(true);

        // 다 쓴 작업은 Dispose로 정리
        _operation.Dispose();
        _operation = null;
        _action = null;

        // 정리 후 알림 (받는 쪽이 바로 Begin을 다시 불러도 안전)
        OnFinished?.Invoke(result);
    }

    /// <summary>
    /// 바인딩을 리바인딩 전 상태로 되돌린다.
    /// </summary>
    private void RestorePreviousOverride()
    {
        // 원래 기본 키였다면 변경값을 지워 복귀
        if (string.IsNullOrEmpty(_previousOverride))
        {
            _action.RemoveBindingOverride(_bindingIndex);
        }
        else
        {
            _action.ApplyBindingOverride(_bindingIndex, _previousOverride);
        }
    }

    /// <summary>
    /// 메뉴 입력(일시정지, 뒤로가기)을 켜거나 끈다. 메뉴 입력 핸들러가 없는 씬이면 건너뛴다.
    /// </summary>
    private void SetMenuInputEnabled(bool isEnabled)
    {
        CMenuInputHandler menuInput = CMenuInputHandler.Instance;

        if (menuInput != null)
        {
            menuInput.SetInputEnabled(isEnabled);
        }
    }
}
