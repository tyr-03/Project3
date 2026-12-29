using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// [SK] 에스퍼 스킬 효과. 범위는 주인공 위치 기준
// 밀치기 / 중력 / 스턴의 이펙트는 주인공이 아니라 맞은 적 위치에 표시 (가장 가까운 적부터 CSkillSystem.MaxEnemyVfxCount명)

/// <summary>
/// 맞은 적에게 이펙트를 표시하는 공통 처리
/// </summary>
public static class CEsperEnemyVfx
{
    /// <summary>
    /// origin에서 가까운 순으로 정렬. 밀치기처럼 적이 움직이는 효과는 적용하기 전에 호출
    /// </summary>
    public static void SortByDistance(List<IDamageable> targets, Vector3 origin)
    {
        targets.Sort((IDamageable a, IDamageable b) =>
            (a.Transform.position - origin).sqrMagnitude.CompareTo((b.Transform.position - origin).sqrMagnitude));
    }

    /// <summary>
    /// 앞에서부터 MaxEnemyVfxCount명의 현재 위치에 이펙트 생성 (적이 많을 때 과부하 / 번잡함 방지)
    /// followDuration이 0보다 크면 그 시간 동안 적을 따라다님. stopAfterFollow가 켜져 있으면 시간이 끝나거나 적이 죽을 때 사라지고, 꺼져 있으면 그 자리에서 끝까지 재생
    /// </summary>
    public static void Spawn(SkillCastContext context, List<IDamageable> targets, float followDuration = 0f, bool stopAfterFollow = true)
    {
        CSkillSystem system = context.System;
        int count = Mathf.Min(system.MaxEnemyVfxCount, targets.Count);

        for (int i = 0; i < count; i++)
        {
            GameObject vfx = system.SpawnVfx(context.Unlock, targets[i].Transform.position, Mathf.Max(followDuration, system.VfxLifetime));

            if (vfx != null && followDuration > 0f)
            {
                system.StartCoroutine(Follow(system, vfx, targets[i], followDuration, stopAfterFollow));
            }
        }
    }

    private static IEnumerator Follow(CSkillSystem system, GameObject vfx, IDamageable target, float duration, bool stopAfterFollow)
    {
        int battleId = system.BattleId;
        float endTime = Time.time + duration;

        while (vfx != null && Time.time < endTime && system.BattleId == battleId && CSkillSystem.IsValid(target))
        {
            system.MoveVfx(vfx, target.Transform.position);
            yield return null;
        }

        // 다음 전투가 시작됐으면 항상 정리
        if (stopAfterFollow || system.BattleId != battleId)
        {
            system.StopVfx(vfx);
        }
    }
}

/// <summary>
/// 범위 안의 적을 스폰 위치 쪽(뒤)으로 밀어냄. 수치는 밀어내는 거리 (0이면 기본값). 레벨 / 성급에 따라 늘어나지 않도록 성장 배율은 적용하지 않음
/// 적은 스폰 위치보다 뒤로 밀려나지 않음 (CSkillSystem.Push에서 제한). 아머가 남아 있는 적은 밀려나지 않고 이펙트도 표시하지 않음
/// </summary>
public class CKnockbackEffect : ISkillEffect
{
    private readonly List<IDamageable> _targets = new List<IDamageable>();

    public SkillEffectType Type => SkillEffectType.Knockback;

    /// <summary>
    /// 밀쳐낼 수 있는 적인지 (아머가 남아 있으면 false). 자동 시전 조건(CCompanionAutoCaster)도 함께 사용
    /// </summary>
    public static bool CanPush(IDamageable target)
    {
        return !(target is CEnemyController enemy && enemy.HasArmor);
    }

    public void Execute(SkillCastContext context)
    {
        var system = context.System;
        float force = context.RawValue > 0f ? context.RawValue : system.DefaultForce;

        system.FindEnemies(context.Origin, context.Range, _targets);
        _targets.RemoveAll((IDamageable target) => !CanPush(target));
        CEsperEnemyVfx.SortByDistance(_targets, context.Origin);

        foreach (var t in _targets)
        {
            system.Push(t, system.GetKnockbackDirection(t.Transform.position), force);
        }

        // 밀려나는 동안 적을 따라가고, 멈춘 자리에서 끝까지 재생
        CEsperEnemyVfx.Spawn(context, _targets, system.KnockbackDuration, false);
    }
}

/// <summary>
/// 중력: 범위 안의 적 이동속도를 Duration 동안 감소
/// 수치는 감소 비율 (0.4 = 40% 감소, 0이면 기본값). 비율이라 성장 배율은 적용하지 않음
/// </summary>
public class CGravityEffect : ISkillEffect
{
    private const float MaxSlowRatio = 0.9f;

    private readonly List<IDamageable> _targets = new List<IDamageable>();

    public SkillEffectType Type => SkillEffectType.Gravity;

    public void Execute(SkillCastContext context)
    {
        var system = context.System;
        float ratio = context.Unlock.value > 0f ? context.Unlock.value : system.DefaultSlowRatio;
        ratio = Mathf.Clamp(ratio, 0f, MaxSlowRatio);

        system.FindEnemies(context.Origin, context.Range, _targets);
        CEsperEnemyVfx.SortByDistance(_targets, context.Origin);

        foreach (var t in _targets)
        {
            system.Slow(t, ratio, context.Duration);
        }

        // 느려진 동안 적을 따라다님
        CEsperEnemyVfx.Spawn(context, _targets, context.Duration);
    }
}

/// <summary>
/// 범위 안의 적을 Duration 동안 스턴. 이펙트는 가장 가까운 적 MaxEnemyVfxCount명에게만 표시
/// </summary>
public class CStunEffect : ISkillEffect
{
    private readonly List<IDamageable> _targets = new List<IDamageable>();

    public SkillEffectType Type => SkillEffectType.Stun;

    public void Execute(SkillCastContext context)
    {
        var system = context.System;
        system.FindEnemies(context.Origin, context.Range, _targets);

        foreach (var t in _targets)
        {
            system.Stun(t, context.Duration);
        }

        CEsperEnemyVfx.SortByDistance(_targets, context.Origin);
        CEsperEnemyVfx.Spawn(context, _targets);
    }
}

/// <summary>
/// 주인공 Duration 동안 무적
/// </summary>
public class CInvincibleEffect : ISkillEffect
{
    public SkillEffectType Type => SkillEffectType.Invincible;

    public void Execute(SkillCastContext context)
    {
        var status = context.System.PlayerStatus;

        if (status != null)
        {
            status.SetInvincible(context.Duration);
            context.System.SpawnVfxOnPlayer(context.Unlock);
        }
    }
}
