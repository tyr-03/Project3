using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 메뉴 입력을 이벤트로 전달한다. (Menu 맵)
/// - Pause : 일시정지 메뉴 열기/닫기 (F10, Pause, Start)
/// - Back  : 메뉴 안에서 뒤로가기 (ESC, 마우스 우클릭, B)
/// UISystems 프리팹(루트 오브젝트)에 두고, 씬이 바뀌어도 유지한다.
/// </summary>
public class CMenuInputHandler : MonoBehaviour
{
    #region 싱글톤
    public static CMenuInputHandler Instance { get; private set; }
    #endregion

    #region 인스펙터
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
        if (Instance != null && Instance != this)
        {
            enabled = false;
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        #region NullCheck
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
    /// 메뉴 입력을 켜거나 끈다. 키 설정 화면에서 새 입력을 기다리는 동안 잠시 끈다.
    /// </summary>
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
