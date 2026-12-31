using System;
using UnityEngine;

/// <summary>
/// 전투 쪽의 승리, 패배 확인 요청을 받아 결과 창을 열고, 창에서 고른 다음 행동을 전투 매니저에 넘긴다.
/// 사용 방법
///  - CombatUI 프리팹 루트에 있다. 전투 씬에서 Combat Manager, Player, Auto Caster 세 칸만 연결하면 된다.
/// </summary>
[DefaultExecutionOrder(-100)]
public class CCombatUIBinder : MonoBehaviour
{
    #region 인스펙터
    [Header("씬 참조 (전투 씬에서 연결)")]
    [SerializeField] private CCombatManager _combatManager;
    [SerializeField] private CPlayerController _player;
    [SerializeField] private CCompanionAutoCaster _autoCaster;

    [Header("전투 흐름")]
    [Tooltip("전투 결과(획득한 물질, 코어)를 받는 이벤트 채널 (EventChannel_StageFlow)")]
    [SerializeField] private CStageFlowEventChannelSO _flowEvents;

    [Header("묶음 프리팹 안의 UI")]
    [SerializeField] private CStageClearPanel _stageClearPanel;
    [SerializeField] private CStageFailPanel _stageFailPanel;
    [SerializeField] private CNextFloorPanel _nextFloorPanel;

    [Header("씬 참조를 넘겨 줄 HUD")]
    [SerializeField] private CHpBar _hpBar;
    [SerializeField] private CHitVignette _hitVignette;
    [SerializeField] private CStageProgressBar _stageProgressBar;
    [SerializeField] private CWaveBanner _waveBanner;
    [SerializeField] private CCombatControlBar _controlBar;

    [Header("안내")]
    [SerializeField] private CGuideSceneLink _guideScene;
    #endregion

    #region 상수
    private const int FirstFloor = 1;
    #endregion

