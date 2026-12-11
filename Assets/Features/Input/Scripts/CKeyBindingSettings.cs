using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

#region 상세 설명
/*
[바인딩 용어 정리]
- 액션(InputAction)   : "뒤로가기", "스킬1" 같은 동작 하나.
- 바인딩(InputBinding) : 액션에 연결된 키 하나. 한 액션에 여러 개가 있고 번호(index)로 구분한다.
- path / overridePath / effectivePath :
    path는 에셋에 적힌 기본 키, overridePath는 사용자가 바꾼 키,
    effectivePath는 실제로 쓰이는 키(바꿨으면 overridePath, 아니면 path)이다.
- 그룹(groups) : 바인딩이 어느 장치용인지 표시. "Keyboard&Mouse" 또는 "Gamepad".
사용자가 바꾼 값은 "변경값(override)"으로만 저장되므로, 기본 키는 에셋에 그대로 남아 있다.

- 변경값은 Input System의 JSON 저장 기능으로 PlayerPrefs 키 하나에 저장한다.
- 장치 그룹에서 액션의 첫 번째 바인딩이 주 조작키, 두 번째가 보조 조작키이다.
- UI/Cancel(uGUI 내부용)은 키 설정에 보이지 않고, 항상 Menu/Back의 주 조작키를 따라간다. (SyncCancel)
*/
#endregion
/// <summary>
/// 키 설정(바인딩 변경값)의 불러오기·저장·초기화와 바인딩 규칙(주·보조 키, 중복 검사)을 맡는다.
/// 사용 방법
///  - 게임 시작 때 Load(입력 에셋)를 한 번 부른다. (CSettingsLoader가 부름) 바꾼 뒤에는 Save(에셋), 되돌릴 때는 ResetGroup(에셋, 그룹).
///  - 키가 바뀌면 OnBindingsChanged로 알린다. 키 아이콘처럼 다시 그려야 하는 UI가 구독한다.
///  - 그룹 이름은 KeyboardGroup / GamepadGroup 상수를 쓴다.
/// </summary>
public static class CKeyBindingSettings
{
    #region 상수
    // .inputactions 에셋의 컨트롤 스킴 이름과 같아야 함
    public const string KeyboardGroup = "Keyboard&Mouse";
    public const string GamepadGroup = "Gamepad";

    // PlayerPrefs 저장 키
    private const string SaveKey = "UI_KeyBindings";

    // FindAction용 액션 이름
    private const string BackActionName = "Back";
    private const string CancelActionName = "Cancel";
    #endregion

    #region 이벤트
    /// <summary>
    /// 키 배치가 바뀌었을 때 호출 (불러오기, 키 변경, 기본값 되돌리기)
    /// </summary>
    public static event Action OnBindingsChanged;
    #endregion

    /// <summary>
    /// 에셋에 남은 변경값을 지우고, 저장된 변경값을 적용
    /// </summary>
    /// <param name="asset">게임 전체 입력 액션 에셋</param>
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
    /// 현재 변경값을 디스크에 저장
    /// </summary>
    /// <param name="asset">게임 전체 입력 액션 에셋</param>
    public static void Save(InputActionAsset asset)
    {
        // 바뀐 키만 JSON으로 저장
        PlayerPrefs.SetString(SaveKey, asset.SaveBindingOverridesAsJson());
        PlayerPrefs.Save();
    }

    /// <summary>
    /// 장치 그룹(키보드·마우스 / 게임패드)의 바인딩을 기본값으로 되돌린다.
    /// 다른 그룹의 변경값은 그대로 둔다. (키보드 탭에서 초기화해도 패드 설정은 유지)
    /// </summary>
    /// <param name="asset">게임 전체 입력 액션 에셋</param>
    /// <param name="group">되돌릴 장치 그룹 (KeyboardGroup / GamepadGroup)</param>
    public static void ResetGroup(InputActionAsset asset, string group)
    {
        foreach (InputAction action in asset)
        {
            for (int i = 0; i < action.bindings.Count; i++)
            {
                if (IsInGroup(action.bindings[i], group))
                {
                    // 변경값을 지우면 기본 키로 복귀
                    action.RemoveBindingOverride(i);
                }
            }
        }

        SyncCancel(asset);
    }

    /// <summary>
    /// UI/Cancel을 Menu/Back의 주 조작키와 같게 맞추고 OnBindingsChanged를 알림
    /// 키를 불러오거나 바꾼 뒤, 기본값으로 되돌린 뒤에 호출
    /// </summary>
    /// <param name="asset">게임 전체 입력 액션 에셋</param>
    public static void SyncCancel(InputActionAsset asset)
    {
        InputAction back = asset.FindAction(BackActionName);
        InputAction cancel = asset.FindAction(CancelActionName);

        if (back != null && cancel != null)
        {
            SyncCancelGroup(back, cancel, KeyboardGroup);
            SyncCancelGroup(back, cancel, GamepadGroup);
        }

        // 불러오기·변경·초기화가 모두 이 함수를 거치므로 여기서 알림
        OnBindingsChanged?.Invoke();
    }

