using UnityEngine;

/// <summary>
/// 대형 좀비 아머 유지 및 아머 파괴 그로기 상태 따라 최종 피격 데미지 보정하는 파이프라인
/// </summary>
public class CEnemyArmorDamageModifier : IDamageModifier
{
    public int Priority => 200;

    public void Modify(ref DamageContext context)
    {
        if (context.SourceType == EDamageSourceType.EnemyAttack)
        {
            return;
        }

        if (context.Target is not CEnemyController enemy)
        {
            return;
        }

        if (enemy.HasArmor)
        {
            context.FinalDamage *= (1.0f - enemy.ArmorDamageReduction);
        }
        else if (enemy.IsArmorBroken)
        {
            context.FinalDamage *= enemy.BreakDamageMultiplier;
        }
    }
}
