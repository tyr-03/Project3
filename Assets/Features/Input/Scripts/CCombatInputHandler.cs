using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

#region 상세 설명
/*
[CCombatInputHandler의 역할]
"어떤 키가 눌렸는가"는 Input System이 알고, "눌렸을 때 무엇을 할까"는 HUD(관찰자)가 안다.
이 클래스는 그 둘 사이의 다리역할, 키 입력을 받아 C# event로 바꿔 알려 주기만 하고,
실제 동작(배속 바꾸기, 창 열기 등)은 이벤트를 구독한 쪽이 한다.
이렇게 나누면 키를 바꾸거나 패드를 추가해도 HUD 코드는 고칠 필요가 없다.
따라서 CCombatInputHandler는 키 입력이라는 상태 변화를 감지하고, 등록된 구독자들에게 알림(Invoke)을 보낸다.

- Auto / Speed / Target / NextFloor(Hold 1.2초) / Slot1~4
  Gameplay 맵은 전투 전용이 아니라 게임 단축키 모음이다. 같은 동작을 다른 장면(캠프 등)의 핸들러가 자기 뜻으로 읽는다. 전투에서 Slot1~4는 스킬 시전이다.
  길게 누르기(Hold)는 액션의 Interactions에서 정한다.
- 막고 있는 곳이 하나라도 있으면 꺼져 있고, 모두 풀어야 다시 켜진다. (지금 막는 곳: CPauseMenu, 승리·패배 창)
- CombatUI 프리팹의 자식(CombatInputHandler)에 두어 전투 씬에서만 살아 있다. 씬을 나가면 Combat 입력도 함께 꺼진다.

구독하는 곳 (버튼을 눌렀을 때와 같은 함수를 부른다)
- OnAuto, OnSpeed : CCombatControlBar
- OnTarget        : CTargetPriorityPanel
- OnNextFloor     : CNextFloorPanel (게이지는 NextFloorHoldProgress)
- OnNextFloorHoldStarted / OnNextFloorHoldCanceled : 아직 구독하는 곳 없음 (누르기 시작·중간에 뗐을 때 소리나 연출용)
- OnSkill         : CSkillSlotBar → CSkillSlotController.RequestCast. 빈 슬롯 키는 CSkillSlotBar가 무시한다.
*/
#endregion
/// <summary>
/// 전투 씬에서 게임 단축키(Gameplay 맵)를 C# 이벤트로 알리는 용도
/// 사용 방법
///  - 어디서든 CCombatInputHandler.Instance로 접근해 OnAuto / OnSpeed / OnTarget / OnNextFloor / OnSkill(번호)를 구독한다.
///  - 창이 떠 있는 동안 입력을 막으려면 AddInputBlock(this), 닫을 때 RemoveInputBlock(this)를 부른다.
/// </summary>
public class CCombatInputHandler : MonoBehaviour
{
    #region 싱글톤
    // 값은 Awake에서 넣고, 파괴될 때 OnDestroy에서 비운다.
    public static CCombatInputHandler Instance { get; private set; }
    #endregion

    #region 인스펙터
    // InputActionReference: 인스펙터에서 참조로 연결
    [SerializeField] private InputActionReference _autoAction;
    [SerializeField] private InputActionReference _speedAction;
    [SerializeField] private InputActionReference _targetAction;
    [SerializeField] private InputActionReference _nextFloorAction;

    // 스킬 4개는 같은 방식으로 처리하므로 배열로 묶는다.
    // 도중에 변경되지 않음 (차후 전투 기획 변경 시 확인)
    [Tooltip("스킬 1 ~ 4 순서대로 연결")]
    [SerializeField] private InputActionReference[] _skillActions;
    #endregion

    #region 내부 변수
    // 지금 전투 입력을 막고 있는 목록
    private readonly List<MonoBehaviour> _blockers = new List<MonoBehaviour>();
    private bool _isNextFloorDone;
    #endregion

    #region 프로퍼티
    // 전투 입력을 막는 요소 체크
    public bool IsBlocked => _blockers.Count > 0;

    // Hold 같은 상호작용 진행(0~1) 파악
    public float NextFloorHoldProgress => _nextFloorAction.action.GetTimeoutCompletionPercentage();
    #endregion

    #region 이벤트
    public event Action OnAuto;
    public event Action OnSpeed;
    public event Action OnTarget;
    public event Action OnNextFloor;
    public event Action OnNextFloorHoldStarted;
    public event Action OnNextFloorHoldCanceled;
    public event Action<int> OnSkill;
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

