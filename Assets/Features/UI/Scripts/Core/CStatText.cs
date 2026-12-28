#region 상세 설명
/*
[능력치 이름과 숫자 모양을 정하는 곳]
전체 능력치, 능력치 비교, 레벨업 창과 그래프가 같은 능력치를 같은 이름과 모양으로 보여 주도록 한곳에 모았다.
- 체력, 체력 재생, 공격력, 관통력: 소수 한 자리 숫자
- 스킬 효과, 공격 속도, 치명타 확률, 치명타 배율: 소수 한 자리 %
숫자 계산은 하지 않는다. 받은 값을 글자로만 바꾼다.
*/
#endregion
/// <summary>
/// 능력치 이름과 값을 화면 글자로 바꾼다. (예: 치명타 확률 0.035는 "3.5%")
/// 사용 방법
///  - CStatText.GetName(종류), CStatText.Format(종류, 값)처럼 부른다. static이라 따로 붙이거나 만들 필요가 없다.
/// </summary>
public static class CStatText
{
    #region 상수
    private const string HpName = "체력";
    private const string HpRegenName = "체력 재생";
    private const string AttackName = "공격력";
    private const string SkillEffectName = "스킬 효과";
    private const string PenetrationName = "관통력";
    private const string AttackSpeedName = "공격 속도";
    private const string CritChanceName = "치명타 확률";
    private const string CritDamageName = "치명타 배율";

    private const string NumberFormat = "0.#";
    private const string PercentSuffix = "%";
    private const float PercentScale = 100f;
    #endregion

    public static string GetName(EStatKind kind)
    {
        switch (kind)
        {
            case EStatKind.Hp:
                return HpName;

            case EStatKind.HpRegen:
                return HpRegenName;

            case EStatKind.Attack:
                return AttackName;

            case EStatKind.SkillEffect:
                return SkillEffectName;

            case EStatKind.Penetration:
                return PenetrationName;

            case EStatKind.AttackSpeed:
                return AttackSpeedName;

            case EStatKind.CritChance:
                return CritChanceName;

            default:
                return CritDamageName;
        }
    }

    public static string Format(EStatKind kind, float value)
    {
        switch (kind)
        {
            case EStatKind.SkillEffect:
            case EStatKind.AttackSpeed:
            case EStatKind.CritChance:
            case EStatKind.CritDamage:
                return (value * PercentScale).ToString(NumberFormat) + PercentSuffix;

            default:
                return value.ToString(NumberFormat);
        }
    }
}
