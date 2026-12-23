using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// [튜토리얼 전용] 범위 안의 적 위치에 폭격을 연달아 떨어뜨린 뒤, 적들 한가운데에 대폭발을 일으켜 범위 안 모든 적에게 Amount 피해
/// 폭격마다 카메라가 흔들리고 대폭발에서 가장 크게 흔들린다. 도중에 다음 전투가 시작되면 남은 폭격은 취소
/// </summary>
public class CBombardmentEffect : ISkillEffect
{
    public SkillEffectType Type => SkillEffectType.Bombardment;

    public void Execute(SkillCastContext context)
    {
        CBombardmentSkillData data = context.Skill as CBombardmentSkillData;

        if (data == null)
        {
            Debug.LogWarning($"[BombardmentEffect] 스킬 '{context.Skill.Id}'는 CBombardmentSkillData로 만들어야 합니다.");
            return;
        }

        IDamageable target = context.System.FindNearestEnemy(context.Origin, context.Range);

        if (target == null)
        {
            return;
        }

        context.System.StartCoroutine(Bombard(context.System, data, context.Unlock, context.Origin, context.Range, context.Amount, target.Transform.position));
    }

    private static IEnumerator Bombard(CSkillSystem system, CBombardmentSkillData data, StarUnlock unlock, Vector3 origin, float range, float damage, Vector3 point)
    {
        int battleId = system.BattleId;
        List<IDamageable> enemies = new List<IDamageable>();

        for (int i = 0; i < data.strikeCount; i++)
        {
            system.FindEnemies(origin, range, enemies);

            // 적이 남아 있지 않으면 마지막 위치에 계속 떨어뜨림
            if (enemies.Count > 0)
            {
                point = enemies[Random.Range(0, enemies.Count)].Transform.position;
            }

            system.SpawnVfx(unlock, point);
            system.StartCoroutine(Impact(system, battleId, point, data.strikeRadius, damage * data.strikeDamageRatio, data.strikeImpactDelay, data.strikeShake, 0f));

            yield return new WaitForSeconds(data.strikeInterval);

            if (system.BattleId != battleId)
            {
                yield break;
            }
        }

        yield return new WaitForSeconds(data.finalDelay);

        if (system.BattleId != battleId)
        {
            yield break;
        }

        system.FindEnemies(origin, range, enemies);

        if (enemies.Count > 0)
        {
            point = GetCenter(enemies);
        }

        system.SpawnVfx(data.finalVfx, point, data.finalVfxScale);

        yield return Impact(system, battleId, origin, range, damage, data.finalImpactDelay, data.finalShake, data.finalShakeDuration);

        if (system.BattleId == battleId)
        {
            system.SpawnVfx(data.finalImpactVfx, point, data.finalImpactVfxScale);
        }
    }

    /// <summary>
    /// delay 뒤 center 주변 적에게 피해를 주고 카메라를 흔든다.
    /// </summary>
    private static IEnumerator Impact(CSkillSystem system, int battleId, Vector3 center, float radius, float damage, float delay, float shake, float shakeDuration)
    {
        if (delay > 0f)
        {
            yield return new WaitForSeconds(delay);
        }

        if (system.BattleId != battleId)
        {
            yield break;
        }

        system.RequestCameraShake(shake, shakeDuration);

        List<IDamageable> hits = new List<IDamageable>();
        system.FindEnemies(center, radius, hits);

        foreach (IDamageable hit in hits)
        {
            system.DealDamage(hit, damage, EDamageSourceType.ActiveSkill);
        }
    }

    private static Vector3 GetCenter(List<IDamageable> enemies)
    {
        Vector3 sum = Vector3.zero;

        foreach (IDamageable enemy in enemies)
        {
            sum += enemy.Transform.position;
        }

        return sum / enemies.Count;
    }
}
