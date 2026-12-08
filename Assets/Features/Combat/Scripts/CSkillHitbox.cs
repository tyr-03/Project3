using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 동료의 즉발 광역, 지속 웨이브, 장판 데미지 와 같은 영역 판정 코드
/// </summary>
public class CSkillHitbox : MonoBehaviour, IPoolable
{
	#region Inspector
	[Header("Detection")]
	[SerializeField] private LayerMask _targetLayerMask;
	#endregion

	#region Fields
	private static readonly Collider[] _overlapBuffer = new Collider[64];

	private Collider _shapeCollider;
	private CDamagePipeline _pipeline;
	private DamageContext _baseContext;
	private Action<CSkillHitbox> _returnToPool;

	private float _duration;
	private float _tickInterval;
	private float _elapsedDuration;
	private float _tickTimer;
	private bool _isActive;

	// 중복 피격 방지용
	private readonly HashSet<IDamageable> _alreadyHitOnce = new HashSet<IDamageable>();
	// 다중 콜라이더 중복 타격 방지
	private readonly HashSet<IDamageable> _uniqueTargetsThisTick = new HashSet<IDamageable>();
	private readonly List<IDamageable> _tickTargetBuffer = new List<IDamageable>(32);
	#endregion

	public event Action<IDamageable, Vector3> OnSkillHitTarget;

    private void Awake()
    {
		#region NullCheck
		if (!TryGetComponent(out _shapeCollider))
		{
			Debug.LogError($"{gameObject.name}: 영역 판정용 Collider(Sphere/Box/Capsule)가 필요합니다.");
			enabled = false;
			return;
		}
		#endregion

		_shapeCollider.enabled = false;
	}

	public void Activate
	(
		CDamagePipeline pipeline,
		in DamageContext context,
		float duration,
		float tickInterval = 0.0f,
		bool applyImmediateTick = true,
		Action<CSkillHitbox> returnToPool = null
	)
	{
		_pipeline = pipeline;
		_baseContext = context;
		_duration = duration;
		_tickInterval = tickInterval;
		_returnToPool = returnToPool;

		_elapsedDuration = 0.0f;
		_tickTimer = 0.0f;
		_alreadyHitOnce.Clear();
		_isActive = true;

		gameObject.SetActive(true);

		if (_tickInterval <= 0.0f)
		{
			ExecuteOnceScan();
			if (_duration <= 0.0f)
			{
				Release();
			}
		}
		else if (applyImmediateTick)
		{
			ExecuteDotTick();
		}
	}

	public void OnSpawnedFromPool()
	{
		_alreadyHitOnce.Clear();
		_elapsedDuration = 0.0f;
		_tickTimer = 0.0f;
	}

	public void OnReturnedToPool()
	{
		_isActive = false;
		_alreadyHitOnce.Clear();
		_uniqueTargetsThisTick.Clear();
		_tickTargetBuffer.Clear();
		_returnToPool = null;
		OnSkillHitTarget = null;
	}

    private void Update()
    {
        if (!_isActive)
		{
			return;
		}

		_elapsedDuration += Time.deltaTime;

		if (_elapsedDuration >= _duration)
		{
			Release();
			return;
		}

		if (_tickTimer <= 0.0f)
		{
			ExecuteOnceScan();
			return;
		}

		_tickTimer += Time.deltaTime;
		if (_tickTimer >= _tickInterval)
		{
			_tickTimer -= _tickInterval;
			ExecuteDotTick();
		}
    }

    private void ExecuteOnceScan()
	{
		CollectTargetsInShape();

		for (int i = 0; i < _tickTargetBuffer.Count; i++)
		{
			IDamageable target = _tickTargetBuffer[i];
			if (!target.IsAlive || !_alreadyHitOnce.Add(target))
			{
				continue;
			}

			ExecuteHit(target);
		}
	}

	private void ExecuteDotTick()
	{
		CollectTargetsInShape();

		for (int i = 0; i < _tickTargetBuffer.Count; i++)
		{
			IDamageable target = _tickTargetBuffer[i];
			if (!target.IsAlive)
			{
				continue;
			}

			ExecuteHit(target);
		}
	}

