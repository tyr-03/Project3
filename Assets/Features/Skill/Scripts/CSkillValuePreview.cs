using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 스킬 효과 1종의 표시용 수치 종류
/// </summary>
public enum SkillValueKind
{
    None,       // 수치 없음 (디버프 해제 등)
    Amount,     // 회복량, 피해량, 쉴드량, 힘 (성장 배율 적용)
    Percent,    // 버프 비율 (0.2 = +20%, 성장 배율 미적용)
    Ratio,      // 전환 비율 (0.5 = 50%, 성장 배율 미적용)
    Count,      // 연쇄 횟수, 부활 횟수 (성장 배율 미적용)
    Seconds     // 지속 시간
}

/// <summary>
/// 해당 성급·레벨에서 스킬 효과 1종이 실제로 쓰는 수치
/// </summary>
public struct SkillEffectValue
{
    public SkillEffectType effect;
    public int unlockStar;          // 이 효과가 처음 해금되는 성급
    public string effectName;       // 예: 힐
    public string description;      // StarUnlock.description (비어 있으면 effectName)
    public string valueName;        // 예: 회복량
    public SkillValueKind kind;
    public float value;
    public bool usesDefault;        // 데이터 값이 0이라 CSkillSystem 기본값을 쓰는 경우 (수치 표시 불가)
}

/// <summary>
/// 효과 1종의 수치 변화 (레벨업 / 성급 강화 미리보기)
/// </summary>
public struct SkillValueChange
{
    public SkillEffectType effect;
    public string effectName;
    public string valueName;
    public SkillValueKind kind;
    public float from;
    public float to;
    public bool isNew;              // 이번 성급에서 새로 해금되는 효과

    public bool HasChanged => isNew || !Mathf.Approximately(from, to);
}

/// <summary>
/// [CP-01, CP-04] 성급·레벨별 스킬 효과 수치 계산 (표시용)
/// 전투에서 실제로 쓰는 규칙(CSkillSystem.Cast, SkillCastContext, 각 Effect)을 그대로 따른다.
///  - 같은 효과가 여러 성급에 있으면 가장 높은 성급의 수치를 사용
///  - 효과 수치 = (해금 수치가 0이 아니면 해금 수치, 아니면 skill.value) x 레벨 배율 x 성급 배율(강화 테이블)
///  - 버프 비율 / 감속률 / 연쇄 횟수 / 부활 횟수 / 전환 비율은 해금 수치를 그대로 사용 (성장 배율 미적용)
/// 계산 규칙이 바뀌면 이 클래스도 같이 고칠 것.
/// </summary>
public static class CSkillValuePreview
{
    #region 커스텀 (public)
    /// <summary>
    /// 해당 성급까지 해금된 효과들의 수치 (해금 성급 순)
    /// </summary>
    public static List<SkillEffectValue> GetEffects(CSkillData skill, int star, int level, float growthRate, CUpgradeTableData table)
    {
        var result = new List<SkillEffectValue>();

        if (skill == null)
        {
            return result;
        }

        float growth = CStatCalculator.GetSkillMultiplier(growthRate, level, star, table);

        // CSkillSystem.Cast와 같은 순서 / 중복 처리
        var unlocks = skill.GetUnlocksUpTo(star);
        unlocks.Sort((a, b) => a.star.CompareTo(b.star));

        var order = new List<SkillEffectType>();
        var first = new Dictionary<SkillEffectType, StarUnlock>();
        var latest = new Dictionary<SkillEffectType, StarUnlock>();

        foreach (var u in unlocks)
        {
            if (!latest.ContainsKey(u.effect))
            {
                order.Add(u.effect);
                first[u.effect] = u;
            }

            latest[u.effect] = u;
        }

        foreach (var type in order)
        {
            var v = Evaluate(skill, latest[type], growth);
            v.unlockStar = first[type].star;

            // 설명은 처음 해금된 항목 기준 (상위 성급 항목은 수치만 바꾸는 경우가 많아 설명이 비어 있음)
            string desc = !string.IsNullOrEmpty(latest[type].description) ? latest[type].description : first[type].description;
            v.description = string.IsNullOrEmpty(desc) ? v.effectName : desc;

            result.Add(v);
        }

        return result;
    }

    /// <summary>
    /// 두 상태(성급·레벨)의 효과 수치 비교. 이전에 없던 효과는 isNew
    /// </summary>
    public static List<SkillValueChange> Compare(CSkillData skill, float growthRate, CUpgradeTableData table, int fromStar, int fromLevel, int toStar, int toLevel)
    {
        var changes = new List<SkillValueChange>();
        var before = GetEffects(skill, fromStar, fromLevel, growthRate, table);
        var after = GetEffects(skill, toStar, toLevel, growthRate, table);

        foreach (var a in after)
        {
            int index = before.FindIndex(b => b.effect == a.effect);
            bool isNew = index < 0;

            changes.Add(new SkillValueChange
            {
                effect = a.effect,
                effectName = a.effectName,
                valueName = a.valueName,
                kind = a.usesDefault ? SkillValueKind.None : a.kind,
                from = isNew ? 0f : before[index].value,
                to = a.value,
                isNew = isNew
            });
        }

        return changes;
    }

