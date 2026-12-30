using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

#region 상세 설명
/*
CGameSettings와 CKeyBindingSettings는 static 클래스라 스스로 "게임 시작"을 알 수 없다.
그래서 씬에 있는 이 컴포넌트가 Awake에서 두 클래스의 불러오기 함수를 대신 불러 준다.
키 설정은 어떤 입력 에셋에 적용할지 알아야 하므로 인스펙터로 에셋을 받는다.

- UISystems 프리팹이 여러 씬에 있으면 씬을 넘어갈 때 중복 오브젝트의 Awake도 한 번 불린다.
  (중복 오브젝트는 CMenuInputHandler가 지우지만, 지워지는 것은 프레임 끝이다)
  그래서 static 값(_isLoaded)으로 게임 실행 중 한 번만 불러온다.
- 배경음, 효과음 음량은 믹서가 준비된 뒤라야 적용되므로 Start와 씬 로드 때 적용한다.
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

    #region 내부 변수
    // 이미 불러왔는지 (씬이 바뀌어도 유지)
    private static bool _isLoaded;
    #endregion

    #region 이벤트 함수
    // Start보다 먼저 적용해 다른 스크립트가 Start에서 읽어도 적용된 상태
    private void Awake()
    {
        // 두 번째 UISystems부터는 건너뜀
        if (_isLoaded)
        {
            return;
        }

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
        _isLoaded = true;
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
    }

    private void Start()
    {
        CGameSettings.ApplyMixerVolumes();
    }
    #endregion

    // 사운드 매니저가 뒤 씬에서 생겨도 저장된 음량 적용
    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        CGameSettings.ApplyMixerVolumes();
    }

    // 게임 시작 때 초기화
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetLoaded()
    {
        _isLoaded = false;
    }
}
