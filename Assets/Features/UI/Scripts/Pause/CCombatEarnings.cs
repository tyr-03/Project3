/// <summary>
/// 이번 전투에서 번 재화와 전투가 진행 중인지를 전투 흐름 채널에서 받아 기억한다.
/// 사용 방법
///  - CPauseMenu가 만들고 OnEnable에서 Subscribe, OnDisable에서 Unsubscribe를 부른다.
///  - 물질은 적을 잡을 때마다, 코어는 클리어했을 때만 들어온다. 새 전투가 시작되면 둘 다 0으로 돌아간다.
/// </summary>
public class CCombatEarnings
{
    #region 내부 변수
    private readonly CStageFlowEventChannelSO _flowEvents;
    private int _matter;
    private int _core;
    private bool _isCombatRunning;
    #endregion

    #region 프로퍼티
    public int Matter => _matter;       // 복제 물질
    public int Core => _core;           // 복제 코어
    // 결과가 나오면 false
    public bool IsCombatRunning => _isCombatRunning;
    #endregion

    public CCombatEarnings(CStageFlowEventChannelSO flowEvents)
    {
        _flowEvents = flowEvents;
    }

    public void Subscribe()
    {
        _flowEvents.OnStageStarted += HandleStageStarted;
        _flowEvents.OnSessionGoldChanged += HandleSessionGoldChanged;
        _flowEvents.OnStageResult += HandleStageResult;
    }

    public void Unsubscribe()
    {
        _flowEvents.OnStageStarted -= HandleStageStarted;
        _flowEvents.OnSessionGoldChanged -= HandleSessionGoldChanged;
        _flowEvents.OnStageResult -= HandleStageResult;
    }

    // 새 전투가 시작되면 비움
    private void HandleStageStarted(CStageDataSO stage, bool hasNextStage)
    {
        _matter = 0;
        _core = 0;
        _isCombatRunning = true;
    }

    private void HandleSessionGoldChanged(int gold)
    {
        _matter = gold;
    }

    // 코어는 클리어했을 때만 0보다 큰 값이 들어온다
    private void HandleStageResult(StageResultData result)
    {
        _matter = result.EarnedGold;
        _core = result.ClearCoreReward;
        _isCombatRunning = false;
    }
}
