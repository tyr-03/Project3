using System.Collections.Generic;

/// <summary>
/// [SK] 스킬 효과 1종의 실행 로직
/// SkillEffectType 하나당 구현체 하나를 CSkillEffectRegistry에 등록
/// </summary>
public interface ISkillEffect
{
    SkillEffectType Type { get; }
    void Execute(SkillCastContext context);
}

/// <summary>
/// [SK] SkillEffectType → 실행 로직 매핑
/// </summary>
public static class CSkillEffectRegistry
{
    #region 내부 변수
    private static readonly Dictionary<SkillEffectType, ISkillEffect> effects = new Dictionary<SkillEffectType, ISkillEffect>();
    #endregion

    #region 생성자
    static CSkillEffectRegistry()
    {
        // 힐러
        Register(new CHealEffect());
        Register(new CDebuffCleanseEffect());
        Register(new CShieldEffect());
        Register(new CConvertMaxHealToShieldEffect());
        Register(new CReviveEffect());

        // 에스퍼
        Register(new CKnockbackEffect());
        Register(new CGravityEffect());
        Register(new CStunEffect());
        Register(new CInvincibleEffect());

        // 딜러
        Register(new CArrowEffect());
        Register(new CFireballEffect());
        Register(new CWindFieldEffect());
        Register(new CLightningEffect());
        Register(new CSkillPowerUpEffect());

        // 오퍼레이터 (MaxHpUp / AttackSpeedUp은 상시 효과 전용이라 CSkillSystem.RefreshPassives가 직접 적용)
        Register(new CBuffEffect(SkillEffectType.GoldGainUp));
        Register(new CBuffEffect(SkillEffectType.AttackUp));

        // 튜토리얼 존 전용
        Register(new CBombardmentEffect());
    }
    #endregion

    #region 커스텀 (public)
    public static void Register(ISkillEffect effect)
    {
        if (effect != null)
        {
            effects[effect.Type] = effect;
        }
    }

    public static ISkillEffect Get(SkillEffectType type) => effects.TryGetValue(type, out var e) ? e : null;
    #endregion
}
