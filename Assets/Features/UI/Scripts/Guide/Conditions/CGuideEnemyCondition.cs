using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 정한 적이 지금 전투에 있는지
/// </summary>
[Serializable]
public class CGuideEnemyCondition : CGuideCondition
{
    #region 인스펙터
    [Tooltip("특정한 적만 볼 때 연결한다. 비우면 모든 적")]
    [SerializeField] private CEnemyDataSO _enemy;
    [Tooltip("켜면 보호막이 있는 적만 본다")]
    [SerializeField] private bool _hasArmor;
    [Tooltip("켜면 화면 안에 보이는 적만 본다")]
    [SerializeField] private bool _onlyVisible;
    [Tooltip("켜면 있을 때, 끄면 없을 때")]
    [SerializeField] private bool _exists = true;
    #endregion

    public override string MenuName => "적 등장";

    public override bool IsMet(CGuideContext context)
    {
        return context.Scene.Combat != null && HasEnemy(context.Scene) == _exists;
    }

    private bool HasEnemy(CGuideSceneLink scene)
    {
        IReadOnlyList<CEnemyController> enemies = scene.Combat.ActiveEnemies;

        for (int i = 0; i < enemies.Count; i++)
        {
            if (enemies[i] != null && enemies[i].IsAlive && IsMatch(enemies[i])
                && (!_onlyVisible || scene.IsEnemyVisible(enemies[i])))
            {
                return true;
            }
        }

        return false;
    }

    private bool IsMatch(CEnemyController enemy)
    {
        if (_enemy != null && enemy.Data != _enemy)
        {
            return false;
        }

        return !_hasArmor || enemy.HasArmor;
    }
}
