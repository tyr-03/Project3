using System;
using UnityEngine;

public class CEnemyController : MonoBehaviour, IDamageable, IPoolable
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
    #endregion

    #region Fields
    private CEnemyDataSO _data;
    private EnemyStatData _runtimeStat;
    private CDamagePipeline _pipeline;
    private IDamageable _playerTarget;
    private EEnemyState _state;

    private float _currentHp;
    private float _attackTimer;
    private float _moveSpeedMultiplier = 1.0f;
    private bool _isStunned;
    #endregion

    #region Properties
    public bool IsAlive => _state != EEnemyState.Dead && _currentHp > 0.0f;
    public Transform Transform => transform;
    public CEnemyDataSO Data => _data;
    public EnemyStatData RuntimeStat => _runtimeStat;
    #endregion

    public event Action<CEnemyController> OnEnemyDied;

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
        _moveSpeedMultiplier = 1.0f;
        _isStunned = false;
        _state = EEnemyState.Move;
    }

    public void OnSpawnedFromPool()
    {
        _attackTimer = 0.0f;
        _moveSpeedMultiplier = 1.0f;
        _isStunned = false;
    }

    public void OnReturnedToPool()
    {
        _state = EEnemyState.Dead;
        _playerTarget = null;
        OnEnemyDied = null;
    }

    private void Update()
    {
        if (!IsAlive | _isStunned || _playerTarget == null)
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

    private void UpdateMove()
    {
        Vector3 toTarget = _playerTarget.Transform.position - transform.position;
        float distance = toTarget.magnitude;

        if (distance <= _runtimeStat.AttackRange)
        {
            _state = EEnemyState.Attack;
            return;
        }

        Vector3 dir = toTarget.normalized;
        float speed = _runtimeStat.MoveSpeed * _moveSpeedMultiplier;
        transform.position += dir * (speed * Time.deltaTime);
        transform.forward = dir;
    }

    private void UpdateAttack()
    {
        float distance = Vector3.Distance(transform.position, _playerTarget.Transform.position);
        if (distance > _runtimeStat.AttackRange)
        {
            _state = EEnemyState.Move;
            return;
        }

        _attackTimer += Time.deltaTime;
        float interval = 1.0f / Mathf.Max(0.1f, _runtimeStat.AttackSpeed);

        if (_attackTimer >= interval)
        {
            _attackTimer = 0.0f;
            PerformAttack();
        }
    }

    private void PerformAttack()
    {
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

        _currentHp -= context.FinalDamage;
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

        transform.position += direction.normalized * distance;
        _state = EEnemyState.Move;
    }

    private void Die()
    {
        _state = EEnemyState.Dead;
        OnEnemyDied?.Invoke(this);
    }
}