    /// <summary>
    /// 수치 문자열. 예: 12.5 / +20% / 50% / 3회 / 5초
    /// </summary>
    public static string FormatValue(SkillValueKind kind, float value)
    {
        switch (kind)
        {
            case SkillValueKind.Amount:
                return value.ToString("0.#");

            case SkillValueKind.Percent:
                return $"+{value * 100f:0.#}%";

            case SkillValueKind.Ratio:
                return $"{value * 100f:0.#}%";

            case SkillValueKind.Count:
                return $"{value:0}회";

            case SkillValueKind.Seconds:
                return $"{value:0.#}초";

            default:
                return string.Empty;
        }
    }

    public static string GetEffectName(SkillEffectType type)
    {
        switch (type)
        {
            case SkillEffectType.Heal:                   return "힐";
            case SkillEffectType.DebuffCleanse:          return "디버프 해제";
            case SkillEffectType.Shield:                 return "쉴드";
            case SkillEffectType.ConvertMaxHealToShield: return "초과 힐량 쉴드 전환";
            case SkillEffectType.Revive:                 return "부활";
            case SkillEffectType.Knockback:              return "밀치기";
            case SkillEffectType.Gravity:                return "이동속도 감소";
            case SkillEffectType.Stun:                   return "스턴";
            case SkillEffectType.Invincible:             return "무적";
            case SkillEffectType.Arrow:                  return "화살";
            case SkillEffectType.Fireball:               return "화염구";
            case SkillEffectType.WindField:              return "바람 장판";
            case SkillEffectType.Lightning:              return "연쇄 번개";
            case SkillEffectType.SkillPowerUp:           return "스킬 피해 증가";
            case SkillEffectType.GoldGainUp:             return "물질 획득량 증가";
            case SkillEffectType.MaxHpUp:                return "최대 체력 증가";
            case SkillEffectType.AttackUp:               return "공격력 증가";
            case SkillEffectType.AttackSpeedUp:          return "공격 속도 증가";
            case SkillEffectType.Bombardment:            return "대폭격";
            default:                                     return type.ToString();
        }
    }
    #endregion

    #region 커스텀 (private)
    /// <summary>
    /// 각 Effect 클래스가 수치를 읽는 방식을 그대로 옮김
    /// </summary>
    private static SkillEffectValue Evaluate(CSkillData skill, StarUnlock unlock, float growth)
    {
        // SkillCastContext.RawValue / Amount와 동일
        float raw = !Mathf.Approximately(unlock.value, 0f) ? unlock.value : skill.value;
        float amount = raw * growth;

        var v = new SkillEffectValue
        {
            effect = unlock.effect,
            effectName = GetEffectName(unlock.effect)
        };

        switch (unlock.effect)
        {
            case SkillEffectType.Heal:
                Set(ref v, "회복량", SkillValueKind.Amount, amount);
                break;

            case SkillEffectType.Shield:
                Set(ref v, "쉴드량", SkillValueKind.Amount, amount);
                break;

            case SkillEffectType.Arrow:
            case SkillEffectType.Fireball:
            case SkillEffectType.Bombardment:
                Set(ref v, "피해량", SkillValueKind.Amount, amount);
                break;

            case SkillEffectType.WindField:
                Set(ref v, "틱당 피해", SkillValueKind.Amount, amount);
                break;

            case SkillEffectType.Gravity:
                // 감소 비율은 해금 수치 그대로 (0이면 CSkillSystem 기본값)
                Set(ref v, "감소율", SkillValueKind.Ratio, unlock.value);
                v.usesDefault = unlock.value <= 0f;
                break;

            case SkillEffectType.Knockback:
                // 성장 배율 미적용 (CKnockbackEffect와 동일). 수치가 0이면 CSkillSystem 기본 힘 사용
                Set(ref v, "힘", SkillValueKind.Amount, raw);
                v.usesDefault = raw <= 0f;
                break;

            case SkillEffectType.Lightning:
                // 피해량은 skill.value 기준, 해금 수치는 연쇄 횟수 (0이면 기본값)
                Set(ref v, "연쇄 횟수", SkillValueKind.Count, Mathf.RoundToInt(unlock.value));
                v.usesDefault = unlock.value <= 0f;
                break;

            case SkillEffectType.ConvertMaxHealToShield:
                Set(ref v, "전환 비율", SkillValueKind.Ratio, unlock.value > 0f ? unlock.value : 1f);
                break;

            case SkillEffectType.Revive:
                Set(ref v, "부활 횟수", SkillValueKind.Count, Mathf.Max(1, Mathf.RoundToInt(unlock.value)));
                break;

            case SkillEffectType.SkillPowerUp:
            case SkillEffectType.GoldGainUp:
            case SkillEffectType.MaxHpUp:
            case SkillEffectType.AttackUp:
            case SkillEffectType.AttackSpeedUp:
                // 버프 비율은 성장 배율 미적용 (CBuffEffect, CSkillPowerUpEffect와 동일)
                Set(ref v, "증가율", SkillValueKind.Percent, raw);
                break;

            case SkillEffectType.Stun:
            case SkillEffectType.Invincible:
                // 지속 시간은 skill.duration (0이면 CSkillSystem 기본값)
                Set(ref v, "지속 시간", SkillValueKind.Seconds, skill.duration);
                v.usesDefault = skill.duration <= 0f;
                break;

            default:
                Set(ref v, string.Empty, SkillValueKind.None, 0f);
                break;
        }

        return v;
    }

    private static void Set(ref SkillEffectValue v, string valueName, SkillValueKind kind, float value)
    {
        v.valueName = valueName;
        v.kind = kind;
        v.value = value;
    }
    #endregion
}
