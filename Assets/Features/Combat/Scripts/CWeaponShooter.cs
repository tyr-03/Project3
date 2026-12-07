using UnityEngine;

public class CWeaponShooter : MonoBehaviour
{
	#region Inspector
	[Header("Weapon Setup")]
	[SerializeField] private Transform _muzzlePoint;
	[SerializeField] private float _maxRange = 25.0f;
	#endregion

	#region Fields
	private CCombatManager _combatManager;
	private CObjectPool<CProjectile> _projectilePool;
	private CombatStatData _shooterStat;
	private float _fireTimer;
	private bool _canFire;
    #endregion

    private void Awake()
    {
		#region NullCheck
		if (_muzzlePoint == null)
		{
			Debug.LogError($"{gameObject.name}: Muzzle Transform이 비어 있습니다.");
			enabled = false;
			return;
		}
		#endregion
	}

	public void Initalize
	(
		CCombatManager combatManager,
		CObjectPool<CProjectile> projectilePool,
		CombatStatData initialStat
	)
	{
		_combatManager = combatManager;
		_projectilePool = projectilePool;
		_shooterStat = initialStat;
		_fireTimer = 0.0f;
		_canFire = true;
	}

	public void UpdateShooterStat(CombatStatData stat)
	{
		_shooterStat = stat;
	}

	public void SetCanFire(bool canFire)
	{
		_canFire = canFire;
	}

    private void Update()
    {
		if (!_canFire || _combatManager == null || _projectilePool == null)
		{
			return;
		}

		_fireTimer += Time.deltaTime;
		float fireInterval = 1.0f / Mathf.Max(0.1f, _shooterStat.AttackSpeed);

		if (_fireTimer < fireInterval)
		{
			return;
		}

		IDamageable target = _combatManager.GetCachedNearestEnemy(_maxRange);
		if (target == null)
		{
			return;
		}

		_fireTimer = 0.0f;
		FireAt(target);
	}

	private void FireAt(IDamageable target)
	{
		Vector3 direction = (target.Transform.position - _muzzlePoint.position).normalized;
		CProjectile projectile = _projectilePool.Get(_muzzlePoint.position, Quaternion.identity);

		DamageContext context = new DamageContext
		{
			Attacker = gameObject,
			SourceType = EDamageSourceType.Bullet,
			Tags = EDamageTag.CanCrit | EDamageTag.CanPierce,
			BaseDamage = _shooterStat.Attack,
			DamageMultiplier = 1.0f,
			CritChance = _shooterStat.CritChance,
			CritDamageMultiplier = _shooterStat.CritDamageMultiplier,
			ArmorPenetration = _shooterStat.ArmorPenetration
		};

		projectile.Launch
		(
			_combatManager.DamagePipeline,
			in context,
			direction,
			_shooterStat.Penetration,
			_projectilePool.Return
		);
	}
}
