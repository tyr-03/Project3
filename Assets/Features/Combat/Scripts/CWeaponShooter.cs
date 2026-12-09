using UnityEngine;

public class CWeaponShooter : MonoBehaviour
{
	#region Inspector
	[Header("Weapon Setup")]
	[SerializeField] private Transform _muzzlePoint;
	[SerializeField] private float _maxRange = 25.0f;
	[SerializeField] private float _aimHeightOffset = 1.0f;

	// 발사 방식 (장착 총기가 있으면 SetWeapon으로 덮어씀. 동료 / 총기 없음은 Single 1배)
	[Header("Fire Pattern")]
	[SerializeField] private FirePattern _firePattern = FirePattern.Single;
	[Tooltip("최종 연사 속도 = AttackSpeed x 이 배율")]
	[SerializeField] private float _fireRateMultiplier = 1.0f;

	[Header("Burst (SMG)")]
	[SerializeField] private int _burstCount = 3;
	[SerializeField] private float _burstInterval = 0.08f;

	[Header("Spread (Shotgun)")]
	[SerializeField] private int _spreadCount = 5;
	[SerializeField] private float _spreadAngle = 30.0f;

	[Header("Stream (FlameThrower)")]
	[Tooltip("이 거리 안에 적이 들어와야 분사")]
	[SerializeField] private float _streamRange = 8.0f;
	[SerializeField] private float _streamJitterAngle = 8.0f;
	#endregion

	#region Fields
	private CCombatManager _combatManager;
	private CObjectPool<CProjectile> _projectilePool;
	private CombatStatData _shooterStat;
	private float _fireTimer;
	private bool _canFire;

	private int _burstRemaining;
	private float _burstTimer;
    #endregion

	#region Properties
	public FirePattern CurrentFirePattern => _firePattern;
	public float FireRateMultiplier => _fireRateMultiplier;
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

    private void OnEnable()
    {
        if (_combatManager != null)
		{
			
		}
    }

    private void OnDisable()
    {
		_burstRemaining = 0;

		if (_combatManager != null)
		{

		}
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
		_burstRemaining = 0;
		_canFire = true;
	}

	public void UpdateShooterStat(CombatStatData stat)
	{
		_shooterStat = stat;
	}

	/// <summary>
	/// 장착 총기의 발사 방식 / 연사 배율 적용 (총기 교체 시 호출)
	/// </summary>
	public void SetWeapon(FirePattern firePattern, float fireRateMultiplier)
	{
		_firePattern = firePattern;
		_fireRateMultiplier = Mathf.Max(0.05f, fireRateMultiplier);
		_burstRemaining = 0;
	}

	public void SetCanFire(bool canFire)
	{
		_canFire = canFire;

		if (!canFire)
		{
			_burstRemaining = 0;
		}
	}

    private void Update()
    {
		if (!_canFire || _combatManager == null || _projectilePool == null)
		{
			return;
		}

		// 점사 중이면 남은 탄을 짧은 간격으로 이어서 발사
		if (_burstRemaining > 0)
		{
			UpdateBurst();
			return;
		}

		_fireTimer += Time.deltaTime;
		float fireRate = Mathf.Max(0.1f, _shooterStat.AttackSpeed) * _fireRateMultiplier;
		float fireInterval = 1.0f / fireRate;

		if (_fireTimer < fireInterval)
		{
			return;
		}

		float range = _firePattern == FirePattern.Stream ? Mathf.Min(_maxRange, _streamRange) : _maxRange;
		IDamageable target = _combatManager.GetCachedNearestEnemy(range);
		if (target == null)
		{
			return;
		}

		_fireTimer = 0.0f;
		FireByPattern(target);
	}

	private void FireByPattern(IDamageable target)
	{
		Vector3 direction = GetDirectionTo(target);

		switch (_firePattern)
		{
			case FirePattern.Burst:
				FireProjectile(direction);
				_burstRemaining = Mathf.Max(0, _burstCount - 1);
				_burstTimer = 0.0f;
				break;

			case FirePattern.Spread:
				FireSpread(direction);
				break;

			case FirePattern.Stream:
				float jitter = Random.Range(-_streamJitterAngle, _streamJitterAngle);
				FireProjectile(Quaternion.AngleAxis(jitter, Vector3.up) * direction, _streamRange);
				break;

			default:
				FireProjectile(direction);
				break;
		}
	}

	private void UpdateBurst()
	{
		_burstTimer += Time.deltaTime;

		if (_burstTimer < _burstInterval)
		{
			return;
		}

		_burstTimer = 0.0f;

		IDamageable target = _combatManager.GetCachedNearestEnemy(_maxRange);
		if (target == null)
		{
			_burstRemaining = 0;
			return;
		}

		FireProjectile(GetDirectionTo(target));
		_burstRemaining--;
	}

	private void FireSpread(Vector3 centerDirection)
	{
		int count = Mathf.Max(1, _spreadCount);

		if (count == 1)
		{
			FireProjectile(centerDirection);
			return;
		}

		float step = _spreadAngle / (count - 1);
		float start = -_spreadAngle * 0.5f;

		for (int i = 0; i < count; i++)
		{
			FireProjectile(Quaternion.AngleAxis(start + step * i, Vector3.up) * centerDirection);
		}
	}

	private Vector3 GetDirectionTo(IDamageable target)
	{
		Vector3 targetPosition = target.Transform.position + (Vector3.up * _aimHeightOffset);
		return (targetPosition - _muzzlePoint.position).normalized;
	}

	// maxDistance > 0 이면 그 거리만큼만 날아가고 사라짐 (화염방사기)
	private void FireProjectile(Vector3 direction, float maxDistance = 0.0f)
	{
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

		if (maxDistance > 0.0f)
		{
			projectile.SetMaxDistance(maxDistance);
		}
	}
}
