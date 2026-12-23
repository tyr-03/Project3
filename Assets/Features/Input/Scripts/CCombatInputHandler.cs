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
액션 연결과 켜고 끄기는 캠프와 같은 부모(CGameplayInputHandler)가 하고, 이 클래스는 전투에만 있는 것을 더한다.

- Auto / Speed / Target / NextFloor(Hold 1.2초) / Slot1~4
  Gameplay 맵은 전투 전용이 아니라 게임 단축키 모음이다. 같은 동작을 다른 장면(캠프 등)의 핸들러가 자기 뜻으로 읽는다. 전투에서 Slot1~4는 스킬 시전이다.
  길게 누르기(Hold)는 액션의 Interactions에서 정한다.
- 막고 있는 곳이 하나라도 있으면 꺼져 있고, 모두 풀어야 다시 켜진다. (지금 막는 곳: CPauseMenu, 승리·패배 창)
- CombatUI 프리팹의 자식(CombatInputHandler)에 두어 전투 씬에서만 살아 있다. 씬을 나가면 전투 단축키도 함께 꺼진다.

구독하는 곳 (버튼을 눌렀을 때와 같은 함수를 부른다)
- OnAuto, OnSpeed : CCombatControlBar
- OnTarget        : CTargetPriorityPanel
- OnNextFloor     : CNextFloorPanel (게이지는 NextFloorHoldProgress)
- OnNextFloorHoldStarted / OnNextFloorHoldCanceled : 아직 구독하는 곳 없음 (누르기 시작·중간에 뗐을 때 소리나 연출용)
- OnSlot          : CSkillSlotBar → CSkillSlotController.RequestCast (전투에서 번호 키는 스킬 시전). 빈 슬롯 키는 CSkillSlotBar가 무시한다.
*/
#endregion
/// <summary>
/// 전투 씬에서 게임 단축키(Gameplay 맵)를 C# 이벤트로 알리는 용도
/// 사용 방법
///  - 어디서든 CCombatInputHandler.Instance로 접근해 OnAuto / OnSpeed / OnTarget / OnNextFloor / OnSlot(번호)를 구독한다.
///  - 창이 떠 있는 동안 입력을 막으려면 AddInputBlock(this), 닫을 때 RemoveInputBlock(this)를 부른다.
/// </summary>
// 구독하는 UI가 OnEnable에서 바로 Instance를 찾을 수 있게 먼저 깨어난다
[DefaultExecutionOrder(-100)]
public class CCombatInputHandler : CGameplayInputHandler
{
    #region 싱글톤
    // 값은 Awake에서 넣고, 파괴될 때 OnDestroy에서 비운다.
    public static CCombatInputHandler Instance { get; private set; }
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
    public float NextFloorHoldProgress => NextFloorAction.GetTimeoutCompletionPercentage();

    // 막는 곳이 없을 때만 액션을 켠다
    protected override bool CanEnableActions => !IsBlocked;
    #endregion

    #region 이벤트
    public event Action OnNextFloorHoldStarted;
    public event Action OnNextFloorHoldCanceled;

    #endregion

    #region 이벤트 함수
    protected override void Awake()
    {
        // 싱글톤
        if (Instance != null && Instance != this)
        {
            enabled = false;
            Destroy(gameObject);
            return;
        }

        Instance = this;
        base.Awake();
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
        RefreshActions();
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
            RefreshActions();
        }
    }

    // performed: 길게 누르기가 끝난 순간 / started: 누르기 시작한 순간 / canceled: 끝나기 전에 입력이 꺼진 순간
    protected override void BindNextFloor(InputAction action, bool isBind)
    {
        if (isBind)
        {
            action.performed += HandleNextFloorPerformed;
            action.started += HandleNextFloorStarted;
            action.canceled += HandleNextFloorCanceled;
        }
        else
        {
            action.performed -= HandleNextFloorPerformed;
            action.started -= HandleNextFloorStarted;
            action.canceled -= HandleNextFloorCanceled;
        }
    }

    private void HandleNextFloorStarted(InputAction.CallbackContext context)
    {
        _isNextFloorDone = false;
        OnNextFloorHoldStarted?.Invoke();
    }

    private void HandleNextFloorPerformed(InputAction.CallbackContext context)
    {
        _isNextFloorDone = true;
        RaiseNextFloor();
    }

    private void HandleNextFloorCanceled(InputAction.CallbackContext context)
    {
        // 끝까지 누른 뒤 손을 뗀 경우는 취소가 아니므로 알리지 않는다.
        if (_isNextFloorDone)
        {
            _isNextFloorDone = false;
            return;
        }

        OnNextFloorHoldCanceled?.Invoke();
    }
}
