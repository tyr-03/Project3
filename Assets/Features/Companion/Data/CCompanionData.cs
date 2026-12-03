using UnityEngine;

[CreateAssetMenu(menuName = "GameData/Companion", fileName = "Companion_")]
public class CCompanionData : CUpgradableData
{
	#region 인스펙터
	[Header("동료")]
	public CompanionType type;
	public CSkillData skill;
	public Sprite illust;

	[Header("수치")]
	public StatBlock baseStat;
	[Tooltip("등급별 스킬 수치 증가율 (레벨당")]
	public float skillGrowthRate = 0.05f;
	#endregion

}
