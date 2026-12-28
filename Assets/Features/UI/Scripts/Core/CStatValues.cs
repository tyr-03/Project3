#region 상세 설명
/*
팀원 StatBlock에는 스킬 효과가 없고, 필드 이름으로만 꺼낼 수 있다.
능력치 창, 레벨업 창, 그래프는 종류를 돌며 그리므로 EStatKind로 꺼낼 수 있게 한곳에 담는다.
- 값은 팀원 코드가 계산한 것을 그대로 담는다. 여기서 새로 계산하지 않는다.
- 스킬 효과는 늘어난 비율이다. (배율 1.5 = 0.5)
*/
#endregion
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