    #region 내부 변수
    private StageResultData _lastResult;    // 가장 최근 전투 결과 (승리 창에 넘김)
    private int _heldVictoryDelay;          // 승리 안내 동안 들고 있는 승리 창 요청의 대기 시간(초). 0이면 없음
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_combatManager == null || _player == null || _autoCaster == null || _flowEvents == null
            || _stageClearPanel == null || _stageFailPanel == null || _nextFloorPanel == null
            || _hpBar == null || _hitVignette == null || _stageProgressBar == null || _waveBanner == null || _controlBar == null
            || _guideScene == null)
        {
            Debug.LogError("[CombatUIBinder] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        // HUD 부품에 씬 참조 넘기기 (DefaultExecutionOrder 덕분에 부품의 OnEnable보다 먼저 실행됨)
        _hpBar.Bind(_player);
        _hitVignette.Bind(_player);
        _stageProgressBar.Bind(_combatManager);
        _waveBanner.Bind(_combatManager);
        _nextFloorPanel.Bind(_combatManager);
        _controlBar.Bind(_autoCaster);
        _guideScene.Bind(_combatManager);
    }

    private void OnEnable()
    {
        _flowEvents.OnStageResult += HandleStageResult;
        _combatManager.OnVictoryConfirmRequested += HandleVictoryConfirmRequested;
        _combatManager.OnDefeatConfirmRequested += HandleDefeatConfirmRequested;
        _stageClearPanel.OnNextRequested += HandleNextRequested;
        _stageClearPanel.OnRepeatRequested += HandleRepeatRequested;
        _stageFailPanel.OnRetryRequested += HandleRetryRequested;
        _stageFailPanel.OnPreviousRequested += HandlePreviousRequested;
        _nextFloorPanel.OnNextFloorRequested += HandleNextFloorRequested;
        _guideScene.OnVictoryReleased += HandleVictoryReleased;

        // 전투 설정: 지금 값을 한 번 넘기고, 바뀔 때마다 다시 넘김
        CCombatSettings.OnChanged += HandleCombatSettingsChanged;
        ApplyCombatSettings();
    }

    private void OnDisable()
    {
        _flowEvents.OnStageResult -= HandleStageResult;
        _combatManager.OnVictoryConfirmRequested -= HandleVictoryConfirmRequested;
        _combatManager.OnDefeatConfirmRequested -= HandleDefeatConfirmRequested;
        _stageClearPanel.OnNextRequested -= HandleNextRequested;
        _stageClearPanel.OnRepeatRequested -= HandleRepeatRequested;
        _stageFailPanel.OnRetryRequested -= HandleRetryRequested;
        _stageFailPanel.OnPreviousRequested -= HandlePreviousRequested;
        _nextFloorPanel.OnNextFloorRequested -= HandleNextFloorRequested;
        _guideScene.OnVictoryReleased -= HandleVictoryReleased;

        // static 이벤트라 꼭 해제 (씬이 바뀌어도 남아 있음)
        CCombatSettings.OnChanged -= HandleCombatSettingsChanged;
    }
    #endregion

    // OnChanged 이벤트를 받았을 때
    private void HandleCombatSettingsChanged()
    {
        ApplyCombatSettings();
    }

    /// <summary>
    /// 전투 설정 값을 전투 매니저에 넘긴다.
    /// </summary>
    private void ApplyCombatSettings()
    {
        // 승리 안내가 나오는 동안은 다음 층이 바로 시작되지 않게 그대로 둠
        if (_guideScene.IsVictoryHeld)
        {
            return;
        }

        _combatManager.SetAutoAdvance(CCombatSettings.AutoAdvance);
        _combatManager.SetAutoAdvanceDelay(CCombatSettings.AutoAdvanceDelay);
    }

    // OnStageResult 이벤트를 받았을 때 (승리 창에 보여 줄 결과를 받아 둠)
    private void HandleStageResult(StageResultData result)
    {
        _lastResult = result;
    }

    /// <summary>
    /// 전투 쪽이 승리 확인을 요청하면 승리 창을 연다.
    /// </summary>
    private void HandleVictoryConfirmRequested(int delaySeconds)
    {
        if (_guideScene.IsVictoryHeld)
        {
            _heldVictoryDelay = delaySeconds;
            return;
        }

        Debug.Log("[CombatUIBinder] 승리 확인 창 (대기 " + delaySeconds + "초)");
        _stageClearPanel.ShowVictory(_lastResult, _combatManager.HasNextStage, delaySeconds);
    }

    /// <summary>
    /// 승리 안내가 끝나면 들고 있던 요청으로 승리 창을 연다.
    /// </summary>
    private void HandleVictoryReleased()
    {
        // 안내 동안 바꿔 둔 자동 진행 설정을 되돌림
        ApplyCombatSettings();

        if (_heldVictoryDelay > 0)
        {
            int delaySeconds = _heldVictoryDelay;
            _heldVictoryDelay = 0;
            HandleVictoryConfirmRequested(delaySeconds);
        }
    }

    /// <summary>
    /// 전투 쪽이 패배 확인을 요청하면 패배 창을 연다.
    /// </summary>
    private void HandleDefeatConfirmRequested(int floorIndex, int earnedGold, int earnedCore, int delaySeconds)
    {
        Debug.Log("[CombatUIBinder] 패배 확인 창 (B" + floorIndex + "F, 복제 물질 " + earnedGold + ", 대기 " + delaySeconds + "초)");
        _stageFailPanel.ShowDefeat(earnedGold, earnedCore, HasPreviousStage(), delaySeconds);
    }

    // 전투 쪽이 이전 층으로 보내 주는 조건과 같게 확인 (첫 층이면 전투 쪽은 같은 층을 다시 시작한다)
    private bool HasPreviousStage()
    {
        int floorIndex = _combatManager.CurrentFloorIndex;
        return floorIndex > FirstFloor && _combatManager.GetStageByFloor(floorIndex - 1) != null;
    }

    // 창에서 고른 결과를 전투 매니저에 넘김 (층 이동, 반복 모드는 전투 쪽이 처리)
    private void HandleNextRequested()
    {
        _combatManager.SelectNextStage();
    }

    private void HandleRepeatRequested()
    {
        _combatManager.SelectRepeatStage();
    }

    private void HandleRetryRequested()
    {
        _combatManager.SelectRetryStage();
    }

    private void HandlePreviousRequested()
    {
        _combatManager.SelectPreviousStage();
    }

    private void HandleNextFloorRequested()
    {
        _combatManager.ChallengeNextFloor();
    }
}
