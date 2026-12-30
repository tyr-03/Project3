using System;

/// <summary>
/// 방금 전투에서 이겼는지. 시작 조건에 넣으면 승리 창 대신 안내가 나온다.
/// </summary>
[Serializable]
public class CGuideWinCondition : CGuideCondition
{
    public override string MenuName => "전투 승리";

    public override bool IsMet(CGuideContext context)
    {
        return context.Scene.HasWon;
    }
}
