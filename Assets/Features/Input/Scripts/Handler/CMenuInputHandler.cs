using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 메뉴 입력(Menu 맵: 일시정지, 뒤로가기)을 C# 이벤트로 알린다. 씬이 바뀌어도 유지된다.
/// 사용 방법
///  - UISystems 에 부착, 어디서든 CMenuInputHandler.Instance로 접근해 OnPause / OnBack을 구독한다.
///  - UISystems의 자식 EventSystem도 이 오브젝트와 함께 씬이 바뀌어도 유지된다. (씬에는 EventSystem을 따로 두지 않는다)
///  - 창을 닫는 뒤로가기는 OnBack 대신 CBackKeyStack을 쓴다. OnBack은 열린 창이 처리하지 않았을 때만 온다.
///  - 씬 전환 페이드 중(CSceneFadeCover.IsFading)에는 알리지 않는다. 일시정지로 시간이 멈추면 페이드도 멈추기 때문이다.
///  - 키 변경 중처럼 메뉴 입력을 잠시 꺼야 하면 SetInputEnabled(false), 끝나면 true.
///  - [DefaultExecutionOrder(-1001)]: 숫자가 작을수록 Awake가 먼저 불린다. 다음 씬에 놓인 UISystems 복사본은
///    자식 EventSystem이 켜지기 전에 여기서 꺼져야 "EventSystem이 두 개" 경고가 나지 않는다.
///    Unity의 EventSystem이 -1000이므로 그보다 작아야 한다. (같으면 누가 먼저일지 보장되지 않음)
/// </summary>
[DefaultExecutionOrder(-1001)]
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

    #region 프로퍼티
    // 지금 처리하는 뒤로가기가 마우스 버튼(우클릭)인지. 창이 HandleBack 안에서 확인한다
    public bool IsMouseBack { get; private set; }

    // 뒤로가기를 지금 누르고 있는지. 마우스 버튼은 세지 않는다 (꾹 눌러 건너뛰기)
    public bool IsBackHeld
    {
        get
        {
            InputControl control = _backAction.action.activeControl;
            return _backAction.action.IsPressed() && control != null && !(control.device is Mouse);
        }
    }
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
            // 바로 꺼서 자식 EventSystem이 켜지지 않게 함 (Destroy는 프레임 끝에 지워짐)
            gameObject.SetActive(false);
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
        _pauseAction.action.performed += HandlePausePerformed;
        _backAction.action.performed += HandleBackPerformed;
        SetInputEnabled(true);
    }

    private void OnDisable()
    {
        // 중복 객체가 기존 인스턴스의 공유 입력을 끄지 않도록 한다.
        if (Instance != this)
        {
            return;
        }

        _pauseAction.action.performed -= HandlePausePerformed;
        _backAction.action.performed -= HandleBackPerformed;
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

    private void HandlePausePerformed(InputAction.CallbackContext context)
    {
        if (CSceneFadeCover.IsFading)
        {
            return;
        }

        OnPause?.Invoke();
    }

    private void HandleBackPerformed(InputAction.CallbackContext context)
    {
        if (CSceneFadeCover.IsFading)
        {
            return;
        }

        IsMouseBack = context.control.device is Mouse;

        // 열린 창(CBackKeyStack)이 먼저 받고, 처리한 창이 없을 때만 알림
        if (CBackKeyStack.SendBack())
        {
            return;
        }

        OnBack?.Invoke();
    }
}
