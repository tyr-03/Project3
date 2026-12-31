using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 스킬 수치 한 줄 (이름, 지금 값, 다음 레벨 값). 오르지 않는 값은 next가 now와 같다.
/// </summary>
public struct SkillInfoRow
{
    public string name;
    public string now;
    public string next;
}

#region 상세 설명
/*
성급 하나에 열리는 스킬을 화면에 보일 값으로 바꾼다. 스킬 변경 줄과 스킬 상세정보 창이 같이 쓴다.

[수치]
- 기본 계산은 팀원 CSkillValuePreview에 맡긴다. 전투와 같은 규칙이다.
- CSkillValuePreview는 넘긴 성급의 배율로 계산하지만, 전투는 동료의 지금 성급 배율을 쓴다.
  그래서 배율이 붙는 값(Amount)은 지금 성급의 배율로 바꿔 준다. 잠긴 스킬은 열리는 성급의 배율로 보여 준다.
- 스킬 피해 증가 패시브가 열려 있으면 피해에 더한다. 다른 동료의 효과는 넣지 않는다.
- 초과 힐량 쉴드 전환은 비율 대신 회복량을 보여 준다.
- 지속 시간은 실제로 쓰는 효과에만 붙인다.
- 설명은 스킬 데이터의 글을 그대로 쓴다. 비어 있으면 빈 줄이다.
*/
#endregion
/// <summary>
/// 성급 하나에 열리는 스킬의 표시 값
/// 사용 방법
///  - CSkillInfo.Build(보유 동료, 동료 데이터, 성급)로 만든다. 그 성급에 등록된 효과가 없으면 null
/// </summary>
public class CSkillInfo
{
    #region 상수
    private const string HealName = "회복량";
    private const string DamageName = "피해량";
    private const string DurationName = "지속 시간";
    #endregion

    #region 필드
    public int star;
    public string name;
    public string description;
    public CompanionType companionType;     // 아이콘을 고를 때 쓴다 (CUIArtData.GetSkillIcon)
    public StarUnlock unlock;
    public bool isPassive;
    public ESkillState state;
    public readonly List<SkillInfoRow> rows = new List<SkillInfoRow>();
    #endregion

