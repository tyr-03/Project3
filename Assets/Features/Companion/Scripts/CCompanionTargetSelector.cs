using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 동료의 대상 우선순위(ETargetPriority)에 맞는 적을 고른다. (동료 사격에서 사용)
///  - 클릭으로 지정한 적(CCombatManager.PriorityTarget)이 사거리 안에 있으면 아래 설정보다 우선 (일점사)
///  - 가까운 적 / 먼 적: 사거리 안에서 발사 지점과의 거리 기준
///  - 강한 적 / 약한 적: 최대 체력 기준 (적의 현재 체력은 공개돼 있지 않아 최대 체력으로 판단), 같으면 가까운 적
///  - 사거리 안에 적이 없으면 null
/// </summary>
public static class CCompanionTargetSelector
{
    #region 커스텀 (public)
    public static IDamageable Select(CCombatManager combatManager, Vector3 origin, float maxRange, ETargetPriority priority)
    {
        if (combatManager == null)
        {
            return null;
        }

        float maxSqrRange = maxRange * maxRange;

        // 클릭으로 지정한 적이 살아 있고 사거리 안이면 우선순위 설정보다 먼저 노린다 (일점사)
        // GetCombatTarget은 지정한 적이 없을 때 최근접 적을 돌려줘 우선순위 설정이 무시되므로 PriorityTarget을 직접 확인
        if (combatManager.HasPriorityTarget)
        {
            CEnemyController priorityTarget = combatManager.PriorityTarget;

            if ((priorityTarget.Transform.position - origin).sqrMagnitude <= maxSqrRange)
            {
                return priorityTarget;
            }
        }

        IReadOnlyList<CEnemyController> enemies = combatManager.ActiveEnemies;

        if (enemies == null)
        {
            return null;
        }

        CEnemyController best = null;
        float bestSqrDistance = 0f;
        float bestHp = 0f;

        for (int i = 0; i < enemies.Count; i++)
        {
            CEnemyController enemy = enemies[i];

            if (enemy == null || !enemy.IsAlive)
            {
                continue;
            }

            float sqrDistance = (enemy.Transform.position - origin).sqrMagnitude;

            if (sqrDistance > maxSqrRange)
            {
                continue;
            }

            float hp = enemy.RuntimeStat.MaxHp;

            if (best == null || IsBetter(priority, sqrDistance, hp, bestSqrDistance, bestHp))
            {
                best = enemy;
                bestSqrDistance = sqrDistance;
                bestHp = hp;
            }
        }

        return best;
    }
    #endregion

    #region 커스텀 (private)
    private static bool IsBetter(ETargetPriority priority, float sqrDistance, float hp, float bestSqrDistance, float bestHp)
    {
        switch (priority)
        {
            case ETargetPriority.Far:
                return sqrDistance > bestSqrDistance;

            case ETargetPriority.Strong:
                return hp > bestHp || (Mathf.Approximately(hp, bestHp) && sqrDistance < bestSqrDistance);

            case ETargetPriority.Weak:
                return hp < bestHp || (Mathf.Approximately(hp, bestHp) && sqrDistance < bestSqrDistance);

            default:
                return sqrDistance < bestSqrDistance;
        }
    }
    #endregion
}
