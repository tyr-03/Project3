using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 메뉴 입력(Menu 맵: 일시정지, 뒤로가기)을 C# 이벤트로 알린다. 씬이 바뀌어도 유지된다.
/// 사용 방법
///  - UISystems 에 부착, 어디서든 CMenuInputHandler.Instance로 접근해 OnPause / OnBack을 구독한다.
///  - 키 변경 중처럼 메뉴 입력을 잠시 꺼야 하면 SetInputEnabled(false), 끝나면 true.
/// </summary>
public class CMenuInputHandler : MonoBehaviour
{
    #region 싱글톤
    // 씬이 바뀌어도 같은 오브젝트 유지
    public static CMenuInputHandler Instance { get; private set; }
    #endregion

    #region 인스펙터
    // Menu/Pause, Menu/Back 연결
    [SerializeField] private InputActionReference _pauseAction;
    [SerializeField] private InputActionReference _backAction;
    #endregion

    #region 이벤트
    public event Action OnPause;
    public event Action OnBack;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        // 싱글톤
        if (Instance != null && Instance != this)
        {
            enabled = false;
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // 씬이 바뀌어도 유지
        DontDestroyOnLoad(gameObject);

        #region NullCheck
        // 연결이 빠지면 OnEnable에서 오류가 나므로 미리 확인
        if (_pauseAction == null || _backAction == null)
        {
            Debug.LogError("[MenuInputHandler] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion
    }

    private void OnEnable()
    {
        _pauseAction.action.performed += OnPausePerformed;
        _backAction.action.performed += OnBackPerformed;
        SetInputEnabled(true);
    }

    private void OnDisable()
    {
        _pauseAction.action.performed -= OnPausePerformed;
        _backAction.action.performed -= OnBackPerformed;
        SetInputEnabled(false);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
    #endregion

    /// <summary>
    /// 메뉴 입력을 켜거나 끈다. 키 설정에서 새 입력을 기다리는 동안 끈다.
    /// </summary>
    /// <param name="isEnabled">true면 켜기, false면 끄기</param>
    public void SetInputEnabled(bool isEnabled)
    {
        if (isEnabled)
        {
            _pauseAction.action.Enable();
            _backAction.action.Enable();
        }
        else
        {
            _pauseAction.action.Disable();
            _backAction.action.Disable();
        }
    }

    private void OnPausePerformed(InputAction.CallbackContext context)
    {
        OnPause?.Invoke();
    }

    private void OnBackPerformed(InputAction.CallbackContext context)
    {
        OnBack?.Invoke();
    }
}
