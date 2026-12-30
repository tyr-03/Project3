using System;

/// <summary>
/// 우선 타겟을 지정해 두었는지
/// </summary>
[Serializable]
public class CGuidePriorityCondition : CGuideCondition
{
    public override string MenuName => "우선 타겟 지정";

    public override bool IsMet(CGuideContext context)
    {
        CCombatManager combat = context.Scene.Combat;
        return combat != null && combat.HasPriorityTarget;
    }
}
