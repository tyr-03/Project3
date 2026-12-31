using UnityEngine;

[CreateAssetMenu(menuName = "GameData/Companion", fileName = "Companion_")]
public class CCompanionData : CUpgradableData
{
	#region 인스펙터
	[Header("동료")]
	public CompanionType type;

	[Tooltip("튜토리얼 존(0층) 전용 동료. CGameDatabase 목록에 넣지 않으므로 뽑기 / 보유 목록 / 편성에 나오지 않는다.")]
	public bool isTutorial;

	public CSkillData skill;
	public Sprite illust;
	public Sprite hudIcon;
	public Sprite fullIllust;

	[Header("수치")]
	[Tooltip("동료 사격 보너스 (기본 총기 스탯에 더해짐). attack / penetration / critChance: 더함, attackSpeed: % 보너스(0.2 = +20%), critDamage: 추가 배율(0.3 = +0.3배). hp / hpRegen은 사용 안 함")]
	public StatBlock baseStat;
	[Tooltip("등급별 스킬 수치 증가율 (레벨당")]
	public float skillGrowthRate = 0.05f;
	[Tooltip("등급별 스킬 쿨타임 감소 비율 (0.3 = 30% 짧아짐). 기본 쿨타임은 스킬 데이터(CSkillData.cooldown)")]
	[Range(0f, 0.9f)] public float skillCooldownReduction = 0f;

	[Header("전투")]
	[Tooltip("전투 발사 지점 프리팹 (루트에 CWeaponShooter, 자식에 Muzzle, 외형 없음). 비우면 CCompanionCombatSpawner의 기본 프리팹 사용")]
	public GameObject battlePrefab;
	#endregion

	#region 프로퍼티
	/// <summary>
	/// 이 동료의 실제 스킬 쿨타임 (초) = 스킬 기본 쿨타임 x (1 - 등급별 감소 비율). 스킬이 없으면 0
	/// 전투와 쿨타임 표시는 CSkillData.cooldown 대신 이 값을 사용
	/// </summary>
	public float SkillCooldown => skill != null ? skill.cooldown * (1f - skillCooldownReduction) : 0f;
	#endregion

}
