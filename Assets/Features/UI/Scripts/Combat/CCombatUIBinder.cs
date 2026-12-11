using System;
using UnityEngine;

#region 상세 설명
/*
[Binder(연결자)를 따로 둔 이유]
승리 창(CStageClearPanel)이나 다음 층 패널(CNextFloorPanel)이 전투 코드를 직접 알면,
전투 코드가 바뀔 때 UI 여러 곳을 고쳐야 한다.
그래서 전투 쪽과 UI 쪽을 아는 것은 이 Binder 하나로 모으고, 나머지 UI는 자기 일만 하게 했다.

- 승리(OnStageCleared) → 승리 창 CStageClearPanel.ShowVictory(), 패배(OnStageFailed) → 패배 창 CStageFailPanel.ShowDefeat()
- 스테이지를 실제로 시작하는 일은 UI가 하지 않는다. 지금은 임시 CTestStageFlow(Shared/Test)가 요청을 받아 시작한다.
TODO: [요청 · 스테이지 진행 담당] 승리·패배 후 자동 진행 판단, 반복 모드, 층 이동을 진행 쪽 로직으로 만든다. 자동 진행 값은 진행 쪽이 갖고, UI가 설정이 바뀔 때 넘긴다.
      예: SetAutoAdvance(bool), SetAutoAdvanceDelay(int 초), event OnVictoryConfirmRequested(대기 초) / OnDefeatConfirmRequested(층, 물질, 코어, 대기 초) / OnRepeatModeChanged(bool)
      SelectNextStage·SelectRepeatStage·SelectRetryStage·SelectPreviousStage·ChallengeNextFloor → 연결: 확인 요청 이벤트로 창을 열고 결과를 Select~로 넘김 (CTestStageFlow 삭제)
*/
#endregion
/// <summary>
/// 전투 결과(승리·패배)를 받아 결과 창을 열고, 창에서 고른 다음 행동을 스테이지 요청 이벤트로 알린다.
/// 사용 방법
///  - CombatUI 프리팹 루트에 있다. 전투 씬에서 Combat Manager만 연결하면 된다.
///  - 스테이지를 시작하는 쪽은 OnNextStageRequested / OnRepeatStageRequested / OnRetryStageRequested / OnPreviousStageRequested를
///    구독한다. 모두 방금 끝난 스테이지를 넘기며, 몇 층을 시작할지는 받는 쪽이 정한다.
/// </summary>
public class CCombatUIBinder : MonoBehaviour
{
    #region 인스펙터
    [Header("씬 참조 (전투 씬에서 연결)")]
    [SerializeField] private CCombatManager _combatManager;

    [Header("묶음 프리팹 안의 UI")]
    [SerializeField] private CStageClearPanel _stageClearPanel;
    [SerializeField] private CStageFailPanel _stageFailPanel;
    [SerializeField] private CNextFloorPanel _nextFloorPanel;
    #endregion

    #region 내부 변수
    private CStageDataSO _currentStage;     // 마지막으로 끝난(승리·패배) 스테이지. 요청 이벤트에 함께 넘긴다.
    #endregion

    #region 이벤트
    // 모두 끝난 스테이지를 넘기며, 몇 층을 시작할지는 받는 쪽이 정함
    public event Action<CStageDataSO> OnNextStageRequested;
    public event Action<CStageDataSO> OnRepeatStageRequested;
    public event Action<CStageDataSO> OnRetryStageRequested;
    public event Action<CStageDataSO> OnPreviousStageRequested;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_combatManager == null || _stageClearPanel == null || _stageFailPanel == null || _nextFloorPanel == null)
        {
            Debug.LogError("[CombatUIBinder] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion
    }

    private void OnEnable()
    {
        _combatManager.OnStageCleared += HandleStageCleared;
        _combatManager.OnStageFailed += HandleStageFailed;
        _stageClearPanel.OnNextRequested += HandleNextRequested;
        _stageClearPanel.OnRepeatRequested += HandleRepeatRequested;
        _stageFailPanel.OnRetryRequested += HandleRetryRequested;
        _stageFailPanel.OnPreviousRequested += HandlePreviousRequested;
        _nextFloorPanel.OnNextFloorRequested += HandleNextRequested;
    }

    private void OnDisable()
    {
        _combatManager.OnStageCleared -= HandleStageCleared;
        _combatManager.OnStageFailed -= HandleStageFailed;
        _stageClearPanel.OnNextRequested -= HandleNextRequested;
        _stageClearPanel.OnRepeatRequested -= HandleRepeatRequested;
        _stageFailPanel.OnRetryRequested -= HandleRetryRequested;
        _stageFailPanel.OnPreviousRequested -= HandlePreviousRequested;
        _nextFloorPanel.OnNextFloorRequested -= HandleNextRequested;
    }
    #endregion

    /// <summary>
    /// 승리 알림을 받으면 승리 창을 연다.
    /// </summary>
    private void HandleStageCleared(CStageDataSO stage, int earnedGold)
    {
        _currentStage = stage;
        Debug.Log($"[CombatUIBinder] 승리 - 승리 처리 창을 연다. (B{stage.FloorIndex}F, 획득 {earnedGold})");
        _stageClearPanel.ShowVictory();
    }

    /// <summary>
    /// 패배 알림을 받으면 패배 창을 연다. earnedGold는 그때까지 얻은 복제 물질
    /// </summary>
    private void HandleStageFailed(CStageDataSO stage, int earnedGold)
    {
        _currentStage = stage;

        // TODO: [요청 · 재화 담당 · CCurrencyControllerMain.cs] 패배했을 때 지급하는 복제 코어 수
        //       예: 패배 이벤트에 코어 수를 함께 넘기거나, public int LastFailCoreReward { get; }  → 연결: 아래 core 값
        //       지금은 패배 시 코어를 주는 로직이 없어 0으로 보여 준다.
        int core = 0;

        Debug.Log($"[CombatUIBinder] 패배 - 패배 창을 연다. (B{stage.FloorIndex}F, 복제 물질 {earnedGold})");
        _stageFailPanel.ShowDefeat(stage.FloorIndex, earnedGold, core);
    }

    // 창에서 고른 결과를 요청 이벤트로 전달
    private void HandleNextRequested()
    {
        Debug.Log("[CombatUIBinder] 다음 스테이지 요청");
        OnNextStageRequested?.Invoke(_currentStage);
    }

    private void HandleRepeatRequested()
    {
        Debug.Log("[CombatUIBinder] 현재 스테이지 반복 요청");
        OnRepeatStageRequested?.Invoke(_currentStage);
    }

    private void HandleRetryRequested()
    {
        // 다시 도전하면 반복 모드 끔 (더 높은 층으로 진행)
        _stageClearPanel.StopRepeat();
        Debug.Log("[CombatUIBinder] 다시 도전 요청");
        OnRetryStageRequested?.Invoke(_currentStage);
    }

    private void HandlePreviousRequested()
    {
        // 이전 스테이지로 내려가면 반복 모드 켬 (그 층을 계속 반복, 올라가려면 HUD의 다음 층 도전)
        _stageClearPanel.StartRepeat();
        Debug.Log("[CombatUIBinder] 이전 스테이지 요청");
        OnPreviousStageRequested?.Invoke(_currentStage);
    }
}