	private void CollectTargetsInShape()
	{
		int hitCount = OverlapShapeNonAlloc();

		_uniqueTargetsThisTick.Clear();
		_tickTargetBuffer.Clear();

		for (int i = 0; i < hitCount; i++)
		{
			Collider hitCollider = _overlapBuffer[i];
			if (hitCollider == null)
			{
				continue;
			}

			IDamageable target = hitCollider.GetComponentInParent<IDamageable>();
			if (target == null || !target.IsAlive)
			{
				continue;
			}

			if (_uniqueTargetsThisTick.Add(target))
			{
				_tickTargetBuffer.Add(target);
			}
		}
	}

	private int OverlapShapeNonAlloc()
	{
		Vector3 lossyScale = transform.lossyScale;

		if (_shapeCollider is SphereCollider sphere)
		{
			Vector3 center = transform.TransformPoint(sphere.center);
			float maxScale = Mathf.Max
			(
				Mathf.Abs(lossyScale.x),
				Mathf.Max(Mathf.Abs(lossyScale.y), Mathf.Abs(lossyScale.z))
			);

			return Physics.OverlapSphereNonAlloc
			(
				center,
				sphere.radius * maxScale,
				_overlapBuffer,
				_targetLayerMask,
				QueryTriggerInteraction.Collide
			);
		}

		if (_shapeCollider is BoxCollider box)
		{
			Vector3 center = transform.TransformPoint(box.center);
			Vector3 halfExtents = new Vector3
			(
				Mathf.Abs(box.size.x * lossyScale.x),
				Mathf.Abs(box.size.y * lossyScale.y),
				Mathf.Abs(box.size.z * lossyScale.z)
			) * 0.5f;

			return Physics.OverlapBoxNonAlloc
			(
				center,
				halfExtents,
				_overlapBuffer,
				transform.rotation,
				_targetLayerMask,
				QueryTriggerInteraction.Collide
			);
		}

		if (_shapeCollider is CapsuleCollider capsule)
		{
			GetCapsuleWorldPoints(capsule, lossyScale, out Vector3 point0, out Vector3 point1, out float radius);
			return Physics.OverlapCapsuleNonAlloc
			(
				point0,
				point1,
				radius,
				_overlapBuffer,
				_targetLayerMask,
				QueryTriggerInteraction.Collide
			);
		}

		return 0;
	}

	private void GetCapsuleWorldPoints
	(
		CapsuleCollider capsule,
		Vector3 lossyScale,
		out Vector3 point0,
		out Vector3 point1,
		out float worldRadus
	)
	{
		Vector3 center = transform.TransformPoint(capsule.center);
		Vector3 axis;
		float axisScale;
		float radiusScale;

		switch (capsule.direction)
		{
			// x축
			case 0:
				axis = transform.right;
				axisScale = Mathf.Abs(lossyScale.x);
				radiusScale = Math.Max(Mathf.Abs(lossyScale.y), Math.Abs(lossyScale.z));
				break;
			
			// z축
			case 2:
				axis = transform.forward;
				axisScale = MathF.Abs(lossyScale.z);
				radiusScale = MathF.Max(MathF.Abs(lossyScale.x), MathF.Abs(lossyScale.y));
				break;

			// y축
			default:
				axis = transform.up;
				axisScale = MathF.Abs(lossyScale.y);
				radiusScale = MathF.Max(MathF.Abs(lossyScale.x), Mathf.Abs(lossyScale.z));
				break;
		}

		worldRadus = capsule.radius * radiusScale;
		float halfCylinder = MathF.Max(0.0f, (capsule.height * axisScale * 0.5f) - worldRadus);
		point0 = center + (axis * halfCylinder);
		point1 = center - (axis * halfCylinder);
	}

	private void ExecuteHit(IDamageable target)
	{
		DamageContext hitContext = _baseContext;
		hitContext.Target = target;
		hitContext.HitPoint = target.Transform.position;

		_pipeline.Execute(ref hitContext);
		OnSkillHitTarget?.Invoke(target, hitContext.HitPoint);
	}

	private void Release()
	{
		_isActive = false;

		if (_returnToPool != null)
		{
			_returnToPool.Invoke(this);
		}
		else
		{
			OnReturnedToPool();
			gameObject.SetActive(false);
		}
	}
}
