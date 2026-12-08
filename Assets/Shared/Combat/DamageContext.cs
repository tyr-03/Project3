using UnityEngine;

/// <summary>
/// 총알이나 대형 스킬이 적에게 적중시 데미지 파이프라인 적용하는 데이터들
/// 발사 시점에 공격자 정보 입력받고, 피격 시점에 파이프라인이 FinalDamage를 정하도록
/// </summary>
public struct DamageContext
{
    public GameObject Attacker;
    public IDamageable Target;
    public EDamageSourceType SourceType;
    public EDamageTag Tags;

    public float BaseDamage;
    public float DamageMultiplier;
    public float CritChance;
    public float CritDamageMultiplier;

    // TODO: 방어력 관통력 구현 시
    public float ArmorPenetration;

    public Vector3 HitPoint;

    //파이프라인 연산 결과
    public float FinalDamage;
    public bool IsCritical;
}
