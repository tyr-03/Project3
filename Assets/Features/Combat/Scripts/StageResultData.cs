using System;

public enum EStageResultType
{
    Clear,
    Fail,
    Retreat
}

[Serializable]
public struct StageResultData
{
    public EStageResultType ResultType;
    public int FloorIndex;
    public int EarnedGold;         // 복제물질 (클리어 / 실패 / 캠프 복귀)
    public int ClearCoreReward;    // 복제코어 (클리어 시)
    public int ClearTicketReward;  // 갸챠권 (클리어 시)
    public string UnlockFeatureId; // 최초 클리어 해금 키 (클리어 시)

    public bool IsCleared => ResultType == EStageResultType.Clear;
}