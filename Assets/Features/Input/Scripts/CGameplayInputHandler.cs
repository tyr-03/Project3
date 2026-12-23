using System;
using UnityEngine;
using UnityEngine.InputSystem;

#region 상세 설명
/*
[게임 단축키 처리기의 공통 부모]
Gameplay 맵(Auto / Speed / Target / NextFloor / Slot1~4)은 전투와 캠프가 함께 쓰는 게임 단축키 모음이다.
키를 받아 C# 이벤트로 알리는 일은 두 장면이 같고, 다른 점은 두 가지뿐이다.
- NextFloor를 읽는 시점: 전투는 길게 누르기가 끝난 순간(performed), 캠프는 누르기 시작한 순간(started)
- 액션을 켜 두는 조건: 전투는 막는 창이 없을 때만, 캠프는 늘

그래서 공통 부분(액션 연결, 켜고 끄기, 번호 키 구분)은 이 클래스가 하고,
다른 부분은 BindNextFloor / CanEnableActions를 상속한 클래스가 정한다.
싱글톤(Instance)은 구독하는 쪽이 장면에 맞는 타입으로 찾도록 상속한 클래스마다 따로 둔다.
*/
#endregion
/// <summary>
/// 게임 단축키(Gameplay 맵)를 C# 이벤트로 알리는 처리기의 부모 클래스
/// 사용 방법
///  - 직접 붙이지 않고 상속한 처리기(CCombatInputHandler, CCampInputHandler)를 붙인다.
///  - 구독하는 쪽은 OnAuto / OnSpeed / OnTarget / OnNextFloor / OnSlot(번호)을 구독한다.
/// </summary>
public abstract class CGameplayInputHandler : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private InputActionReference _autoAction;       // Gameplay/Auto
    [SerializeField] private InputActionReference _speedAction;      // Gameplay/Speed
    [SerializeField] private InputActionReference _targetAction;     // Gameplay/Target
    [SerializeField] private InputActionReference _nextFloorAction;  // Gameplay/NextFloor
    [Tooltip("Gameplay/Slot1 ~ Slot4 순서대로 연결")]
    [SerializeField] private InputActionReference[] _slotActions;
    #endregion

    #region 프로퍼티
    // 지금 액션을 켜 둘 수 있는지 (전투는 막는 창이 없을 때만)
    protected virtual bool CanEnableActions => true;

    // 상속한 클래스가 NextFloor의 길게 누르기 진행을 읽을 때 쓴다
    protected InputAction NextFloorAction => _nextFloorAction.action;
    #endregion

    #region 이벤트
    public event Action OnAuto;
    public event Action OnSpeed;
    public event Action OnTarget;
    public event Action OnNextFloor;
    public event Action<int> OnSlot;
    #endregion

    #region 이벤트 함수
    protected virtual void Awake()
    {
        #region NullCheck
        // Array.IndexOf(_slotActions, null) >= 0 : 배열 안에 비어 있는 칸이 하나라도 있으면 true.
        if (_autoAction == null || _speedAction == null || _targetAction == null || _nextFloorAction == null
            || _slotActions == null || _slotActions.Length == 0 || Array.IndexOf(_slotActions, null) >= 0)
        {
            Debug.LogError("[" + GetType().Name + "] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion
    }

    protected virtual void OnEnable()
    {
        // performed: 키 입력이 완성된 순간
        _autoAction.action.performed += HandleAutoPerformed;
        _speedAction.action.performed += HandleSpeedPerformed;
        _targetAction.action.performed += HandleTargetPerformed;
        BindNextFloor(_nextFloorAction.action, true);

        // 번호 키 4개는 같은 함수 하나에 등록하고, 함수 안에서 어떤 액션인지 구분
        for (int i = 0; i < _slotActions.Length; i++)
        {
            _slotActions[i].action.performed += HandleSlotPerformed;
        }

        SetActionsEnabled(CanEnableActions);
    }

    protected virtual void OnDisable()
    {
        _autoAction.action.performed -= HandleAutoPerformed;
        _speedAction.action.performed -= HandleSpeedPerformed;
        _targetAction.action.performed -= HandleTargetPerformed;
        BindNextFloor(_nextFloorAction.action, false);

        for (int i = 0; i < _slotActions.Length; i++)
        {
            _slotActions[i].action.performed -= HandleSlotPerformed;
        }

        // 장면을 나가면 액션도 끈다
        SetActionsEnabled(false);
    }
    #endregion

    /// <summary>
    /// NextFloor 액션의 콜백을 연결하거나 끊는다. 다음 층 알림은 RaiseNextFloor로 보낸다.
    /// </summary>
    /// <param name="action">NextFloor 액션</param>
    /// <param name="isBind">true면 연결, false면 끊기</param>
    protected abstract void BindNextFloor(InputAction action, bool isBind);

    /// <summary>
    /// OnNextFloor를 알린다. (이벤트는 선언한 클래스 안에서만 부를 수 있어 상속한 클래스용으로 둔다)
    /// </summary>
    protected void RaiseNextFloor()
    {
        OnNextFloor?.Invoke();
    }

    /// <summary>
    /// 지금 켜 둘 수 있는지(CanEnableActions)를 다시 보고 액션을 켜거나 끈다.
    /// </summary>
    protected void RefreshActions()
    {
        SetActionsEnabled(isActiveAndEnabled && CanEnableActions);
    }

    /// <summary>
    /// Gameplay 액션을 모두 켜거나 끈다.
    /// </summary>
    /// <param name="isEnabled">true면 켜기, false면 끄기</param>
    private void SetActionsEnabled(bool isEnabled)
    {
        SetActionEnabled(_autoAction, isEnabled);
        SetActionEnabled(_speedAction, isEnabled);
        SetActionEnabled(_targetAction, isEnabled);
        SetActionEnabled(_nextFloorAction, isEnabled);

        for (int i = 0; i < _slotActions.Length; i++)
        {
            SetActionEnabled(_slotActions[i], isEnabled);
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

    private void HandleAutoPerformed(InputAction.CallbackContext context)
    {
        OnAuto?.Invoke();
    }

    private void HandleSpeedPerformed(InputAction.CallbackContext context)
    {
        OnSpeed?.Invoke();
    }

    private void HandleTargetPerformed(InputAction.CallbackContext context)
    {
        OnTarget?.Invoke();
    }

    /// <summary>
    /// 번호 키 4개가 공통으로 쓰는 콜백. 눌린 액션이 배열의 몇 번째인지 찾아 그 번호를 알린다.
    /// </summary>
    private void HandleSlotPerformed(InputAction.CallbackContext context)
    {
        // context.action은 지금 눌린 액션이다. 배열을 돌며 같은 액션을 찾으면 그 인덱스가 번호.
        for (int i = 0; i < _slotActions.Length; i++)
        {
            if (context.action == _slotActions[i].action)
            {
                OnSlot?.Invoke(i);
                return;
            }
        }
    }
}
