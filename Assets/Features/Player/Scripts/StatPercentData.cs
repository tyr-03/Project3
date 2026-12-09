using System;

/// <summary>
/// 오퍼레이터 패시브, 동료 버프 등 적용 시킬 계산처
/// </summary>
[Serializable]
public struct StatPercentData
{
    public float MaxHpPercent;
    public float HpRegenPercent;
    public float AttackPercent;
    public float AttackSpeedPercent;
    public float DefensePercent;

    public static StatPercentData operator +(StatPercentData a, StatPercentData b)
    {
        return new StatPercentData
        {
            MaxHpPercent = a.MaxHpPercent + b.MaxHpPercent,
            HpRegenPercent = a.HpRegenPercent + b.HpRegenPercent,
            AttackPercent = a.AttackPercent + b.AttackPercent,
            AttackSpeedPercent = a.AttackSpeedPercent + b.AttackSpeedPercent,
            DefensePercent = a.DefensePercent + b.DefensePercent
        };
    }
}
