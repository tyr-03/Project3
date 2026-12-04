using System;

[Serializable]
public struct EnemyStatData
{
    public float MaxHp;
    public float Attack;
    public float AttackSpeed;
    public float MoveSpeed;
    public float AttackRange;

    // TODO
    public float Defense;

    public EnemyStatData GetScaled(float multiplier)
    {
        return new EnemyStatData
        {
            MaxHp = MaxHp * multiplier,
            Attack = Attack * multiplier,
            AttackSpeed = AttackSpeed,
            MoveSpeed = MoveSpeed,
            AttackRange = AttackRange,
            Defense = Defense * multiplier
        };
    }
}
