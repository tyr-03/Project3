/// <summary>
/// 화면에 보여 주는 능력치 종류. 표와 창에서는 이 순서대로 놓는다.
/// </summary>
public enum EStatKind
{
    Hp,             // 체력
    HpRegen,        // 체력 재생
    Attack,         // 공격력
    SkillEffect,    // 스킬 효과 (동료)
    Penetration,    // 관통력 (총기)
    AttackSpeed,    // 공격 속도
    CritChance,     // 치명타 확률
    CritDamage      // 치명타 배율
}
