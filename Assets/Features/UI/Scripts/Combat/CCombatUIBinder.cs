using System;
using UnityEngine;

#region 상세 설명
/*
[Binder(연결자)를 따로 둔 이유]
승리 창(CStageClearPanel)이나 다음 층 패널(CNextFloorPanel)이 전투 코드를 직접 알면,
전투 코드가 바뀔 때 UI 여러 곳을 고쳐야 한다.
그래서 전투 쪽과 UI 쪽을 아는 것은 이 Binder 하나로 모으고, 나머지 UI는 자기 일만 한다.

- 씬 참조(전투 매니저, 플레이어, 자동 시전)는 여기에만 연결한다. Awake에서 HUD 부품들에 Bind(...)로 넘겨 준다.
  그래서 다른 전투 씬에 CombatUI를 놓아도 이 컴포넌트의 세 칸만 연결하면 된다.
- [DefaultExecutionOrder(-100)]: 숫자가 작을수록 먼저 실행된다. 이 Binder의 Awake가 HUD 부품들의 Awake, OnEnable보다
  먼저 불려야, 부품이 OnEnable에서 받은 참조를 구독할 수 있다. (부품의 Bind는 참조만 저장)
[승리, 패배 후 흐름] (전투 쪽 API 연결)
승리, 패배 후 무엇을 할지(자동 진행, 반복 모드, 층 이동)는 전투 쪽 CCombatManager가 정한다. UI는 창만 보여 준다.
- 확인 창이 필요할 때만 전투 쪽이 요청한다.
  OnVictoryConfirmRequested(대기 초) → 승리 창 ShowVictory, OnDefeatConfirmRequested(층, 물질, 코어, 대기 초) → 패배 창 ShowDefeat
- 승리 창에 보여 줄 물질과 코어 수는, 요청보다 먼저 오는 전투 결과(CStageFlowEventChannelSO.OnStageResult)를 받아 두었다가 그대로 넘긴다.
- 갈 층이 없으면(마지막 층 승리, 첫 층 패배) 창에 그 버튼을 보이지 않게 층이 있는지도 함께 넘긴다.
- 창에서 고른 결과는 SelectNextStage / SelectRepeatStage / SelectRetryStage / SelectPreviousStage로 넘긴다.
- "다음 층 도전"(반복 모드에서만 보임)은 ChallengeNextFloor로 넘긴다.
- 전투 설정(자동 진행, 대기 시간)은 켜질 때 한 번, 바뀔 때마다(CCombatSettings.OnChanged) SetAutoAdvance, SetAutoAdvanceDelay로 넘긴다.
- 승리한 순간에 나오는 안내가 있으면(CGuideSceneLink.IsVictoryHeld) 승리 창을 열지 않는다.
  그동안 온 요청은 들고 있다가, 안내가 캠프로 돌아가지 않고 끝나면(OnVictoryReleased) 전투 설정을 되돌리고 그대로 승리 창을 연다.
- 패배 창의 코어 수는 전투 쪽이 넘기는 값을 그대로 쓴다. (지금은 코어를 주는 로직이 없어 항상 0)
*/
#endregion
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
