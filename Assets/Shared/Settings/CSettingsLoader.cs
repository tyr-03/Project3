using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 게임이 시작될 때 저장된 게임 설정(볼륨, 해상도, 프레임)과 키 설정을 적용한다.
/// UISystems 프리팹에 들어 있으며, 시작 씬에 하나만 둔다.
/// </summary>
public class CSettingsLoader : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private InputActionAsset _inputActions;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_inputActions == null)
        {
            Debug.LogError("[SettingsLoader] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        CGameSettings.ApplySavedSettings();
        CKeyBindingSettings.Load(_inputActions);
    }
    #endregion
}
