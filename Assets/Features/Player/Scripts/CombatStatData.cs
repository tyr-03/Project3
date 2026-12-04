using System;

[Serializable]
public struct CombatStatData
{
    public float MaxHp;
    public float HpRegen;
    public float Attack;
    public float AttackSpeed;
    public int Penetration;
    public float CritChance;
    public float CritDamageMultiplier;

    // TODO: 방어력 / 방어력 관통력
    public float Defense;
    public float ArmorPenetration;

    public static CombatStatData operator +(CombatStatData a, CombatStatData b)
    {
        return new CombatStatData
        {
            MaxHp = a.MaxHp + b.MaxHp,
            HpRegen = a.HpRegen + b.HpRegen,
            Attack = a.Attack + b.Attack,
            AttackSpeed = a.AttackSpeed + b.AttackSpeed,
            Penetration = a.Penetration + b.Penetration,
            CritChance = a.CritChance + b.CritChance,
            CritDamageMultiplier = a.CritDamageMultiplier + b.CritDamageMultiplier,
            Defense = a.Defense + b.Defense,
            ArmorPenetration = a.ArmorPenetration + b.ArmorPenetration,
        };
    }
}
