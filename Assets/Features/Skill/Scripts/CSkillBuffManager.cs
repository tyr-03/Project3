using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// [SK] 스킬 버프 (GoldGainUp / AttackUp / SkillPowerUp / MaxHpUp / AttackSpeedUp)
/// 버프 수치는 비율 (0.2 = +20%)
///  - 시간제 버프: 액티브 스킬이 Apply로 부여 (딜러 스킬 위력 증가 등)
///  - 상시 버프: 파티에 편성된 오퍼레이터 효과 (SK-06). CSkillSystem.RefreshPassives가 갱신
///  - 최종 비율 = 시간제 + 상시. 같은 종류끼리는 중첩 없이 큰 값 (오퍼레이터 여러 명이면 가장 큰 값)
/// 골드 담당은 GetMultiplier(SkillEffectType.GoldGainUp) 처럼 배율을 곱해서 사용
/// MaxHpUp / AttackSpeedUp은 상시 버프만 있고, CSkillSystem이 주인공 스탯(CPlayerStat)에 반영
/// </summary>
public class CSkillBuffManager
{
    #region 내부 변수
    private struct Buff
    {
        public float value;
        public float endTime;
    }

    private readonly Dictionary<SkillEffectType, Buff> _buffs = new Dictionary<SkillEffectType, Buff>();
    private readonly Dictionary<SkillEffectType, float> _passives = new Dictionary<SkillEffectType, float>();
    #endregion

    #region 커스텀 (public)
    /// <summary>
    /// 같은 버프가 걸려 있으면 더 큰 수치를 유지하고 지속시간을 갱신 (중첩 없음)
    /// </summary>
    public void Apply(SkillEffectType type, float value, float duration)
    {
        float endTime = Time.time + duration;

        if (_buffs.TryGetValue(type, out var current) && current.endTime > Time.time)
        {
            value = Mathf.Max(value, current.value);
            endTime = Mathf.Max(endTime, current.endTime);
        }

        _buffs[type] = new Buff { value = value, endTime = endTime };
    }

    public bool IsActive(SkillEffectType type) => _buffs.TryGetValue(type, out var b) && b.endTime > Time.time;

    /// <summary>
    /// 상시 버프 설정. 이미 있으면 더 큰 값 유지
    /// </summary>
    public void SetPassive(SkillEffectType type, float value)
    {
        if (value <= 0f)
        {
            return;
        }

        _passives[type] = _passives.TryGetValue(type, out var current) ? Mathf.Max(current, value) : value;
    }

    public void ClearPassives()
    {
        _passives.Clear();
    }

    /// <summary>
    /// 상시 버프 비율 (없으면 0)
    /// </summary>
    public float GetPassiveBonus(SkillEffectType type) => _passives.TryGetValue(type, out var v) ? v : 0f;

    /// <summary>
    /// 현재 버프 비율 = 시간제 + 상시 (없으면 0)
    /// </summary>
    public float GetBonus(SkillEffectType type) => (IsActive(type) ? _buffs[type].value : 0f) + GetPassiveBonus(type);

    /// <summary>
    /// 곱해서 쓰는 배율 (없으면 1)
    /// </summary>
    public float GetMultiplier(SkillEffectType type) => 1f + GetBonus(type);

    public float GetRemainingTime(SkillEffectType type) => IsActive(type) ? _buffs[type].endTime - Time.time : 0f;

    /// <summary>
    /// 시간제 버프만 초기화 (상시 버프는 RefreshPassives가 관리)
    /// </summary>
    public void Clear()
    {
        _buffs.Clear();
    }
    #endregion
}

/// <summary>
/// [SK] 공격력 / 스킬 위력 버프를 데미지 파이프라인에 반영하는 모디파이어
/// 치명타(Priority 100)보다 먼저 적용
/// </summary>
public class CSkillBuffDamageModifier : IDamageModifier
{
    #region 내부 변수
    private readonly CSkillBuffManager _buffs;
    #endregion

    #region 생성자
    public CSkillBuffDamageModifier(CSkillBuffManager buffs)
    {
        _buffs = buffs;
    }
    #endregion

    #region 프로퍼티
    public int Priority => 50;
    #endregion

    #region 커스텀 (public)
    public void Modify(ref DamageContext context)
    {
        // 적의 공격에는 아군 버프를 적용하지 않음.
        if (context.SourceType == EDamageSourceType.EnemyAttack)
        {
            return;
        }

        context.FinalDamage *= _buffs.GetMultiplier(SkillEffectType.AttackUp);

        if (context.SourceType == EDamageSourceType.ActiveSkill || context.SourceType == EDamageSourceType.AreaDot)
        {
            context.FinalDamage *= _buffs.GetMultiplier(SkillEffectType.SkillPowerUp);
        }
    }
    #endregion
}
