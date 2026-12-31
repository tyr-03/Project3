/// <summary>
/// 대상 하나의 능력치 값 묶음
/// 사용 방법
///  - 강화 대상 제공자(CUpgradeSource.GetStats)가 만들어 준다. 화면은 Get(종류)로 꺼내 CStatText.Format으로 글자를 만든다.
/// </summary>
public class CStatValues
{
    #region 상수
    public const int KindCount = 8;     // EStatKind 개수
    #endregion

    #region 내부 변수
    private readonly float[] _values = new float[KindCount];
    #endregion

    public CStatValues()
    {
    }

    /// <param name="stat">팀원 코드가 계산한 능력치</param>
    /// <param name="skillEffect">늘어난 스킬 효과 비율 (총기는 0)</param>
    public CStatValues(StatBlock stat, float skillEffect)
    {
        Set(EStatKind.Hp, stat.hp);
        Set(EStatKind.HpRegen, stat.hpRegen);
        Set(EStatKind.Attack, stat.attack);
        Set(EStatKind.SkillEffect, skillEffect);
        Set(EStatKind.Penetration, stat.penetration);
        Set(EStatKind.AttackSpeed, stat.attackSpeed);
        Set(EStatKind.CritChance, stat.critChance);
        Set(EStatKind.CritDamage, stat.critDamage);
    }

    public float Get(EStatKind kind)
    {
        return _values[(int)kind];
    }

    public void Set(EStatKind kind, float value)
    {
        _values[(int)kind] = value;
    }

    /// <summary>
    /// 종류마다 더 큰 값으로 바꾼다. (여러 대상 중 가장 높은 값을 찾을 때)
    /// </summary>
    public void TakeHigher(CStatValues other)
    {
        for (int i = 0; i < KindCount; i++)
        {
            if (other._values[i] > _values[i])
            {
                _values[i] = other._values[i];
            }
        }
    }
}
