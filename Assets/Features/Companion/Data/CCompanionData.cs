using UnityEngine;

[CreateAssetMenu(menuName = "GameData/Companion", fileName = "Companion_")]
public class CCompanionData : CUpgradableData
{
	#region 인스펙터
	[Header("동료")]
	public CompanionType type;
	public CSkillData skill;
	public Sprite illust;
	public Sprite hudIcon;
	public Sprite fullIllust;

	[Header("수치")]
	[Tooltip("동료 사격 보너스 (기본 총기 스탯에 더해짐). attack / penetration / critChance: 더함, attackSpeed: % 보너스(0.2 = +20%), critDamage: 추가 배율(0.3 = +0.3배). hp / hpRegen은 사용 안 함")]
	public StatBlock baseStat;
	[Tooltip("등급별 스킬 수치 증가율 (레벨당")]
	public float skillGrowthRate = 0.05f;

	[Header("전투")]
	[Tooltip("전투 발사 지점 프리팹 (루트에 CWeaponShooter, 자식에 Muzzle, 외형 없음). 비우면 CCompanionCombatSpawner의 기본 프리팹 사용")]
	public GameObject battlePrefab;
	#endregion

}