        #region NullCheck
        // 인스펙터 연결이 하나라도 빠지면 OnEnable에서 NullReferenceException이 나므로 미리 확인한다.
        // Array.IndexOf(_skillActions, null) >= 0 : 배열 안에 비어 있는 칸이 하나라도 있으면 true.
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
        // performed: 키 입력이 완성된 순간
        _autoAction.action.performed += OnAutoPerformed;
        _speedAction.action.performed += OnSpeedPerformed;
        _targetAction.action.performed += OnTargetPerformed;
        _nextFloorAction.action.performed += OnNextFloorPerformed;
        // started: 누르기 시작한 순간, canceled: 끝나기 전에 입력이 꺼진 순간
        _nextFloorAction.action.started += OnNextFloorStarted;
        _nextFloorAction.action.canceled += OnNextFloorCanceled;

        // 스킬 4개는 같은 함수 하나에 등록하고, 함수 안에서 어떤 액션인지 구분
        for (int i = 0; i < _skillActions.Length; i++)
        {
            _skillActions[i].action.performed += OnSkillPerformed;
        }

        // 방해받지 않을 시 Combat 입력을 구독
        SetActionsEnabled(!IsBlocked);
    }

    private void OnDisable()
    {
        _autoAction.action.performed -= OnAutoPerformed;
        _speedAction.action.performed -= OnSpeedPerformed;
        _targetAction.action.performed -= OnTargetPerformed;
        _nextFloorAction.action.performed -= OnNextFloorPerformed;
        _nextFloorAction.action.started -= OnNextFloorStarted;
        _nextFloorAction.action.canceled -= OnNextFloorCanceled;

        for (int i = 0; i < _skillActions.Length; i++)
        {
            _skillActions[i].action.performed -= OnSkillPerformed;
        }

        // 전투 씬을 나갈 시 Combat 키도 해제
        SetActionsEnabled(false);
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
    /// 전투 입력을 막는다.
    /// 막은 쪽은 창이 닫힐 때 반드시 RemoveInputBlock으로 풀어 준다.
    /// </summary>
    /// <param name="blocker">막는 쪽 (보통 this)</param>
    public void AddInputBlock(MonoBehaviour blocker)
    {
        // 같은 곳이 두 번 막아도 한 번만 기록한다. (풀 때 한 번이면 풀리도록)
        if (blocker == null || _blockers.Contains(blocker))
        {
            return;
        }

        _blockers.Add(blocker);
        RefreshInput();
    }

    /// <summary>
    /// AddInputBlock으로 막은 것을 푼다. 막고 있는 곳이 모두 풀리면 전투 입력이 다시 켜진다.
    /// </summary>
    /// <param name="blocker">막았던 쪽 (보통 this)</param>
    public void RemoveInputBlock(MonoBehaviour blocker)
    {
        // Remove는 목록에 있으면 지우고 true, 없으면 아무것도 하지 않고 false를 돌려준다.
        if (_blockers.Remove(blocker))
        {
            RefreshInput();
        }
    }

    // 막고 있는 곳이 없고 이 컴포넌트가 켜져 있을 때만 액션을 켠다.
    private void RefreshInput()
    {
        SetActionsEnabled(isActiveAndEnabled && !IsBlocked);
    }

    /// <summary>
    /// 전투 액션을 모두 켜거나 끈다. 밖에서는 AddInputBlock / RemoveInputBlock을 쓴다.
    /// </summary>
    /// <param name="isEnabled">true면 켜기, false면 끄기</param>
    private void SetActionsEnabled(bool isEnabled)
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

    /// <summary>
    /// 액션 하나를 켜거나 끈다.
    /// </summary>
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

    private void OnNextFloorStarted(InputAction.CallbackContext context)
    {
        _isNextFloorDone = false;
        OnNextFloorHoldStarted?.Invoke();
    }

    private void OnNextFloorPerformed(InputAction.CallbackContext context)
    {
        _isNextFloorDone = true;
        OnNextFloor?.Invoke();
    }

    private void OnNextFloorCanceled(InputAction.CallbackContext context)
    {
        // 끝까지 누른 뒤 손을 뗀 경우는 취소가 아니므로 알리지 않는다.
        if (_isNextFloorDone)
        {
            _isNextFloorDone = false;
            return;
        }

        OnNextFloorHoldCanceled?.Invoke();
    }

    /// <summary>
    /// 스킬 키 4개가 공통으로 쓰는 콜백. 눌린 액션이 배열의 몇 번째인지 찾아 그 번호를 알린다.
    /// </summary>
    private void OnSkillPerformed(InputAction.CallbackContext context)
    {
        // context.action은 지금 눌린 액션이다. 배열을 돌며 같은 액션을 찾으면 그 인덱스가 슬롯 번호.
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
