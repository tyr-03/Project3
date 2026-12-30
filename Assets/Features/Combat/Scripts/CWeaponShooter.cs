using System;
using UnityEngine;

public class CWeaponShooter : MonoBehaviour
{
	#region Inspector
	[Header("Weapon Setup")]
	[SerializeField] private Transform _muzzlePoint;
	[SerializeField] private float _maxRange = 25.0f;
	[SerializeField] private float _aimHeightOffset = 1.0f;

	[Header("Animation")]
	[SerializeField] private Animator _weaponAnimator;

	// 발사 방식 (장착 총기가 있으면 SetWeapon으로 덮어씀. 동료 / 총기 없음은 Single 1배)
	[Header("Fire Pattern")]
	[SerializeField] private FirePattern _firePattern = FirePattern.Single;
	[Tooltip("최종 연사 속도 = AttackSpeed x 이 배율")]
	[SerializeField] private float _fireRateMultiplier = 1.0f;

	[Header("Spread (Shotgun)")]
	[SerializeField] private int _spreadCount = 5;
	[SerializeField] private float _spreadAngle = 30.0f;
	#endregion

	#region Fields
	private static readonly int _animFireHash = Animator.StringToHash("Fire");

	private CCombatManager _combatManager;
	private CObjectPool<CProjectile> _projectilePool;
	private CombatStatData _shooterStat;
	private float _fireTimer;
	private bool _canFire;
	private float _projectileSpeed;	// 장착 총기의 발사 속도 (0이면 총알 프리팹 기본 속도)
	private GunType _ammoType = GunType.Pistol;	// [총별 총알 모양] 장착 총기의 종류

	// [동료 대상 우선순위] 바깥에서 넘긴 대상 고르기 (발사 지점, 사거리 → 대상). 없으면 기존처럼 가장 가까운 적
	private Func<Vector3, float, IDamageable> _targetSelector;
    #endregion

	#region Properties
	public FirePattern CurrentFirePattern => _firePattern;
	public float FireRateMultiplier => _fireRateMultiplier;
	public float ProjectileSpeed => _projectileSpeed;
	public GunType AmmoType => _ammoType;	// [총알 경직] 적이 총 종류별 경직 시간을 고를 때 읽는다
	#endregion

	public event Action OnFired;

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
			_combatManager.RegisterShooter(this);
		}
    }

    private void OnDisable()
    {
		if (_combatManager != null)
		{
			_combatManager.UnregisterShooter(this);
		}
    }

    public void Initalize
	(
		CCombatManager combatManager,
		CObjectPool<CProjectile> projectilePool,
		CombatStatData initialStat
	)
	{
		if (_combatManager != null && _combatManager != combatManager)
		{
			_combatManager.UnregisterShooter(this);
		}
		
		_combatManager = combatManager;
		_projectilePool = projectilePool;
		_shooterStat = initialStat;
		_fireTimer = 0.0f;

		if (_combatManager != null)
		{
			_combatManager.RegisterShooter(this);
		}
		else
		{
			_canFire = false;
		}
	}

	public void UpdateShooterStat(CombatStatData stat)
	{
		_shooterStat = stat;
	}

	/// <summary>
	/// 장착 총기의 발사 방식 / 연사 배율 / 발사 속도(총알이 날아가는 속도) 적용 (총기 교체 시 호출)
	/// projectileSpeed가 0이면 총알 프리팹의 기본 속도를 쓴다. ammoType은 총알 모양만 바꾼다.
	/// </summary>
	public void SetWeapon(FirePattern firePattern, float fireRateMultiplier, float projectileSpeed = 0.0f, GunType ammoType = GunType.Pistol)
	{
		_firePattern = firePattern;
		_fireRateMultiplier = Mathf.Max(0.05f, fireRateMultiplier);
		_projectileSpeed = Mathf.Max(0.0f, projectileSpeed);
		_ammoType = ammoType;
	}

	public void SetWeaponVisual(Animator weaponAnimator, Transform muzzlePoint = null)
	{
		_weaponAnimator = weaponAnimator;

		if (muzzlePoint != null)
		{
			_muzzlePoint = muzzlePoint;
		}
	}

	public void SetCanFire(bool canFire)
	{
		_canFire = canFire;
	}

	/// <summary>
	/// [동료 대상 우선순위] 대상을 고르는 함수를 바꾼다. null이면 기존처럼 가장 가까운 적 (주인공은 쓰지 않음)
	/// </summary>
	public void SetTargetSelector(Func<Vector3, float, IDamageable> targetSelector)
	{
		_targetSelector = targetSelector;
	}

    private void Update()
    {
		if (!_canFire || _combatManager == null || _projectilePool == null)
		{
			return;
		}

		_fireTimer += Time.deltaTime;
		float fireRate = Mathf.Max(0.1f, _shooterStat.AttackSpeed) * _fireRateMultiplier;
		float fireInterval = 1.0f / fireRate;

		if (_fireTimer < fireInterval)
		{
			return;
		}

		IDamageable target = _targetSelector != null ? _targetSelector(_muzzlePoint.position, _maxRange) : _combatManager.GetCachedNearestEnemy(_maxRange);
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

		if (_firePattern == FirePattern.Spread)
		{
			FireSpread(direction);
		}
		else
		{
			FireProjectile(direction);
		}

		PlayFireAnimation();
		OnFired?.Invoke();
	}

	private void PlayFireAnimation()
	{
		if (_weaponAnimator == null || !_weaponAnimator.isActiveAndEnabled)
		{
			return;
		}

		_weaponAnimator.ResetTrigger(_animFireHash);
		_weaponAnimator.SetTrigger(_animFireHash);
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
		projectile.SetSpeed(_projectileSpeed);

		// [총별 총알 모양] 총 종류에 맞는 총알 모델과 꼬리 적용
		if (projectile.TryGetComponent(out CProjectileAmmoVisual ammoVisual))
		{
			ammoVisual.Apply(_ammoType, _projectileSpeed);
		}
	}
}
