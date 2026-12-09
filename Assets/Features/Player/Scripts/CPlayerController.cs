using System;
using UnityEngine;

public class CPlayerController : MonoBehaviour, IDamageable
{
	#region Inspector
	[Header("References")]
	[SerializeField] private CPlayerStat _playerStat;
	[SerializeField] private CWeaponShooter _weaponShooter;
	#endregion

	#region Fields
	private float _currentHp;
	private float _currentShield;
	private bool _isInvincible;
	private bool _hasRevive;
	#endregion

	#region Properties
	public bool IsAlive => _currentHp > 0.0f;
	public Transform Transform => transform;
	public float CurrentHp => _currentHp;
	public float CurrentShield => _currentShield;
	#endregion

	public event Action<float, float> OnHpChanged;
	public event Action<float> OnShieldChanged;
	public event Action OnDeath;

    private void Awake()
    {
		#region NullCheck
		if (_playerStat == null || _weaponShooter == null)
		{
			Debug.LogError($"{gameObject.name}: 필수 컴포넌트가 연결되지 않았습니다.");
			enabled = false;
			return;
		}
		#endregion
	}

    private void OnEnable()
    {
		_playerStat.OnStatRecalculated += HandleStatRecalculated;
    }

    private void OnDisable()
    {
        _playerStat.OnStatRecalculated -= HandleStatRecalculated;
    }

    private void Update()
    {
        if (!IsAlive)
		{
			return;
		}

		float regen = _playerStat.FinalStat.HpRegen;
		if (regen > 0.0f && _currentHp < _playerStat.FinalStat.MaxHp)
		{
			Heal(regen * Time.deltaTime);
		}
    }

	public void ResetForStage()
	{
		_currentHp = _playerStat.FinalStat.MaxHp;
		_currentShield = 0.0f;
		_isInvincible = false;

		OnHpChanged?.Invoke(_currentHp, _playerStat.FinalStat.MaxHp);
		OnShieldChanged?.Invoke(_currentShield);

		// [SK-03] 힐러 부활 스테이지당 횟수 초기화
		if (TryGetComponent(out CSkillStatusReceiver skillStatus))
		{
			skillStatus.ResetForStage();
		}
	}

	public void ApplyDamage(in DamageContext context)
	{
		if (!IsAlive || _isInvincible)
		{
			return;
		}

		float remainingDamage = context.FinalDamage;

		// 쉴드 우선 참가 로직 생성
		if ((context.Tags & EDamageTag.IgnoreShield) == 0 && _currentShield > 0.0f)
		{
			float absorbed = Mathf.Min(_currentShield, remainingDamage);
			_currentShield -= absorbed;
			remainingDamage -= absorbed;
			OnShieldChanged?.Invoke(_currentShield);
		}

		if (remainingDamage > 0.0f)
		{
			_currentHp = Mathf.Max(0.0f, _currentHp - remainingDamage);
			OnHpChanged?.Invoke(_currentHp, _playerStat.FinalStat.MaxHp);
		}

		if (_currentHp <= 0.0f)
		{
			HandleFatalDamage();
		}
	}

	public void Heal(float amount)
	{
		if (!IsAlive || amount <= 0.0f)
		{
			return;
		}

		float maxHp = _playerStat.FinalStat.MaxHp;
		if (_currentHp >= maxHp)
		{
			return;
		}

		_currentHp = Mathf.Min(maxHp, _currentHp + amount);
		OnHpChanged?.Invoke(_currentHp, maxHp);
	}

	public void AddShield(float amount)
	{
		if (amount <= 0.0f)
		{
			return;
		}

		_currentShield += amount;
		OnShieldChanged?.Invoke(_currentShield);
	}

	public void SetInvincible(bool isInvincible)
	{
		_isInvincible = isInvincible;
	}

	public void GrantRevive()
	{
		_hasRevive = true;
	}

	private void HandleFatalDamage()
	{
		// [SK-03] 힐러 ★5 부활: 체력 비율만큼 부활 (스테이지당 횟수는 CSkillStatusReceiver가 관리)
		if (TryGetComponent(out CSkillStatusReceiver skillStatus) && skillStatus.TryConsumeRevive())
		{
			_currentHp = _playerStat.FinalStat.MaxHp * skillStatus.ReviveHpRatio;
			OnHpChanged?.Invoke(_currentHp, _playerStat.FinalStat.MaxHp);
			return;
		}

		if (_hasRevive)
		{
			_hasRevive = false;
			_currentHp = _playerStat.FinalStat.MaxHp * 0.5f;
			OnHpChanged?.Invoke(_currentHp, _playerStat.FinalStat.MaxHp);
			return;
		}

		OnDeath?.Invoke();
	}

	private void HandleStatRecalculated(CombatStatData stat)
	{
		// 총 스텟 추가
		_weaponShooter.UpdateShooterStat(stat);
	}
}
