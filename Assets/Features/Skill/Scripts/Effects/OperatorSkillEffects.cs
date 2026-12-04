// [SK] 오퍼레이터 스킬 효과: 시간제 배율 버프

/// <summary>
/// GoldGainUp / DropRateUp / AttackUp 공용. Duration 동안 Amount 비율만큼 증가 (0.2 = +20%)
/// AttackUp은 CSkillBuffDamageModifier가 파이프라인에서 반영하고,
/// 골드/드롭은 각 담당이 CSkillSystem.Instance.Buffs.GetMultiplier(...)로 조회
/// </summary>
public class CBuffEffect : ISkillEffect
{
    private readonly SkillEffectType _type;

    public CBuffEffect(SkillEffectType type)
    {
        _type = type;
    }

    public SkillEffectType Type => _type;

    public void Execute(SkillCastContext context)
    {
        context.System.Buffs.Apply(_type, context.Amount, context.Duration);
    }
}
