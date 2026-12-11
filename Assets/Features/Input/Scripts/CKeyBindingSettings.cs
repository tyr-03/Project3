using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 키 설정(바인딩 변경값)의 불러오기, 저장, 초기화와 바인딩 규칙을 담당한다.
/// - 변경값은 Input System의 JSON 저장 기능으로 PlayerPrefs 키 하나에 저장한다.
/// - 장치 구분은 Input Actions의 컨트롤 스킴 그룹(Keyboard&Mouse, Gamepad)을 사용한다.
/// - 장치 그룹에서 액션의 첫 번째 바인딩이 주 조작키, 두 번째가 보조 조작키이다.
/// - UI/Cancel(uGUI 내부용)은 키 설정에 보이지 않고, 항상 Menu/Back의 주 조작키를 따라간다. (SyncCancel)
/// - 키를 불러오거나 바꾸거나 되돌리면 OnBindingsChanged로 알린다. (키 아이콘 UI가 다시 그린다)
/// </summary>
public static class CKeyBindingSettings
{
    #region 상수
    public const string KeyboardGroup = "Keyboard&Mouse";
    public const string GamepadGroup = "Gamepad";

    private const string SaveKey = "UI_KeyBindings";
    private const string BackActionName = "Back";
    private const string CancelActionName = "Cancel";
    #endregion

    #region 이벤트
    public static event Action OnBindingsChanged;
    #endregion

    /// <summary>
    /// 에셋에 남아 있는 변경값을 지우고, 저장된 변경값을 적용한다.
    /// </summary>
    public static void Load(InputActionAsset asset)
    {
        asset.RemoveAllBindingOverrides();

        string json = PlayerPrefs.GetString(SaveKey, string.Empty);

        if (!string.IsNullOrEmpty(json))
        {
            asset.LoadBindingOverridesFromJson(json);
        }

        SyncCancel(asset);
    }

    /// <summary>
    /// 현재 변경값을 디스크에 저장한다.
    /// </summary>
    public static void Save(InputActionAsset asset)
    {
        PlayerPrefs.SetString(SaveKey, asset.SaveBindingOverridesAsJson());
        PlayerPrefs.Save();
    }

    /// <summary>
    /// 장치 그룹(키보드·마우스 / 게임패드)의 바인딩을 기본값으로 되돌린다.
    /// </summary>
    public static void ResetGroup(InputActionAsset asset, string group)
    {
        foreach (InputAction action in asset)
        {
            for (int i = 0; i < action.bindings.Count; i++)
            {
                if (IsInGroup(action.bindings[i], group))
                {
                    action.RemoveBindingOverride(i);
                }
            }
        }

        SyncCancel(asset);
    }

    /// <summary>
    /// UI/Cancel을 Menu/Back과 같은 키로 맞추고, 키가 바뀌었다고 알린다(OnBindingsChanged).
    /// 장치 그룹마다 Cancel의 첫 번째 바인딩을 Back의 주 조작키로 바꾼다. 키를 불러오거나 바꾼 뒤, 기본값으로 되돌린 뒤에 부른다.
    /// </summary>
    public static void SyncCancel(InputActionAsset asset)
    {
        InputAction back = asset.FindAction(BackActionName);
        InputAction cancel = asset.FindAction(CancelActionName);

        if (back != null && cancel != null)
        {
            SyncCancelGroup(back, cancel, KeyboardGroup);
            SyncCancelGroup(back, cancel, GamepadGroup);
        }

        // 불러오기, 키 변경, 기본값 되돌리기가 모두 이 함수를 거치므로 여기서 한 번 알린다.
        OnBindingsChanged?.Invoke();
    }

    /// <summary>
    /// 바인딩이 장치 그룹에 속하는지 확인한다. (groups 예: "Keyboard&Mouse", "Gamepad")
    /// </summary>
    public static bool IsInGroup(InputBinding binding, string group)
    {
        if (string.IsNullOrEmpty(binding.groups))
        {
            return false;
        }

        string[] groups = binding.groups.Split(';');
        return Array.IndexOf(groups, group) >= 0;
    }

