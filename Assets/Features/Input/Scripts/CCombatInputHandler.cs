using System;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 전투 화면 입력을 이벤트로 전달한다. (Combat 맵)
/// - Auto      : 스킬 자동 사용 켜기/끄기 (Tab, Y)
/// - Speed     : 배속 x1 / x2 전환 (Shift, X)
/// - Target    : 대상 설정 창 열기/닫기 (Q, Select)
/// - NextFloor : 반복 중 다음 층 도전 (E, 오른쪽 스틱 누르기) — 길게 누르기(Hold 0.8초)는 액션의 Interactions에서 정한다.
/// - Skill1~4  : 스킬 슬롯 사용 (1~4, LB/RB/LT/RT)
/// 일시정지 메뉴가 열려 있는 동안에는 CPauseMenu가 SetInputEnabled(false)로 꺼 둔다.
/// TODO: 전투 HUD를 만들 때 각 이벤트를 구독해 버튼과 같은 동작을 하도록 연결한다. (스킬은 CSkillSystem.TryCastSlot 참고)
/// </summary>
public class CCombatInputHandler : MonoBehaviour
{
    #region 싱글톤
    public static CCombatInputHandler Instance { get; private set; }
    #endregion

    #region 인스펙터
    [SerializeField] private InputActionReference _autoAction;
    [SerializeField] private InputActionReference _speedAction;
    [SerializeField] private InputActionReference _targetAction;
    [SerializeField] private InputActionReference _nextFloorAction;

    [Tooltip("스킬 1 ~ 4 순서대로 연결")]
    [SerializeField] private InputActionReference[] _skillActions;
    #endregion

    #region 프로퍼티
    /// <summary>
    /// 다음 층 도전 키를 누르고 있는 정도 (0 ~ 1). 길게 누르기 게이지 표시에 쓴다.
    /// </summary>
    public float NextFloorHoldProgress => _nextFloorAction.action.GetTimeoutCompletionPercentage();
    #endregion

    #region 이벤트
    public event Action OnAuto;
    public event Action OnSpeed;
    public event Action OnTarget;
    public event Action OnNextFloor;

    /// <summary>
    /// 눌린 스킬 슬롯 번호 (0 ~ 3)
    /// </summary>
    public event Action<int> OnSkill;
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

        #region NullCheck
        if (_autoAction == null || _speedAction == null || _targetAction == null || _nextFloorAction == null
            || _skillActions == null || _skillActions.Length == 0 || Array.IndexOf(_skillActions, null) >= 0)
        {
            Debug.LogError("[CombatInputHandler] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion
    }

    private void OnEnable()
    {
        _autoAction.action.performed += OnAutoPerformed;
        _speedAction.action.performed += OnSpeedPerformed;
        _targetAction.action.performed += OnTargetPerformed;
        _nextFloorAction.action.performed += OnNextFloorPerformed;

        for (int i = 0; i < _skillActions.Length; i++)
        {
            _skillActions[i].action.performed += OnSkillPerformed;
        }

        SetInputEnabled(true);
    }

    private void OnDisable()
    {
        _autoAction.action.performed -= OnAutoPerformed;
        _speedAction.action.performed -= OnSpeedPerformed;
        _targetAction.action.performed -= OnTargetPerformed;
        _nextFloorAction.action.performed -= OnNextFloorPerformed;

        for (int i = 0; i < _skillActions.Length; i++)
        {
            _skillActions[i].action.performed -= OnSkillPerformed;
        }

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
    /// 전투 입력을 켜거나 끈다. 메뉴가 열려 있을 때 끄면 Tab, Q 같은 키가 메뉴 조작과 겹치지 않는다.
    /// </summary>
    public void SetInputEnabled(bool isEnabled)
    {
        SetActionEnabled(_autoAction, isEnabled);
        SetActionEnabled(_speedAction, isEnabled);
        SetActionEnabled(_targetAction, isEnabled);
        SetActionEnabled(_nextFloorAction, isEnabled);

        for (int i = 0; i < _skillActions.Length; i++)
        {
            SetActionEnabled(_skillActions[i], isEnabled);
        }
    }

    private void SetActionEnabled(InputActionReference reference, bool isEnabled)
    {
        if (isEnabled)
        {
            reference.action.Enable();
        }
        else
        {
            reference.action.Disable();
        }
    }

    private void OnAutoPerformed(InputAction.CallbackContext context)
    {
        OnAuto?.Invoke();
    }

    private void OnSpeedPerformed(InputAction.CallbackContext context)
    {
        OnSpeed?.Invoke();
    }

    private void OnTargetPerformed(InputAction.CallbackContext context)
    {
        OnTarget?.Invoke();
    }

    private void OnNextFloorPerformed(InputAction.CallbackContext context)
    {
        OnNextFloor?.Invoke();
    }

    private void OnSkillPerformed(InputAction.CallbackContext context)
    {
        for (int i = 0; i < _skillActions.Length; i++)
        {
            if (context.action == _skillActions[i].action)
            {
                OnSkill?.Invoke(i);
                return;
            }
        }
    }
}
