using UnityEngine;

/// <summary>
/// [SK] 스킬 1회 시전 정보. 같은 시전 안의 효과들이 하나의 컨텍스트를 공유
/// (예: Heal이 남긴 초과 회복량을 ConvertMaxHealToShield가 사용)
/// </summary>
public class SkillCastContext
{
    #region 필드
    public CSkillSystem System;
    public CSkillData Skill;
    public StarUnlock Unlock;   // 지금 실행 중인 효과

    public int Star;
    public int Level;

    /// <summary>
    /// 성장 배율: (1 + skillGrowthRate × (레벨 - 1)) × 성급 배율(CUpgradeTableData.starStatMultipliers)
    /// </summary>
    public float GrowthMultiplier = 1f;

    public Vector3 Origin;

    // ----- 시전 중 공유 상태 -----
    /// <summary>
    /// Heal 효과에서 최대 체력을 넘어 버려진 회복량
    /// </summary>
    public float Overheal;
    #endregion

    #region 프로퍼티
    /// <summary>
    /// 성급 해금 수치가 있으면 그 값, 없으면 스킬 기본 수치 (성장 배율 적용 전)
    /// </summary>
    public float RawValue => !Mathf.Approximately(Unlock.value, 0f) ? Unlock.value : Skill.value;

    /// <summary>
    /// 성장 배율이 적용된 효과 수치 (회복량, 피해량, 쉴드량, 버프 비율 등)
    /// </summary>
    public float Amount => RawValue * GrowthMultiplier;

    public float Duration => Skill.duration > 0f ? Skill.duration : System.DefaultDuration;

    public float Range => Skill.range > 0f ? Skill.range : System.DefaultRange;
    #endregion
}