    /// <summary>
    /// 장치 그룹에서 액션의 바인딩 번호를 순서대로 모은다. (첫 번째 = 주 조작키, 두 번째 = 보조 조작키)
    /// partName은 방향 입력(2DVector)의 up/down/left/right이며, 일반 버튼은 비워 둔다.
    /// </summary>
    public static List<int> FindBindingIndexes(InputAction action, string partName, string group)
    {
        List<int> indexes = new List<int>();

        if (action == null)
        {
            return indexes;
        }

        for (int i = 0; i < action.bindings.Count; i++)
        {
            InputBinding binding = action.bindings[i];

            if (binding.isComposite || !IsInGroup(binding, group))
            {
                continue;
            }

            if (!string.IsNullOrEmpty(partName) && binding.name != partName)
            {
                continue;
            }

            indexes.Add(i);
        }

        return indexes;
    }

    /// <summary>
    /// 장치 그룹에서 뒤로가기(Back)의 주 조작키 경로. 키를 바꾸는 중 취소 키로 쓴다.
    /// </summary>
    public static string GetBackKeyPath(InputActionAsset asset, string group)
    {
        InputAction back = asset.FindAction(BackActionName);
        List<int> indexes = FindBindingIndexes(back, null, group);
        return indexes.Count > 0 ? back.bindings[indexes[0]].effectivePath : string.Empty;
    }

    /// <summary>
    /// 장치 그룹에서 뒤로가기(Back)의 주 조작키 이름. (예: ESC, B)
    /// </summary>
    public static string GetBackKeyText(InputActionAsset asset, string group)
    {
        InputAction back = asset.FindAction(BackActionName);
        List<int> indexes = FindBindingIndexes(back, null, group);
        return indexes.Count > 0 ? back.GetBindingDisplayString(indexes[0], InputBinding.DisplayStringOptions.DontIncludeInteractions) : string.Empty;
    }

    /// <summary>
    /// 같은 장치 그룹에서 다른 바인딩이 이미 같은 입력을 쓰고 있는지 확인한다.
    /// </summary>
    public static bool IsDuplicate(InputActionAsset asset, InputAction currentAction, int currentIndex, string group)
    {
        string path = currentAction.bindings[currentIndex].effectivePath;

        if (string.IsNullOrEmpty(path))
        {
            return false;
        }

        foreach (InputAction action in asset)
        {
            // Cancel은 항상 Back과 같은 키이므로 검사하지 않는다.
            if (action.name == CancelActionName)
            {
                continue;
            }

            for (int i = 0; i < action.bindings.Count; i++)
            {
                if (action == currentAction && i == currentIndex)
                {
                    continue;
                }

                InputBinding binding = action.bindings[i];

                if (binding.isComposite || !IsInGroup(binding, group))
                {
                    continue;
                }

                if (string.Equals(binding.effectivePath, path, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static void SyncCancelGroup(InputAction back, InputAction cancel, string group)
    {
        List<int> backIndexes = FindBindingIndexes(back, null, group);
        List<int> cancelIndexes = FindBindingIndexes(cancel, null, group);

        if (backIndexes.Count == 0 || cancelIndexes.Count == 0)
        {
            return;
        }

        int cancelIndex = cancelIndexes[0];
        string backPath = back.bindings[backIndexes[0]].effectivePath;

        // 기본 키와 같으면 변경값을 지우고, 다르면 Back의 키로 덮어쓴다.
        if (backPath == cancel.bindings[cancelIndex].path)
        {
            cancel.RemoveBindingOverride(cancelIndex);
        }
        else
        {
            cancel.ApplyBindingOverride(cancelIndex, backPath);
        }
    }
}