    /// <summary>
    /// 바인딩이 장치 그룹에 속하는지 확인
    /// </summary>
    /// <param name="binding">확인할 바인딩</param>
    /// <param name="group">장치 그룹 이름</param>
    public static bool IsInGroup(InputBinding binding, string group)
    {
        if (string.IsNullOrEmpty(binding.groups))
        {
            return false;
        }

        // 여러 그룹이면 "A;B" 형태
        string[] groups = binding.groups.Split(';');
        return Array.IndexOf(groups, group) >= 0;
    }

    /// <summary>
    /// 장치 그룹에서 액션의 바인딩 번호를 순서대로 모은다. (첫 번째 = 주 조작키, 두 번째 = 보조 조작키)
    /// </summary>
    /// <param name="action">찾을 액션 (null이면 빈 목록)</param>
    /// <param name="partName">방향 입력의 부분 이름</param>
    /// <param name="group">장치 그룹 이름</param>
    /// <returns>바인딩 번호 목록 (없으면 빈 목록)</returns>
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

            // 2DVector 같은 묶음의 머리 바인딩은 실제 키가 아니라 제외
            if (binding.isComposite || !IsInGroup(binding, group))
            {
                continue;
            }

            // 방향 입력이면 원하는 방향만 남긴다.
            if (!string.IsNullOrEmpty(partName) && binding.name != partName)
            {
                continue;
            }

            indexes.Add(i);
        }

        return indexes;
    }

    /// <summary>
    /// 장치 그룹에서 뒤로가기(Back)의 주 조작키 경로. 키를 바꾸는 중 취소 키로 사용
    /// </summary>
    /// <returns>주 조작키 경로</returns>
    public static string GetBackKeyPath(InputActionAsset asset, string group)
    {
        InputAction back = asset.FindAction(BackActionName);
        List<int> indexes = FindBindingIndexes(back, null, group);
        return indexes.Count > 0 ? back.bindings[indexes[0]].effectivePath : string.Empty;
    }

    /// <summary>
    /// 장치 그룹에서 뒤로가기(Back)의 주 조작키 이름 (예: ESC, B)
    /// </summary>
    public static string GetBackKeyText(InputActionAsset asset, string group)
    {
        InputAction back = asset.FindAction(BackActionName);
        List<int> indexes = FindBindingIndexes(back, null, group);
        return indexes.Count > 0 ? back.GetBindingDisplayString(indexes[0], 
            InputBinding.DisplayStringOptions.DontIncludeInteractions) : string.Empty;
    }

    /// <summary>
    /// 같은 장치 그룹에서 다른 바인딩이 이미 같은 입력을 쓰고 있는지 확인
    /// </summary>
    /// <param name="asset">게임 전체 입력 액션 에셋</param>
    /// <param name="currentAction">방금 바꾼 액션</param>
    /// <param name="currentIndex">방금 바꾼 바인딩 번호</param>
    /// <param name="group">장치 그룹 이름</param>
    /// <returns>겹치는 바인딩이 있으면 true</returns>
    public static bool IsDuplicate(InputActionAsset asset, InputAction currentAction, int currentIndex, string group)
    {
        string path = currentAction.bindings[currentIndex].effectivePath;

        if (string.IsNullOrEmpty(path))
        {
            return false;
        }

        foreach (InputAction action in asset)
        {
            // Cancel은 항상 Back과 같은 키라 제외
            if (action.name == CancelActionName)
            {
                continue;
            }

            for (int i = 0; i < action.bindings.Count; i++)
            {
                // 자기 자신 제외
                if (action == currentAction && i == currentIndex)
                {
                    continue;
                }

                InputBinding binding = action.bindings[i];

                // 묶음 머리 바인딩, 다른 장치 그룹은 비교 제외
                if (binding.isComposite || !IsInGroup(binding, group))
                {
                    continue;
                }

                // 대소문자 무시
                if (string.Equals(binding.effectivePath, path, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// 장치 그룹 하나에서 Cancel의 첫 번째 바인딩을 Back의 주 조작키와 같게 맞춘다.
    /// </summary>
    private static void SyncCancelGroup(InputAction back, InputAction cancel, string group)
    {
        List<int> backIndexes = FindBindingIndexes(back, null, group);
        List<int> cancelIndexes = FindBindingIndexes(cancel, null, group);

        // 이 그룹에 바인딩이 없으면 맞출 수 없음
        if (backIndexes.Count == 0 || cancelIndexes.Count == 0)
        {
            return;
        }

        int cancelIndex = cancelIndexes[0];
        string backPath = back.bindings[backIndexes[0]].effectivePath;

        // 기본 키와 같으면 변경값을 지우고(저장 파일 정리), 다르면 Back의 키로 덮어쓰기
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
