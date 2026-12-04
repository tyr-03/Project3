using UnityEngine;

/// <summary>
/// 동료 / 장비 / 스킬의 레벨·성급별 최종 수치 계산 (CM-01, CP-04)
/// 데이터(SO)와 강화 상태(UpgradeState)만 받아 값을 돌려주는 순수 계산 클래스. 상태는 바꾸지 않는다.
/// 성장 수치는 CUpgradeTableData(statGrowthPerLevel, starStatMultipliers)와 CCompanionData.skillGrowthRate에서 가져온다.
/// </summary>
public static class CStatCalculator
{
    #region 커스텀 (public) - 동료 / 장비 스탯
    /// <summary>
    /// 강화 대상(동료/장비)의 최종 스탯
    /// 공격력만 성장: attack = baseStat.attack x (1 + statGrowthPerLevel x (level-1)) x 성급 배율
    /// 나머지 스탯(치명타, 공격 속도 등)은 baseStat 그대로. 동료/무기는 체력 스탯을 쓰지 않는다.
    /// 강화 테이블이 없으면 baseStat 그대로 반환
    /// </summary>
    public static StatBlock GetStat(StatBlock baseStat, CUpgradeTableData table, int level, int star)
    {
        if (table == null)
        {
            return baseStat;
        }

        StatBlock result = baseStat;
        result.attack = GetAttack(baseStat.attack, table, level, star);

        return result;
    }

    /// <summary>
    /// 레벨·성급이 반영된 공격력
    /// </summary>
    public static float GetAttack(float baseAttack, CUpgradeTableData table, int level, int star)
    {
        if (table == null)
        {
            return baseAttack;
        }

        return baseAttack * table.GetLevelMultiplier(level) * table.GetStarMultiplier(star);
    }

    public static StatBlock GetCompanionStat(CCompanionData data, int level, int star)
    {
        if (data == null)
        {
            return default(StatBlock);
        }

        return GetStat(data.baseStat, data.upgradeTable, level, star);
    }

    public static StatBlock GetCompanionStat(CCompanionData data, UpgradeState state)
    {
        if (state == null)
        {
            return GetCompanionStat(data, 1, data != null ? data.StartStar : 1);
        }

        return GetCompanionStat(data, state.level, state.star);
    }

    /// <summary>
    /// 보유 동료의 최종 스탯 (정적 데이터는 CGameDatabase에서 조회)
    /// </summary>
    public static StatBlock GetCompanionStat(OwnedCompanion owned)
    {
        if (owned == null || CGameDatabase.Instance == null)
        {
            return default(StatBlock);
        }

        return GetCompanionStat(CGameDatabase.Instance.GetCompanion(owned.companionId), owned.upgrade);
    }

    public static StatBlock GetEquipmentStat(CEquipmentData data, int level, int star)
    {
        if (data == null)
        {
            return default(StatBlock);
        }

        return GetStat(data.baseStat, data.upgradeTable, level, star);
    }

    public static StatBlock GetEquipmentStat(CEquipmentData data, UpgradeState state)
    {
        if (state == null)
        {
            return GetEquipmentStat(data, 1, data != null ? data.StartStar : 1);
        }

        return GetEquipmentStat(data, state.level, state.star);
    }
    #endregion

    #region 커스텀 (public) - 스킬
    /// <summary>
    /// 스킬 효과 수치 (회복량/데미지 등)
    /// = skill.value x (1 + skillGrowthRate x (level-1))
    /// 성급 보상은 CSkillData.starUnlocks(해금 효과)로 따로 반영한다.
    /// </summary>
    public static float GetSkillValue(CSkillData skill, float skillGrowthRate, int level)
    {
        if (skill == null)
        {
            return 0f;
        }

        return skill.value * GetSkillMultiplier(skillGrowthRate, level);
    }

    public static float GetSkillValue(CCompanionData owner, int level)
    {
        if (owner == null)
        {
            return 0f;
        }

        return GetSkillValue(owner.skill, owner.skillGrowthRate, level);
    }

    /// <summary>
    /// 보유 동료의 스킬 효과 수치 (정적 데이터는 CGameDatabase에서 조회)
    /// </summary>
    public static float GetSkillValue(OwnedCompanion owned)
    {
        if (owned == null || CGameDatabase.Instance == null)
        {
            return 0f;
        }

        return GetSkillValue(CGameDatabase.Instance.GetCompanion(owned.companionId), owned.Level);
    }

    /// <summary>
    /// 레벨에 따른 스킬 배율. 레벨 1 = 1.0
    /// </summary>
    public static float GetSkillMultiplier(float skillGrowthRate, int level)
    {
        return 1f + skillGrowthRate * Mathf.Max(0, level - 1);
    }
    #endregion

    #region 커스텀 (public) - StatBlock 연산
    /// <summary>
    /// 두 스탯을 더한다. (주인공 강화 스탯 + 장비 스탯 합산 등)
    /// </summary>
    public static StatBlock Add(StatBlock a, StatBlock b)
    {
        return new StatBlock
        {
            hp = a.hp + b.hp,
            hpRegen = a.hpRegen + b.hpRegen,
            attack = a.attack + b.attack,
            attackSpeed = a.attackSpeed + b.attackSpeed,
            penetration = a.penetration + b.penetration,
            critChance = a.critChance + b.critChance,
            critDamage = a.critDamage + b.critDamage,
            defense = a.defense + b.defense,
            defensePennetration = a.defensePennetration + b.defensePennetration
        };
    }



    /// <summary>
    /// 주인공 강화 스탯 한 종류를 StatBlock에 더한다. (CStatUpgradeData 수치 합산용)
    /// </summary>
    public static StatBlock AddStat(StatBlock s, StatType type, float value)
    {
        switch (type)
        {
            case StatType.Hp:
                s.hp += value;
                break;

            case StatType.HpRegen:
                s.hpRegen += value;
                break;

            case StatType.Attack:
                s.attack += value;
                break;

            case StatType.AttackSpeed:
                s.attackSpeed += value;
                break;

            case StatType.Penetration:
                s.penetration += value;
                break;

            case StatType.CritChance:
                s.critChance += value;
                break;

            case StatType.CritDamage:
                s.critDamage += value;
                break;
        }

        return s;
    }
    #endregion
}
