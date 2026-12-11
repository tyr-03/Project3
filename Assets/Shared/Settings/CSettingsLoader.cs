using UnityEngine;
using UnityEngine.InputSystem;

#region 상세 설명
/*
CGameSettings와 CKeyBindingSettings는 static 클래스라 스스로 "게임 시작"을 알 수 없다.
그래서 씬에 있는 이 컴포넌트가 Awake에서 두 클래스의 불러오기 함수를 대신 불러 준다.
키 설정은 어떤 입력 에셋에 적용할지 알아야 하므로 인스펙터로 에셋을 받는다.
*/
#endregion
/// <summary>
/// 게임이 시작될 때 저장된 게임 설정(볼륨, 해상도, 프레임)과 키 설정을 적용한다.
/// 사용 방법
///  - UISystems 프리팹에 들어 있다. 시작 씬에 하나만 두고 입력 에셋(GameInputActions)을 연결한다.
/// </summary>
public class CSettingsLoader : MonoBehaviour
{
    #region 인스펙터
    // 게임 전체 입력 에셋 (Assets/Settings/Input/GameInputActions)
    [SerializeField] private InputActionAsset _inputActions;
    #endregion

    #region 이벤트 함수
    // Start보다 먼저 적용해 다른 스크립트가 Start에서 읽어도 적용된 상태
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
