using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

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
    #endregion

    #region 프로퍼티
    // 전투 입력을 막는 요소 체크
    public bool IsBlocked => _blockers.Count > 0;

    // Hold 같은 상호작용 진행(0~1) 파악
    public float NextFloorHoldProgress => NextFloorAction.GetTimeoutCompletionPercentage();

    // 막는 곳이 없을 때만 액션을 켠다
    protected override bool CanEnableActions => !IsBlocked;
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

    // performed: 길게 누르기가 끝난 순간
    protected override void BindNextFloor(InputAction action, bool isBind)
    {
        if (isBind)
        {
            action.performed += HandleNextFloorPerformed;
        }
        else
        {
            action.performed -= HandleNextFloorPerformed;
        }
    }

    private void HandleNextFloorPerformed(InputAction.CallbackContext context)
    {
        RaiseNextFloor();
    }
}
