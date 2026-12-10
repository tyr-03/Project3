using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 총알이 너무 빠를 때 터널링 현상이 일어날 수 있어 물리 콜라이더 대신 스윕 검사 하는 방식으로 진행
/// </summary>
public class CProjectile : MonoBehaviour, IPoolable
{
	#region Inspector
	[Header("Movement & Hit")]
	[SerializeField] private float _speed = 30.0f;
	[SerializeField] private float _maxLifeTime = 3.0f;
	[SerializeField] private float _hitRadius = 0.15f;
	[SerializeField] private LayerMask _targetLayerMask;
	#endregion

	#region Fields
	private static readonly RaycastHit[] _hitBuffer = new RaycastHit[16];

	private CDamagePipeline _pipeline;
	private DamageContext _baseContext;
	private Action<CProjectile> _returnToPool;
	private Vector3 _direction;
	private int _remainingPenetration;
	private float _elapsedTime;
	private float _lifeTime;
	private bool _isActive;

	private readonly HashSet<IDamageable> _hitTargets = new HashSet<IDamageable>();
	#endregion

	public void Launch
	(
		CDamagePipeline pipeline,
		in DamageContext context,
		Vector3 direction,
		int penetrationCount,
		Action<CProjectile> returnToPool
	)
	{
		_pipeline = pipeline;
		_baseContext = context;
		_direction = direction.normalized;
		_remainingPenetration = Mathf.Max(0, penetrationCount);
		_returnToPool = returnToPool;
		_elapsedTime = 0.0f;
		_lifeTime = _maxLifeTime;
		_hitTargets.Clear();
		_isActive = true;

		transform.forward = _direction;
	}

	/// <summary>
	/// Launch 직후 호출하면 이번 발사에 한해 최대 비행 거리를 제한한다. (화염방사기처럼 사거리가 짧은 탄)
	/// 기본 수명(_maxLifeTime)보다 길게는 늘리지 않으며, 다음 Launch 때 기본값으로 돌아간다.
	/// </summary>
	public void SetMaxDistance(float distance)
	{
		if (distance <= 0.0f || _speed <= 0.0f)
		{
			return;
		}

		_lifeTime = Mathf.Min(_maxLifeTime, distance / _speed);
	}

	public void OnSpawnedFromPool()
	{
		_hitTargets.Clear();
		_elapsedTime = 0.0f;
	}

	public void OnReturnedToPool()
	{
		_isActive = false;
		_hitTargets.Clear();
		_returnToPool = null;
	}

    private void Update()
    {
        if (!_isActive)
		{
			return;
		}

		float stepDistance = _speed * Time.deltaTime;
		Vector3 currentPos = transform.position;

		if (ProcessSweepHits(currentPos, stepDistance))
		{
			return;
		}

		transform.position = currentPos + (_direction * stepDistance);
		_elapsedTime += Time.deltaTime;

		if (_elapsedTime >= _lifeTime)
		{
			Release();
		}
    }

	private bool ProcessSweepHits(Vector3 origin, float distance)
	{
		int hitCount = Physics.SphereCastNonAlloc
		(
			origin,
			_hitRadius,
			_direction,
			_hitBuffer,
			distance,
			_targetLayerMask,
			QueryTriggerInteraction.Collide
		);

		if (hitCount <= 0)
		{
			return false;
		}

		SortHitsByDistance(hitCount);

		for (int i = 0; i < hitCount; i++)
		{
			Collider hitCollider = _hitBuffer[i].collider;
			IDamageable target = hitCollider.GetComponentInParent<IDamageable>();

			if (target == null || !target.IsAlive || _hitTargets.Contains(target))
			{
				continue;
			}

			_hitTargets.Add(target);

			DamageContext hitContext = _baseContext;
			hitContext.Target = target;
			hitContext.HitPoint = _hitBuffer[i].point;
			_pipeline.Execute(ref hitContext);

			if (_isActive)
			{
				return true;
			}

			if (_remainingPenetration <= 0)
			{
				Release();
				return true;
			}

			_remainingPenetration--;
		}

		return false;
	}

	private void SortHitsByDistance(int count)
	{
		for (int i = 1; i < count; i++)
		{
			RaycastHit key = _hitBuffer[i];
			int j = i - 1;

			while (j >= 0 && _hitBuffer[j].distance > key.distance)
			{
				_hitBuffer[j + 1] = _hitBuffer[j];
				j--;
			}

			_hitBuffer[j + 1] = key;
		}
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
			gameObject.SetActive(false);
		}
	}
}