    #region 프로퍼티
    // 다음 레벨에 오르는 값이 있는지
    public bool IsGrowing
    {
        get
        {
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].now != rows[i].next)
                {
                    return true;
                }
            }

            return false;
        }
    }
    #endregion

    public static CSkillInfo Build(OwnedCompanion owned, CCompanionData data, int star)
    {
        StarUnlock unlock;

        if (!TryFindUnlock(data.skill, star, out unlock))
        {
            return null;
        }

        CSkillInfo info = new CSkillInfo();
        info.star = star;
        info.name = CSkillValuePreview.GetEffectName(unlock.effect);
        info.description = unlock.description;
        info.companionType = data.type;
        info.unlock = unlock;
        info.isPassive = data.skill.isPassive || unlock.isPassive;
        info.state = GetState(owned, data.skill, unlock, info.isPassive);
        info.AddRows(owned, data, unlock);
        return info;
    }

    private static bool TryFindUnlock(CSkillData skill, int star, out StarUnlock unlock)
    {
        for (int i = 0; i < skill.starUnlocks.Count; i++)
        {
            if (skill.starUnlocks[i].star == star)
            {
                unlock = skill.starUnlocks[i];
                return true;
            }
        }

        unlock = default;
        return false;
    }

    private static ESkillState GetState(OwnedCompanion owned, CSkillData skill, StarUnlock unlock, bool isPassive)
    {
        if (unlock.star > owned.Star)
        {
            return ESkillState.Locked;
        }

        if (!isPassive)
        {
            return unlock.star == owned.GetSkillStar(skill) ? ESkillState.Using : ESkillState.Selectable;
        }

        // 같은 효과의 가장 높은 성급 하나만 적용된다
        StarUnlock highest;
        bool isHighest = !skill.TryGetUnlock(unlock.effect, owned.Star, out highest) || highest.star == unlock.star;
        return isHighest ? ESkillState.Passive : ESkillState.Replaced;
    }

    #region 수치
    private void AddRows(OwnedCompanion owned, CCompanionData data, StarUnlock unlock)
    {
        // 최대 레벨이면 다음 레벨을 보여 주지 않는다
        CCompanionDetailInfo detail = CCompanionDetailInfo.Build(owned);
        int nextLevel = detail != null && detail.isAtLevelCap ? owned.Level : owned.Level + 1;
        List<SkillInfoRow> now = CalculateRows(owned.Star, owned.Level, data, unlock);
        List<SkillInfoRow> next = CalculateRows(owned.Star, nextLevel, data, unlock);

        for (int i = 0; i < now.Count; i++)
        {
            SkillInfoRow row = now[i];
            row.next = next[i].now;
            rows.Add(row);
        }
    }

    private static List<SkillInfoRow> CalculateRows(int ownedStar, int level, CCompanionData data, StarUnlock unlock)
    {
        List<SkillInfoRow> result = new List<SkillInfoRow>();
        CSkillData skill = data.skill;
        int growthStar = Mathf.Max(ownedStar, unlock.star);
        float growth = CStatCalculator.GetSkillMultiplier(data.skillGrowthRate, level, growthStar, data.upgradeTable);
        float damageScale = GetDamageScale(skill, ownedStar);

        switch (unlock.effect)
        {
            case SkillEffectType.Lightning:
                AddRow(result, DamageName, SkillValueKind.Amount, skill.value * growth * damageScale);
                break;

            case SkillEffectType.ConvertMaxHealToShield:
                StarUnlock heal;

                if (skill.TryGetUnlock(SkillEffectType.Heal, unlock.star, out heal))
                {
                    float healValue = Mathf.Approximately(heal.value, 0f) ? skill.value : heal.value;
                    AddRow(result, HealName, SkillValueKind.Amount, healValue * growth);
                }

                AddDuration(result, skill);
                return result;
        }

        SkillEffectValue preview = GetPreview(data, level, unlock);

        // 데이터에 값이 없어 전투 기본값을 쓰는 효과는 수치를 알 수 없다
        if (preview.kind != SkillValueKind.None && !preview.usesDefault)
        {
            float value = preview.value;

            // 밀치기 힘은 전투에서 배율 없이 고정이라 그대로 보여 준다
            if (preview.kind == SkillValueKind.Amount && unlock.effect != SkillEffectType.Knockback)
            {
                float previewGrowth = CStatCalculator.GetSkillMultiplier(data.skillGrowthRate, level, unlock.star, data.upgradeTable);
                value = value / previewGrowth * growth * damageScale;
            }

            AddRow(result, preview.valueName, preview.kind, value);
        }

        if (unlock.effect == SkillEffectType.WindField || unlock.effect == SkillEffectType.Gravity || unlock.effect == SkillEffectType.Shield)
        {
            AddDuration(result, skill);
        }

        return result;
    }

    // 이 성급의 효과 하나를 팀원 미리보기에서 찾는다
    private static SkillEffectValue GetPreview(CCompanionData data, int level, StarUnlock unlock)
    {
        List<SkillEffectValue> values = CSkillValuePreview.GetEffects(data.skill, unlock.star, level, data.skillGrowthRate, data.upgradeTable);

        for (int i = 0; i < values.Count; i++)
        {
            if (values[i].effect == unlock.effect)
            {
                return values[i];
            }
        }

        return new SkillEffectValue();
    }

    // 자기 스킬 피해 증가 패시브가 열려 있으면 그만큼 커진다
    private static float GetDamageScale(CSkillData skill, int ownedStar)
    {
        StarUnlock powerUp;
        return skill.TryGetUnlock(SkillEffectType.SkillPowerUp, ownedStar, out powerUp) ? 1f + powerUp.value : 1f;
    }

    private static void AddDuration(List<SkillInfoRow> rows, CSkillData skill)
    {
        if (skill.duration > 0f)
        {
            AddRow(rows, DurationName, SkillValueKind.Seconds, skill.duration);
        }
    }

    private static void AddRow(List<SkillInfoRow> rows, string name, SkillValueKind kind, float value)
    {
        SkillInfoRow row = new SkillInfoRow();
        row.name = name;
        row.now = CSkillValuePreview.FormatValue(kind, value);
        row.next = row.now;
        rows.Add(row);
    }
    #endregion
}
