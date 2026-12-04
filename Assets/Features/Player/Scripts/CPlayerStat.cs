using System;
using UnityEngine;

public class CPlayerStat : MonoBehaviour
{
	#region Inspector
	[Header("Base Stat")]
	[SerializeField] private CombatStatData _baseStat;
	#endregion

	#region Fields
	private CombatStatData _goldUpgradeStat;
	private CombatStatData _weaponStat;
	private CombatStatData _flatBuffStat;
	private StatPercentData _percentBuffStat;
	private CombatStatData _finalStat;
	#endregion

	#region Properties
	public CombatStatData FinalStat => _finalStat;
	#endregion

	public event Action<CombatStatData> OnStatRecalculated;

    private void Awake()
    {
        Recalculate();
    }

	public void SetGoldUpgradeStat(CombatStatData stat)
	{
		_goldUpgradeStat = stat;
        Recalculate();
    }

	public void SetWeaponStat(CombatStatData stat)
	{
		_weaponStat = stat;
        Recalculate();
    }

	public void SetBuffStat(CombatStatData flatStat, StatPercentData percentStat)
	{
		_flatBuffStat = flatStat;
		_percentBuffStat = percentStat;
		Recalculate();
	}

	private void Recalculate()
	{
		// 기본 + 골드 강화 + 무기 + 고정 버프
		CombatStatData sum = _baseStat + _goldUpgradeStat + _weaponStat + _flatBuffStat;

		sum.MaxHp *= 1.0f + _percentBuffStat.MaxHpPercent;
		sum.HpRegen *= 1.0f + _percentBuffStat.HpRegenPercent;
		sum.Attack *= 1.0f + _percentBuffStat.AttackPercent;
		sum.AttackSpeed *= 1.0f + _percentBuffStat.AttackSpeedPercent;
		//TODO
		sum.Defense *= 1.0f + _percentBuffStat.DefensePercent;

		sum.MaxHp = Mathf.Max(1.0f, sum.MaxHp);
		sum.AttackSpeed = Mathf.Max(0.1f, sum.AttackSpeed);
		sum.CritChance = Mathf.Clamp01(sum.CritChance);
		sum.CritDamageMultiplier = Mathf.Max(1.0f, sum.CritDamageMultiplier);

		_finalStat = sum;
		OnStatRecalculated?.Invoke(_finalStat);
    }
}
