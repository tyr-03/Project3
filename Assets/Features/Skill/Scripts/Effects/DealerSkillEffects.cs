using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// [SK] 딜러 스킬 효과. 모든 피해는 CSkillSystem.DealDamage → CDamagePipeline으로 처리
// 화살 / 화염구 / 바람 장판 / 번개의 첫 대상은 CSkillSystem.FindSkillTarget으로 고름 (클릭으로 지정한 적이 사거리 안에 있으면 그 적, 없으면 가장 가까운 적)

/// <summary>
/// 범위 안의 가장 가까운 적 위치에 화살 이펙트를 생성하고, ArrowImpactDelay 뒤 그 적에게 Amount 단일 피해
/// 그 사이 대상이 죽으면 화살이 떨어진 곳에서 가장 가까운 다른 적이 대신 맞고, 이펙트도 그 적 위치로 옮김 (스킬 사거리 안에 남은 적이 없으면 피해 없음)
/// </summary>
public class CArrowEffect : ISkillEffect
{
    public SkillEffectType Type => SkillEffectType.Arrow;

    public void Execute(SkillCastContext context)
    {
        CSkillSystem system = context.System;
        IDamageable target = system.FindSkillTarget(context.Origin, context.Range);

        if (target == null)
        {
            return;
        }

        Vector3 point = target.Transform.position;
        GameObject vfx = system.SpawnVfx(context.Unlock, point);
        system.StartCoroutine(Hit(system, target, vfx, point, context.Range, context.Amount));
    }

    private static IEnumerator Hit(CSkillSystem system, IDamageable target, GameObject vfx, Vector3 point, float range, float damage)
    {
        int battleId = system.BattleId;
        float impactTime = Time.time + system.ArrowImpactDelay;

        // 떨어지는 동안 대상이 죽으면 바로 다음 대상을 정하고, 이펙트도 그 적에게 옮김
        while (true)
        {
            // 그 사이 다음 전투가 시작됐으면 새 적을 맞히지 않음
            if (system.BattleId != battleId)
            {
                yield break;
            }

            if (!CSkillSystem.IsValid(target))
            {
                target = system.FindSkillTarget(point, range);

                if (target != null)
                {
                    system.MoveVfx(vfx, target.Transform.position);
                }
            }

            if (Time.time >= impactTime)
            {
                break;
            }

            yield return null;
        }

        system.DealDamage(target, damage, EDamageSourceType.ActiveSkill);
    }
}

/// <summary>
/// 범위 안의 가장 가까운 적 위치에 화염구(운석) 이펙트를 생성하고, FireballImpactDelay 뒤 그 지점 주변에 Amount 폭발 피해
/// 그 사이 대상이 죽어 폭발 범위에 적이 없으면, 가장 가까운 다른 적을 중심으로 폭발하고, 이펙트도 그 위치로 옮김 (스킬 사거리 안에 남은 적이 없으면 피해 없음)
/// </summary>
public class CFireballEffect : ISkillEffect
{
    public SkillEffectType Type => SkillEffectType.Fireball;

    public void Execute(SkillCastContext context)
    {
        CSkillSystem system = context.System;
        IDamageable target = system.FindSkillTarget(context.Origin, context.Range);

        if (target == null)
        {
            return;
        }

        Vector3 point = target.Transform.position;
        GameObject vfx = system.SpawnVfx(context.Unlock, point);
        system.StartCoroutine(Explode(system, target, vfx, point, context.Range, context.Amount));
    }

    private static IEnumerator Explode(CSkillSystem system, IDamageable target, GameObject vfx, Vector3 point, float range, float damage)
    {
        int battleId = system.BattleId;
        float impactTime = Time.time + system.FireballImpactDelay;
        Vector3 center = point;
        List<IDamageable> hits = new List<IDamageable>();

        // 떨어지는 동안 대상이 죽고 폭발 범위에 적이 없으면, 바로 가장 가까운 다른 적을 중심으로 바꾸고 이펙트도 옮김
        while (true)
        {
            // 그 사이 다음 전투가 시작됐으면 새 적을 맞히지 않음
            if (system.BattleId != battleId)
            {
                yield break;
            }

            bool isImpact = Time.time >= impactTime;

            if (isImpact || !CSkillSystem.IsValid(target))
            {
                system.FindEnemies(center, system.FireballExplosionRadius, hits);

                if (hits.Count == 0)
                {
                    IDamageable next = system.FindSkillTarget(point, range);

                    if (next != null)
                    {
                        target = next;
                        center = next.Transform.position;
                        system.MoveVfx(vfx, center);
                        system.FindEnemies(center, system.FireballExplosionRadius, hits);
                    }
                }
            }

            if (isImpact)
            {
                break;
            }

            yield return null;
        }

        foreach (IDamageable h in hits)
        {
            system.DealDamage(h, damage, EDamageSourceType.ActiveSkill);
        }
    }
}

/// <summary>
/// 사거리 안의 적 위치에 Duration 동안 바람 장판을 깔고, 틱마다 WindFieldRadius 안의 모든 적에게 Amount 지속 피해(AreaDot)
/// 장판은 깔린 자리에 고정되며, 사거리 안에 적이 없으면 깔지 않음. 도중에 다음 전투가 시작되면 피해를 멈추고 이펙트도 사라지게 함
/// </summary>
public class CWindFieldEffect : ISkillEffect
{
    public SkillEffectType Type => SkillEffectType.WindField;

    public void Execute(SkillCastContext context)
    {
        CSkillSystem system = context.System;
        IDamageable target = system.FindSkillTarget(context.Origin, context.Range);

        if (target == null)
        {
            return;
        }

        Vector3 center = target.Transform.position;
        GameObject vfx = system.SpawnVfx(context.Unlock, center, Mathf.Max(context.Duration, system.VfxLifetime));
        system.StartCoroutine(Field(system, vfx, center, system.WindFieldRadius, context.Duration, context.Amount));
    }

    private static IEnumerator Field(CSkillSystem system, GameObject vfx, Vector3 center, float radius, float duration, float tickDamage)
    {
        int battleId = system.BattleId;
        List<IDamageable> targets = new List<IDamageable>();
        float interval = Mathf.Max(0.1f, system.WindFieldTickInterval);
        float endTime = Time.time + duration;
        WaitForSeconds wait = new WaitForSeconds(interval);

        while (Time.time < endTime)
        {
            // 그 사이 다음 전투가 시작됐으면 새 적에게 피해를 주지 않음
            if (system.BattleId != battleId)
            {
                system.StopVfx(vfx);
                yield break;
            }

            system.FindEnemies(center, radius, targets);

            foreach (IDamageable t in targets)
            {
                system.DealDamage(t, tickDamage, EDamageSourceType.AreaDot);
            }

            yield return wait;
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

        IDamageable current = system.FindSkillTarget(context.Origin, context.Range);

        while (current != null && _hit.Count < chains)
        {
            _hit.Add(current);
            Vector3 from = current.Transform.position;
            system.SpawnVfx(context.Unlock, from);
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
        context.System.SpawnVfxOnPlayer(context.Unlock);
    }
}
