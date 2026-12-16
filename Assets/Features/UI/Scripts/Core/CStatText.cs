#region 상세 설명
/*
[스탯 숫자를 화면 글자로 바꾸는 곳]
강화 미리보기, 총기 비교, 최종 스탯 창이 같은 스탯을 같은 모양으로 보여 주도록 글자 만드는 규칙을 한 곳에 모았다.
숫자 계산은 하지 않는다. 팀원 코드가 준 StatBlock 값을 글자로만 바꾼다.
*/
#endregion
/// <summary>
/// 스탯 값 → 화면 글자 (예: 0.035 → "+3.5%p")
/// 사용 방법
///  - CStatText.Attack(stat)처럼 부른다. static이라 따로 붙이거나 만들 필요가 없다.
/// </summary>
public static class CStatText
{
    #region 상수 - 항목 이름
    public const string AttackLabel = "공격력";
    public const string FireRateLabel = "연사 배율";             // 총기의 attackSpeed
    public const string AttackSpeedLabel = "공격 속도 보너스";    // 동료의 attackSpeed
    public const string PenetrationLabel = "관통력";
    public const string CritChanceLabel = "치명타 확률";
    public const string CritDamageLabel = "치명타 배율";
    #endregion

    public static string Attack(StatBlock stat)
    {
        return stat.attack.ToString("0.##");
    }

    // 총기: 1.35 → "1.35배"
    public static string FireRate(StatBlock stat)
    {
        return stat.attackSpeed.ToString("0.##") + "배";
    }

    // 동료: 0.22 → "22%"
    public static string AttackSpeedBonus(StatBlock stat)
    {
        return Percent(stat.attackSpeed) + "%";
    }

    public static string Penetration(StatBlock stat)
    {
        return stat.penetration.ToString("0.##");
    }

    public static string CritChance(StatBlock stat)
    {
        return "+" + Percent(stat.critChance) + "%p";
    }

    public static string CritDamage(StatBlock stat)
    {
        return "+" + stat.critDamage.ToString("0.##") + "배";
    }

    // 0.035 → "3.5"
    private static string Percent(float rate)
    {
        return (rate * 100f).ToString("0.#");
    }
}
