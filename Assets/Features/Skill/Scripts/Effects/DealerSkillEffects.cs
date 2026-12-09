using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// [SK] 딜러 스킬 효과. 모든 피해는 CSkillSystem.DealDamage → CDamagePipeline으로 처리

/// <summary>
/// 범위 안의 모든 적에게 Amount 즉시 피해
/// </summary>
public class CDamageEffect : ISkillEffect
{
    private readonly List<IDamageable> _targets = new List<IDamageable>();

    public SkillEffectType Type => SkillEffectType.Damage;

    public void Execute(SkillCastContext context)
    {
        var system = context.System;
        system.FindEnemies(context.Origin, context.Range, _targets);

        foreach (var t in _targets)
        {
            system.DealDamage(t, context.Amount, EDamageSourceType.ActiveSkill);
        }
    }
}

/// <summary>
/// 범위 안의 가장 가까운 적에게 화염구를 날리고, 착탄 지점 주변에 Amount 폭발 피해
/// </summary>
public class CFireballEffect : ISkillEffect
{
    public SkillEffectType Type => SkillEffectType.Fireball;

    public void Execute(SkillCastContext context)
    {
        var system = context.System;
        var target = system.FindNearestEnemy(context.Origin, context.Range);

        if (target == null)
        {
            return;
        }

        system.StartCoroutine(Fly(system, context.Origin + Vector3.up, target, context.Amount));
    }

    private static IEnumerator Fly(CSkillSystem system, Vector3 position, IDamageable target, float damage)
    {
        GameObject vfx = system.fireballVfx != null ? Object.Instantiate(system.fireballVfx, position, Quaternion.identity) : null;
        Vector3 destination = target.Transform.position;

        while (true)
        {
            // 대상이 살아 있으면 따라가고, 죽으면 마지막 위치로 날아감
            if (CSkillSystem.IsValid(target))
            {
                destination = target.Transform.position;
            }

            position = Vector3.MoveTowards(position, destination, system.FireballSpeed * Time.deltaTime);

            if (vfx != null)
            {
                vfx.transform.position = position;
            }

            if ((position - destination).sqrMagnitude < 0.04f)
            {
                break;
            }

            yield return null;
        }

        if (vfx != null)
        {
            Object.Destroy(vfx);
        }

        var hits = new List<IDamageable>();
        system.FindEnemies(destination, system.FireballExplosionRadius, hits);

        foreach (var h in hits)
        {
            system.DealDamage(h, damage, EDamageSourceType.ActiveSkill);
        }
    }
}

/// <summary>
/// 시전 위치에 Duration 동안 바람 장판을 깔고, 틱마다 Amount 지속 피해(AreaDot)
/// </summary>
public class CWindFieldEffect : ISkillEffect
{
    public SkillEffectType Type => SkillEffectType.WindField;

    public void Execute(SkillCastContext context)
    {
        var system = context.System;
        system.StartCoroutine(Field(system, context.Origin, context.Range, context.Duration, context.Amount));
    }

    private static IEnumerator Field(CSkillSystem system, Vector3 center, float radius, float duration, float tickDamage)
    {
        GameObject vfx = system.windFieldVfx != null ? Object.Instantiate(system.windFieldVfx, center, Quaternion.identity) : null;

        var targets = new List<IDamageable>();
        float interval = Mathf.Max(0.1f, system.WindFieldTickInterval);
        float endTime = Time.time + duration;
        var wait = new WaitForSeconds(interval);

        while (Time.time < endTime)
        {
            system.FindEnemies(center, radius, targets);

            foreach (var t in targets)
            {
                system.DealDamage(t, tickDamage, EDamageSourceType.AreaDot);
            }

            yield return wait;
        }

        if (vfx != null)
        {
            Object.Destroy(vfx);
        }
    }
}

/// <summary>
/// 가장 가까운 적부터 연쇄 번개. 성급 수치는 연쇄 횟수 (0이면 기본값), 피해량은 스킬 기본 수치 × 성장 배율
/// </summary>
public class CLightningEffect : ISkillEffect
{
    private readonly List<IDamageable> _hit = new List<IDamageable>();

    public SkillEffectType Type => SkillEffectType.Lightning;

    public void Execute(SkillCastContext context)
    {
        var system = context.System;
        int chains = context.Unlock.value > 0f ? Mathf.RoundToInt(context.Unlock.value) : system.DefaultLightningChains;
        float damage = context.Skill.value * context.GrowthMultiplier;

        _hit.Clear();

        var current = system.FindNearestEnemy(context.Origin, context.Range);

        while (current != null && _hit.Count < chains)
        {
            _hit.Add(current);
            Vector3 from = current.Transform.position;
            system.DealDamage(current, damage, EDamageSourceType.ActiveSkill);
            current = system.FindNearestEnemy(from, system.LightningChainRange, _hit);
        }
    }
}

/// <summary>
/// Duration 동안 스킬 피해 증가. 수치는 비율 (0.2 = +20%), 성장 배율 미적용
/// 같은 시전의 피해에도 적용되도록 CSkillSystem.Cast에서 가장 먼저 실행
/// </summary>
public class CSkillPowerUpEffect : ISkillEffect
{
    public SkillEffectType Type => SkillEffectType.SkillPowerUp;

    public void Execute(SkillCastContext context)
    {
        context.System.Buffs.Apply(SkillEffectType.SkillPowerUp, context.RawValue, context.Duration);
    }
}
