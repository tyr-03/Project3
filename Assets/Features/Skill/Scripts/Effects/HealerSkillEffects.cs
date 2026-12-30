using UnityEngine;

// [SK] 힐러 스킬 효과. 동료/무기는 체력이 없으므로 모든 대상은 주인공

/// <summary>
/// 주인공 체력을 Amount만큼 회복. 최대 체력을 넘은 양은 context.Overheal에 기록
/// </summary>
public class CHealEffect : ISkillEffect
{
    // 이보다 작은 초과 회복은 소수점 계산 오차로 보고 무시 (넘치지 않았는데 쉴드가 생기는 것 방지)
    private const float MinOverheal = 0.01f;

    public SkillEffectType Type => SkillEffectType.Heal;

    public void Execute(SkillCastContext context)
    {
        var player = context.System.PlayerHealable;

        if (player == null || !player.IsAlive)
        {
            return;
        }

        float amount = context.Amount;
        float healed = player.Heal(amount);

        float overheal = amount - healed;

        if (overheal > MinOverheal)
        {
            context.Overheal += overheal;
        }

        context.System.NotifyPlayerHealed(healed);
        context.System.SpawnVfxOnPlayer(context.Unlock);
    }
}

/// <summary>
/// 주인공의 디버프 제거 (IDebuffable 구현 시). 지울 디버프가 없으면 CSkillSystem.TryGetCastUnlock이 회복으로 바꿔 시전
/// </summary>
public class CDebuffCleanseEffect : ISkillEffect
{
    public SkillEffectType Type => SkillEffectType.DebuffCleanse;

    public void Execute(SkillCastContext context)
    {
        var player = context.System.Player;

        if (player != null && player.TryGetComponent<IDebuffable>(out var debuffable))
        {
            debuffable.CleanseDebuffs();
            context.System.SpawnVfxOnPlayer(context.Unlock);
        }
    }
}

/// <summary>
/// 주인공에게 Amount만큼 쉴드를 Duration 동안 부여
/// </summary>
public class CShieldEffect : ISkillEffect
{
    public SkillEffectType Type => SkillEffectType.Shield;

    public void Execute(SkillCastContext context)
    {
        var status = context.System.PlayerStatus;

        if (status != null)
        {
            status.AddShield(context.Amount, context.Duration);
            context.System.SpawnVfxOnPlayer(context.Unlock);
        }
    }
}

/// <summary>
/// Heal에서 넘친 회복량을 쉴드로 전환. 성급 수치는 전환 비율 (0이면 100%)
/// </summary>
public class CConvertMaxHealToShieldEffect : ISkillEffect
{
    public SkillEffectType Type => SkillEffectType.ConvertMaxHealToShield;

    public void Execute(SkillCastContext context)
    {
        var status = context.System.PlayerStatus;

        if (status == null)
        {
            return;
        }

        // 같이 실행된 회복의 이펙트를 생략하므로, 넘친 회복량이 없어도 이펙트는 항상 재생
        context.System.SpawnVfxOnPlayer(context.Unlock);

        if (context.Overheal <= 0f)
        {
            return;
        }

        float ratio = context.Unlock.value > 0f ? context.Unlock.value : 1f;
        status.AddShield(context.Overheal * ratio, context.Duration);
        context.Overheal = 0f;
    }
}

/// <summary>
/// 주인공이 쓰러지면 1회 자동 부활. 성급 수치는 부활 횟수 (0이면 1회, 쌓이지 않음). 이펙트는 부활 발동 시 재생
/// </summary>
public class CReviveEffect : ISkillEffect
{
    public SkillEffectType Type => SkillEffectType.Revive;

    public void Execute(SkillCastContext context)
    {
        var status = context.System.PlayerStatus;

        if (status == null)
        {
            return;
        }

        int charges = Mathf.Max(1, Mathf.RoundToInt(context.Unlock.value));
        status.GrantRevive(charges);
        context.System.SetReviveVfx(context.Unlock);   // 이펙트는 부활이 실제로 발동할 때 재생
    }
}
