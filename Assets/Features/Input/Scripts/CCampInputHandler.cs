using System;
using UnityEngine;
using UnityEngine.InputSystem;

#region 상세 설명
/*
[CCampInputHandler의 역할]
전투의 CCombatInputHandler와 같은 구조로, 캠프에서 게임 단축키(Gameplay 맵)를 C# 이벤트로 바꿔 알려 주기만 한다.
"눌렸을 때 무엇을 할까"는 구독한 화면이 정한다. 같은 키라도 화면마다 뜻이 다르다.

- Gameplay 맵은 게임 단축키 모음이다. 키 설정에서 바꾼 키가 전투와 캠프에 함께 적용된다.
  전투 → 캠프에서의 뜻 (편성 화면 기준)
  Slot1~4   : 스킬 시전 → 편성 슬롯 고르기
  Auto      : AUTO 켜고 끄기 → 동료 ⇄ 총기 편성 전환
  Target    : 타겟 우선순위 순환 → 정렬 순환
  Speed     : 배속 → 강화 화면 열기
  NextFloor : 다음 층 → 스킬 변경 화면 열기
- NextFloor는 전투용으로 "길게 누르기(Hold)"가 걸려 있다. 캠프에서는 누르기 시작한 순간(started)을 읽어 짧게 눌러도 바로 반응한다.
  (액션 설정은 그대로 두어 전투의 길게 누르기는 바뀌지 않는다)
- 이 오브젝트가 켜져 있는 동안 액션을 켜고, 꺼지면 끈다. 캠프 씬에 두므로 씬을 나가면 함께 꺼진다.
- 창이 여러 개 겹칠 수 있으므로, 구독한 화면이 "내가 맨 위 창인가"(CBackKeyStack.IsTop)를 확인하고 처리한다.

구독하는 곳
- OnAuto, OnSpeed : CCampManageScreen (강화·편성 공통 화면)
- OnSlot, OnNextFloor : CFormationPart, CUpgradePart (지금 켜진 쪽만)
- OnTarget : CUpgradeListPanel (정렬 목록), CTargetPriorityPopup (대상 바꾸기)
- OnSlot도 CTargetPriorityPopup (슬롯 카드 고르기)
*/
#endregion
/// <summary>
/// 캠프 씬에서 게임 단축키(Gameplay 맵)를 C# 이벤트로 알리는 용도
/// 사용 방법
///  - 캠프 씬(테스트는 TestUI)의 오브젝트에 붙이고 액션 참조를 연결한다.
///  - 어디서든 CCampInputHandler.Instance로 접근해 OnSlot(번호) / OnAuto / OnTarget / OnSpeed / OnNextFloor를 구독한다.
/// </summary>
public class CCampInputHandler : MonoBehaviour
{
    #region 싱글톤
    // 값은 Awake에서 넣고, 파괴될 때 OnDestroy에서 비운다.
    public static CCampInputHandler Instance { get; private set; }
    #endregion

    #region 인스펙터
    [SerializeField] private InputActionReference _autoAction;      // Gameplay/Auto
    [SerializeField] private InputActionReference _speedAction;     // Gameplay/Speed
    [SerializeField] private InputActionReference _targetAction;    // Gameplay/Target
    [SerializeField] private InputActionReference _nextFloorAction; // Gameplay/NextFloor
    [Tooltip("Gameplay/Slot1 ~ Slot4 순서대로 연결")]
    [SerializeField] private InputActionReference[] _slotActions;
    #endregion

    #region 이벤트
    public event Action OnAuto;
    public event Action OnSpeed;
    public event Action OnTarget;
    public event Action OnNextFloor;
    public event Action<int> OnSlot;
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
        if (_autoAction == null || _speedAction == null || _targetAction == null || _nextFloorAction == null
            || _slotActions == null || _slotActions.Length == 0 || Array.IndexOf(_slotActions, null) >= 0)
        {
            Debug.LogError("[CampInputHandler] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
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
        // started: 누르기 시작한 순간 (길게 누르기를 기다리지 않음)
        _nextFloorAction.action.started += OnNextFloorStarted;

        // 슬롯 4개는 같은 함수 하나에 등록하고, 함수 안에서 어떤 액션인지 구분
        for (int i = 0; i < _slotActions.Length; i++)
        {
            _slotActions[i].action.performed += OnSlotPerformed;
        }

        SetActionsEnabled(true);
    }

    private void OnDisable()
    {
        _autoAction.action.performed -= OnAutoPerformed;
        _speedAction.action.performed -= OnSpeedPerformed;
        _targetAction.action.performed -= OnTargetPerformed;
        _nextFloorAction.action.started -= OnNextFloorStarted;

        for (int i = 0; i < _slotActions.Length; i++)
        {
            _slotActions[i].action.performed -= OnSlotPerformed;
        }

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
    /// 캠프에서 읽는 액션을 모두 켜거나 끈다.
    /// </summary>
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
        OnNextFloor?.Invoke();
    }

    /// <summary>
    /// 슬롯 키 4개가 공통으로 쓰는 콜백. 눌린 액션이 배열의 몇 번째인지 찾아 그 번호를 알린다.
    /// </summary>
    private void OnSlotPerformed(InputAction.CallbackContext context)
    {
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
