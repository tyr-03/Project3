using System;

/// <summary>
/// 이번 전투에서 적의 보호막이 깨진 적이 있는지
/// </summary>
[Serializable]
public class CGuideArmorBreakCondition : CGuideCondition
{
    public override string MenuName => "보호막이 깨짐";

    public override bool IsMet(CGuideContext context)
    {
        return context.Scene.IsArmorBroken;
    }
}
