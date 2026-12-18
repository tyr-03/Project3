using System;
using UnityEngine;

public class CEnemyController : MonoBehaviour, IDamageable, IPoolable, IStatusEffectTarget, ISlowable
{
    private enum EEnemyState
    {
        Spawn,
        Move,
        Attack,
        Dead
    }

    #region Inspector
    [Header("Visual Mount")]
    [SerializeField] private Transform _visualRoot;
    [SerializeField] private Animator _animator;
    [SerializeField] private Collider _hitCollider;

    [SerializeField] private bool _useAnimationAttackEvent;
    [SerializeField] private float _deathReturnDelay = 1.5f;
    #endregion

    #region Fields
    private static readonly int _animIsMovingHash = Animator.StringToHash("IsMoving");
    private static readonly int _animAttackHash = Animator.StringToHash("Attack");
    private static readonly int _animDieHash = Animator.StringToHash("Die");

    private CEnemyDataSO _data;
    private EnemyStatData _runtimeStat;
    private CDamagePipeline _pipeline;
    private IDamageable _playerTarget;
    private EEnemyState _state;

    private float _currentHp;
    private float _attackTimer;
    private float _deathTimer;
    private float _moveSpeedMultiplier = 1.0f;
    private bool _isStunned;
    private float _stunEndTime;
    private float _slowEndTime;
    private bool _isWaitingPoolReturn;
    #endregion

    #region Properties
    public bool IsAlive => _state != EEnemyState.Dead && _currentHp > 0.0f;
    public Transform Transform => transform;
    public CEnemyDataSO Data => _data;
    public EEnemyType EnemyType => _data != null ? _data.EnemyType : EEnemyType.Normal;
    public EnemyStatData RuntimeStat => _runtimeStat;
    public float CurrentHp => _currentHp;
    public float MaxHp => _runtimeStat.MaxHp;
    #endregion

    public event Action<CEnemyController> OnEnemyDied;
    public event Action<CEnemyController> OnReadyToReturnPool;
    public event Action<float, float> OnHpChanged;

    private void Awake()
    {
        if (_hitCollider == null)
        {
            TryGetComponent(out _hitCollider);
        }

        if (_animator == null)
        {
            _animator = GetComponentInChildren<Animator>();
        }

        if (_animator != null)
        {
            _animator.applyRootMotion = false;
        }
    }

    public void Initialize
    (
        CEnemyDataSO data,
        float statMultiplier,
        IDamageable playerTarget,
        CDamagePipeline pipeline
    )
    {
        _data = data;
        _runtimeStat = data.BaseStat.GetScaled(statMultiplier);
        _playerTarget = playerTarget;
        _pipeline = pipeline;

        _currentHp = _runtimeStat.MaxHp;
        _attackTimer = 0.0f;
        _deathTimer = 0.0f;
        _moveSpeedMultiplier = 1.0f;
        _isStunned = false;
        _isWaitingPoolReturn = false;
        _stunEndTime = 0.0f;
        _slowEndTime = 0.0f;

        if (_hitCollider != null)
        {
            _hitCollider.enabled = true;
        }

        ResetAnimatorState();
        SetState(EEnemyState.Move);
        OnHpChanged?.Invoke(_currentHp, _runtimeStat.MaxHp);
    }

    public void OnSpawnedFromPool()
    {
        _attackTimer = 0.0f;
        _deathTimer = 0.0f;
        _moveSpeedMultiplier = 1.0f;
        _isStunned = false;
        _isWaitingPoolReturn = false;
    }

    public void OnReturnedToPool()
    {
        _isWaitingPoolReturn = false;
        _state = EEnemyState.Dead;
        _playerTarget = null;
        OnEnemyDied = null;
        OnReadyToReturnPool = null;
        _stunEndTime = 0.0f;
        _slowEndTime = 0.0f;

        if (_hitCollider != null)
        {
            _hitCollider.enabled = false;
        }

        SetMovingAnimation(false);
    }

    private void Update()
    {
        if (_state == EEnemyState.Dead)
        {
            UpdateDeathTimer();
            return;
        }

        UpdateStatusEffects();

        if (!IsAlive || _isStunned || _playerTarget == null)
        {
            return;
        }

        switch (_state)
        {
            case EEnemyState.Move:
                UpdateMove();
                break;
            case EEnemyState.Attack:
                UpdateAttack();
                break;
        }
    }

    // [SK-04] 스턴 / 감속 만료 처리
    private void UpdateStatusEffects()
    {
        if (_isStunned && Time.time >= _stunEndTime)
        {
            _isStunned = false;
            SetState(EEnemyState.Move);
        }

        if (_moveSpeedMultiplier < 1.0f && Time.time >= _slowEndTime)
        {
            _moveSpeedMultiplier = 1.0f;
        }
    }

    private void UpdateDeathTimer()
    {
        if (!_isWaitingPoolReturn)
        {
            return;
        }

        _deathTimer += Time.deltaTime;
        if (_deathTimer >= _deathReturnDelay)
        {
            RequestReturnToPool();
        }
    }

