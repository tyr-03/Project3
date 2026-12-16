using System;
using UnityEngine;

public interface IDataId
{
    string Id { get; }
}

public enum Grade { C, R, SR, SSR }

public enum CompanionType { Healer, Esper, Dealer, Operator }

public enum EquipCategory { Gun }

// 골드로 강화하는 스탯 7종
public enum StatType { Hp, HpRegen, Attack, AttackSpeed, Penetration, CritChance, CritDamage }

// 주의: 값 순서가 에셋에 정수로 저장됨. 순서를 바꾸면 기존 장비 SO의 gunType도 함께 고칠 것
// 무기는 총 17개: 튜토리얼 권총 1개(CEquipmentData.isTutorial) + 뽑기용 권총 / AR / 샷건 / 스나이퍼 x 등급(C, R, SR, SSR)
public enum GunType { Pistol, AR, Shotgun, Sniper }

// 총기 발사 방식 (EQ-03, 전투 파트와 협의 후 확정)
public enum FirePattern { Single, Spread }

public enum SkillEffectType
{
    // 힐러
    Heal, DebuffCleanse, Shield, ConvertMaxHealToShield, Revive,

    // 에스터
    Knockback, Gravity, Stun, Invincible,

    // 딜러
    Damage, Fireball, WindField, Lightning, SkillPowerUp,

    // 오퍼레이터
    GoldGainUp, DropRateUp, AttackUp
}

// [CM-02] 주인공 / 장비 공통 스탯
[Serializable]
public struct StatBlock
{
    public float hp;
    public float hpRegen;
    public float attack;
    public float attackSpeed;
    public float penetration;
    public float critChance;          // 0 ~ 1
    public float critDamage;          // 배율
    public float defense;             // 후순위
    public float defensePennetration; // 후순위
}

// [CP-04] 성급 달성 시 해금 되는 스킬 효과
[Serializable]
public struct StarUnlock
{
    [Range(1, 5)] public int star;
    public SkillEffectType effect;
    public float value;
    [TextArea] public string description;

    [Tooltip("켜면 캠프에서 선택하지 않아도 해당 성급 이상이면 항상 적용되는 패시브 (예: 딜러 ★5 스킬 위력 상승, 힐러 ★5 부활). 선택 목록에는 나오지 않음")]
    public bool isPassive;
}
