using System.Collections.Generic;
using UnityEngine;

// [SK] 에스퍼 스킬 효과. 범위는 주인공 위치 기준

/// <summary>
/// 범위 안의 적을 바깥으로 밀어냄. 수치는 밀어내는 힘 (0이면 기본값)
/// </summary>
public class CKnockbackEffect : ISkillEffect
{
    private readonly List<IDamageable> _targets = new List<IDamageable>();

    public SkillEffectType Type => SkillEffectType.Knockback;

    public void Execute(SkillCastContext context)
    {
        var system = context.System;
        float force = context.RawValue > 0f ? context.Amount : system.DefaultForce;

        system.SpawnVfx(context.Unlock, context.Origin);
        system.FindEnemies(context.Origin, context.Range, _targets);

        foreach (var t in _targets)
        {
            system.Push(t, t.Transform.position - context.Origin, force);
        }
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

        system.SpawnVfx(context.Unlock, context.Origin);
        system.FindEnemies(context.Origin, context.Range, _targets);

        foreach (var t in _targets)
        {
            system.Slow(t, ratio, context.Duration);
        }
    }
}

/// <summary>
/// 범위 안의 적을 Duration 동안 스턴. 이펙트는 가장 가까운 적 MaxStunVfxCount명에게만 표시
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

        // 이펙트는 가장 가까운 적 MaxStunVfxCount명에게만 (적이 많을 때 과부하 / 번잡함 방지)
        Vector3 origin = context.Origin;
        _targets.Sort((a, b) => (a.Transform.position - origin).sqrMagnitude.CompareTo((b.Transform.position - origin).sqrMagnitude));

        int count = Mathf.Min(system.MaxStunVfxCount, _targets.Count);

        for (int i = 0; i < count; i++)
        {
            system.SpawnVfx(context.Unlock, _targets[i].Transform.position);
        }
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