    private void UpdateMove()
    {
        Vector3 toTarget = _playerTarget.Transform.position - transform.position;
        toTarget.y = 0.0f;
        float distance = toTarget.magnitude;

        if (distance <= _runtimeStat.AttackRange)
        {
            SetState(EEnemyState.Attack);
            return;
        }

        Vector3 dir = toTarget.normalized;
        float speed = _runtimeStat.MoveSpeed * _moveSpeedMultiplier;
        transform.position += dir * (speed * Time.deltaTime);
        transform.forward = dir;
    }

    private void UpdateAttack()
    {
        Vector3 toTarget = _playerTarget.Transform.position - transform.position;
        toTarget.y = 0.0f;

        if (toTarget.magnitude > _runtimeStat.AttackRange)
        {
            SetState(EEnemyState.Move);
            return;
        }

        _attackTimer += Time.deltaTime;
        float interval = 1.0f / Mathf.Max(0.1f, _runtimeStat.AttackSpeed);

        if (_attackTimer >= interval)
        {
            _attackTimer = 0.0f;
            TriggerAttack();
        }
    }

    private void TriggerAttack()
    {
        if (_animator != null)
        {
            _animator.SetTrigger(_animAttackHash);
        }

        if (!_useAnimationAttackEvent || _animator == null)
        {
            ExecuteAttackDamage();
        }
    }

    public void OnAttackHitAnimationEvent()
    {
        if (!IsAlive || _state != EEnemyState.Attack)
        {
            return;
        }

        ExecuteAttackDamage();
    }

    private void ExecuteAttackDamage()
    {
        if (_playerTarget == null || !_playerTarget.IsAlive)
        {
            return;
        }

        DamageContext context = new DamageContext
        {
            Attacker = gameObject,
            Target = _playerTarget,
            SourceType = EDamageSourceType.EnemyAttack,
            Tags = EDamageTag.None,
            BaseDamage = _runtimeStat.Attack,
            DamageMultiplier = 1.0f,
            HitPoint = _playerTarget.Transform.position
        };

        _pipeline.Execute(ref context);
    }

    public void ApplyDamage(in DamageContext context)
    {
        if (!IsAlive)
        {
            return;
        }

        _currentHp = Mathf.Max(0.0f, _currentHp - context.FinalDamage);
        OnHpChanged?.Invoke(_currentHp, _runtimeStat.MaxHp);

        if (_currentHp <= 0.0f)
        {
            Die();
        }
    }

    public void ApplyKnockback(Vector3 direction, float distance)
    {
        if (!IsAlive)
        {
            return;
        }

        direction.y = 0.0f;
        if (direction.sqrMagnitude > 0.0001f)
        {
            transform.position += direction.normalized * distance;
        }

        if (!_isStunned)
        {
            SetState(EEnemyState.Move);
        }
    }

    // [SK-04] 에스퍼 스턴: duration 동안 이동/공격 정지. 겹치면 더 긴 쪽으로 연장
    public void ApplyStun(float duration)
    {
        if (!IsAlive || duration <= 0.0f)
        {
            return;
        }

        _stunEndTime = _isStunned ? Mathf.Max(_stunEndTime, Time.time + duration) : Time.time + duration;
        _isStunned = true;
        SetMovingAnimation(false);
    }

    // [SK-04] 에스퍼 중력: duration 동안 이동속도를 ratio만큼 감소. 겹치면 더 강한 감속 우선, 시간은 연장
    public void ApplySlow(float ratio, float duration)
    {
        if (!IsAlive || duration <= 0.0f)
        {
            return;
        }

        float multiplier = 1.0f - Mathf.Clamp01(ratio);
        bool isActive = _moveSpeedMultiplier < 1.0f && Time.time < _slowEndTime;

        _moveSpeedMultiplier = isActive ? Mathf.Min(_moveSpeedMultiplier, multiplier) : multiplier;
        _slowEndTime = isActive ? Mathf.Max(_slowEndTime, Time.time + duration) : Time.time + duration;
    }

    private void ResetAnimatorState()
    {
        if (_animator == null)
        {
            return;
        }

        _animator.Rebind();
        _animator.Update(0.0f);
    }

    private void SetState(EEnemyState nextState)
    {
        _state = nextState;
        SetMovingAnimation(_state == EEnemyState.Move);
    }

    private void SetMovingAnimation(bool isMoving)
    {
        if (_animator != null)
        {
            _animator.SetBool(_animIsMovingHash, isMoving);
        }
    }

    private void Die()
    {
        _state = EEnemyState.Dead;
        _isWaitingPoolReturn = true;
        _deathTimer = 0.0f;

        if (_hitCollider != null)
        {
            _hitCollider.enabled = false;
        }

        SetMovingAnimation(false);

        if (_animator != null)
        {
            _animator.SetTrigger(_animDieHash);
        }

        OnEnemyDied?.Invoke(this);

        if (_isWaitingPoolReturn && (_animator == null || _deathReturnDelay <= 0.0f))
        {
            RequestReturnToPool();
        }
    }

    private void RequestReturnToPool()
    {
        if (!_isWaitingPoolReturn)
        {
            return;
        }

        _isWaitingPoolReturn = false;
        OnReadyToReturnPool?.Invoke(this);
    }
}
