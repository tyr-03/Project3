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

    [Header("Attack Distance Tuning")]
    [SerializeField] private float _attackDistanceBonus = 0.8f;
    // 좀비들이 한 줄로 겹치지 않게 하도록 랜덤 정지 거리 구현
    [SerializeField] private float _attackDistanceRandomRange = 0.45f;
    [SerializeField] private float _attackExitBuffer = 0.35f;
    [SerializeField] private float _attackLaneHalfWidth = 1.2f;
    [SerializeField] private float _separationRadius = 0.45f;
    [SerializeField] private float _firstAttackDelay = 0.15f;

    [Header("Animation Variation")]
    [SerializeField] private float _animSpeedMin = 0.85f;
    [SerializeField] private float _animSpeedMax = 1.15f;
    [Tooltip("체크시 에스터 스턴에 걸렸을 때도 그로기 애니메이션 재생")]
    [SerializeField] private bool _useGroggyAnimOnStun = true;

    [Header("Bullet Hit Stagger")]
    [Tooltip("권총 총알에 맞았을 때 걸음과 애니메이션이 멈칫하는 시간(초). 0이면 경직 없음")]
    [SerializeField] private float _pistolStaggerDuration = 0.15f;
    [Tooltip("돌격소총 경직 시간(초)")]
    [SerializeField] private float _arStaggerDuration = 0.2f;
    [Tooltip("샷건 경직 시간(초)")]
    [SerializeField] private float _shotgunStaggerDuration = 0.3f;
    [Tooltip("저격총 경직 시간(초)")]
    [SerializeField] private float _sniperStaggerDuration = 0.45f;
    [Tooltip("경직이 시작된 뒤 다시 경직될 수 있을 때까지의 시간(초). 이 안에 더 강한 총에 맞으면 차이만큼만 더 멈춘다")]
    [SerializeField] private float _hitStaggerInterval = 1.0f;
    #endregion

    #region Fields
    private static readonly int _animIsMovingHash = Animator.StringToHash("IsMoving");
    private static readonly int _animAttackHash = Animator.StringToHash("Attack");
    private static readonly int _animDieHash = Animator.StringToHash("Die");
    private static readonly int _animOffsetHash = Animator.StringToHash("AnimOffset");
    private static readonly int _animMirrorHash = Animator.StringToHash("MoveMirror");
    private static readonly int _baseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int _colorId = Shader.PropertyToID("_Color");
    private static readonly int _glTFBaseColorId = Shader.PropertyToID("baseColorFactor");
    private static readonly int _animStunHash = Animator.StringToHash("IsStunned");
    private static readonly int _animIsGroggyHash = Animator.StringToHash("IsGroggy");
    private static readonly int _animMoveStateHash = Animator.StringToHash("Move");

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
    private bool _isHitStaggered;
    private float _hitStaggerEndTime;
    private float _nextHitStaggerTime;
    private float _appliedStaggerDuration; // 이번 간격 안에서 이미 적용한 경직 시간
    private bool _isWaitingPoolReturn;
    private float _effectiveAttackRange;
    private float _attackLaneOffsetZ;
    private float _baseAnimSpeed = 1.0f;

    private bool _isAnimParamsCached;
    private bool _hasAnimOffsetParam;
    private bool _hasMoveMirrorParam;
    private bool _hasStunParam;
    private bool _hasIsGroggyParam;

    private Vector3 _defaultLocalScale = Vector3.one;
    private bool _isDefaultsCached;
    private Renderer[] _renderers;
    private MaterialPropertyBlock _tintPropBlock;

    private float _runtimeSeparationRadius;
    private int _runtimeGoldReward;
    private bool _isGiant;
    private bool _hasTintApplied;

    private float _maxArmor;
    private float _currentArmor;
    private float _armorDamageReduction = 0.3f;
    private float _breakDuration = 2.0f;
    private float _breakDamageMultiplier = 1.5f;
    private bool _isArmorBroken;
    private float _armorBreakEndTime;
    private bool _isTargeted;
    private bool _isElite;
    private bool _isRequiredClearTarget;
    private bool _hasCorridorBounds;
    private float _corridorMinZ;
    private float _corridorMaxZ;
    private float _corridorMinX;
    private float _corridorMaxX;
    #endregion

    #region Properties
    public bool IsAlive => _state != EEnemyState.Dead && _currentHp > 0.0f;
    public Transform Transform => transform;
    public CEnemyDataSO Data => _data;
    public EEnemyType EnemyType => _data != null ? _data.EnemyType : EEnemyType.Normal;
    public EnemyStatData RuntimeStat => _runtimeStat;
    public float CurrentHp => _currentHp;
    public float MaxHp => _runtimeStat.MaxHp;
    public float EffectiveAttackRange => _effectiveAttackRange;
    public float SeparationRadius => _runtimeSeparationRadius > 0.0f ? _runtimeSeparationRadius : _separationRadius;
    public int RuntimeGoldReward => _runtimeGoldReward;
    public bool IsGiant => _isGiant;
    public float CurrentArmor => _currentArmor;
    public float MaxArmor => _maxArmor;
    public bool HasArmor => _currentArmor > 0.0f;
    public bool IsArmorBroken => _isArmorBroken;
    public float ArmorDamageReduction => _armorDamageReduction;
    public float BreakDamageMultiplier => _breakDamageMultiplier;
    public bool IsTargeted => _isTargeted;
    private bool IsGroggyAnimActive => IsAlive && (_isArmorBroken || (_useGroggyAnimOnStun && _isStunned));
    public bool IsBoss => _data != null && _data.EnemyType == EEnemyType.Boss;
    public bool IsElite => _isElite;
    public bool IsRequiredClearTarget => _isRequiredClearTarget;
    #endregion

    public event Action<CEnemyController> OnEnemyDied;
    public event Action<CEnemyController> OnReadyToReturnPool;
    public event Action<float, float> OnHpChanged;
    public event Action<float, float> OnArmorChanged;
    public event Action<float> OnArmorBroken;
    public event Action<bool> OnTargetedChanged;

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
            _animator.keepAnimatorStateOnDisable = true;
        }

        CacheDefaults();
    }

    private void CacheDefaults()
    {
        if (_isDefaultsCached)
        {
            return;
        }

        _isDefaultsCached = true;
        _defaultLocalScale = transform.localScale;
        _runtimeSeparationRadius = _separationRadius;
        _renderers = GetComponentsInChildren<Renderer>(true);
        _tintPropBlock = new MaterialPropertyBlock();
    }

    public void Initialize
    (
        CEnemyDataSO data,
        float statMultiplier,
        IDamageable playerTarget,
        CDamagePipeline pipeline
    )
    {
        Initialize(data, statMultiplier, playerTarget, pipeline, EnemySpawnModifier.Default);
    }

    public void Initialize
    (
        CEnemyDataSO data,
        float statMultiplier,
        IDamageable playerTarget,
        CDamagePipeline pipeline,
        EnemySpawnModifier modifier
    )
    {
        CacheDefaults();

        _data = data;
        _runtimeStat = data.BaseStat.GetScaled(statMultiplier);
        _playerTarget = playerTarget;
        _pipeline = pipeline;

        float scaleMult = modifier.ScaleMultiplier > 0.0f ? modifier.ScaleMultiplier : 1.0f;
        float hpMult = modifier.HpMultiplier > 0.0f ? modifier.HpMultiplier : 1.0f;
        float atkMult = modifier.AttackMultiplier > 0.0f ? modifier.AttackMultiplier : 1.0f;
        float spdMult = modifier.MoveSpeedMultiplier > 0.0f ? modifier.MoveSpeedMultiplier : 1.0f;
        float goldMult = modifier.GoldMultiplier > 0.0f ? modifier.GoldMultiplier : 1.0f;

        _runtimeStat.MaxHp *= hpMult;
        _runtimeStat.Attack *= atkMult;
        _runtimeStat.MoveSpeed *= spdMult;
        _runtimeGoldReward = Mathf.Max(1, Mathf.RoundToInt(data.GoldReward * goldMult));
        _isGiant = modifier.IsGiant;
        _isElite = modifier.IsElite;
        _isRequiredClearTarget = EvaluateRequiredClearTarget(data, modifier);

        transform.localScale = _defaultLocalScale * scaleMult;
        _runtimeSeparationRadius = _separationRadius * scaleMult;

        if (modifier.UseTintColor)
        {
            ApplyVisualTint(modifier.TintColor);
        }
        else
        {
            ClearVisualTint();
        }

        float giantRangeBonus = Mathf.Max(0.0f, scaleMult - 1.0f) * 0.45f;
        float randomRangeOffset = _attackDistanceRandomRange > 0.0f ? UnityEngine.Random.Range(0.0f, _attackDistanceRandomRange) : 0.0f;
        _effectiveAttackRange = _runtimeStat.AttackRange + _attackDistanceBonus + giantRangeBonus + randomRangeOffset;

        if (modifier.OverrideLaneOffsetZ)
        {
            float clampLimit = Mathf.Max(0.1f, _attackLaneHalfWidth);
            _attackLaneOffsetZ = Mathf.Clamp(modifier.LaneOffsetZ, -clampLimit, clampLimit);
        }
        else
        {
            _attackLaneOffsetZ = _attackLaneHalfWidth > 0.0f ? UnityEngine.Random.Range(-_attackLaneHalfWidth, _attackLaneHalfWidth) : 0.0f;
        }

        _currentHp = _runtimeStat.MaxHp;
        _attackTimer = GetReadyAttackTimer();
        _deathTimer = 0.0f;
        _moveSpeedMultiplier = 1.0f;
        _isStunned = false;
        _isWaitingPoolReturn = false;
        _stunEndTime = 0.0f;
        _slowEndTime = 0.0f;
        ResetHitStagger();
        _maxArmor = modifier.ArmorRatio > 0.0f ? _runtimeStat.MaxHp * modifier.ArmorRatio : 0.0f;
        _currentArmor = _maxArmor;
        _armorDamageReduction = Mathf.Clamp(modifier.ArmorDamageReduction, 0.0f, 0.9f);
        _breakDuration = modifier.BreakDuration > 0.0f ? modifier.BreakDuration : 2.0f;
        _breakDamageMultiplier = modifier.BreakDamageMultiplier > 1.0f ? modifier.BreakDamageMultiplier : 1.5f;
        _isArmorBroken = false;
        _armorBreakEndTime = 0.0f;
        _isTargeted = false;
        _hasCorridorBounds = false;

        if (_hitCollider != null)
        {
            _hitCollider.enabled = true;
        }

        CacheAnimatorParameters();
        ApplyAnimationVariation();
        ResetAnimatorState();
        SetState(EEnemyState.Move);
        RefreshGroggyAnimation();

        OnHpChanged?.Invoke(_currentHp, _runtimeStat.MaxHp);
        OnArmorChanged?.Invoke(_currentArmor, _maxArmor);
        OnTargetedChanged?.Invoke(false);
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
        _moveSpeedMultiplier = 1.0f;
        _stunEndTime = 0.0f;
        _slowEndTime = 0.0f;
        ResetHitStagger();
        _isGiant = false;
        _isElite = false;
        _isRequiredClearTarget = false;
        _maxArmor = 0.0f;
        _currentArmor = 0.0f;
        _isArmorBroken = false;
        _armorBreakEndTime = 0.0f;
        _isTargeted = false;
        _isStunned = false;
        _hasCorridorBounds = false;

        if (_animator != null)
        {
            _animator.ResetTrigger(_animAttackHash);
            _animator.ResetTrigger(_animDieHash);

            if (_hasStunParam)
            {
                _animator.SetBool(_animStunHash, false);
            }

            if (_hasIsGroggyParam)
            {
                _animator.SetBool(_animIsGroggyHash, false);
            }

            _animator.speed = 1.0f;
        }

        if (_isDefaultsCached)
        {
            transform.localScale = _defaultLocalScale;
            _runtimeSeparationRadius = _separationRadius;
            ClearVisualTint();
        }

        if (_hitCollider != null)
        {
            _hitCollider.enabled = false;
        }

        if (_animator != null)
        {
            _animator.speed = 1.0f;
        }

        SetMovingAnimation(false);
    }

    private bool EvaluateRequiredClearTarget(CEnemyDataSO data, EnemySpawnModifier modifier)
    {
        switch (modifier.ClearTargetRule)
        {
            case EClearTargetRule.Required:
                return true;
            case EClearTargetRule.Optional:
                return false;
            case EClearTargetRule.Auto:
            default:
                bool isBoss = data != null && data.EnemyType == EEnemyType.Boss;
                return isBoss || modifier.IsElite;
        }
    }

    private void ApplyVisualTint(Color tintColor)
    {
        if (_renderers == null || _tintPropBlock == null)
        {
            return;
        }

        tintColor.a = 1.0f;

        for (int i = 0; i < _renderers.Length; i++)
        {
            Renderer r = _renderers[i];
            if (r == null)
            {
                continue;
            }

            Material[] sharedMats = r.sharedMaterials;
            if (sharedMats == null || sharedMats.Length == 0)
            {
                continue;
            }

            for (int m = 0; m < sharedMats.Length; m++)
            {
                Material shaderMat = sharedMats[m];
                if (shaderMat == null)
                {
                    continue;
                }

                _tintPropBlock.Clear();
                bool applied = false;

                if (shaderMat.HasProperty(_baseColorId))
                {
                    _tintPropBlock.SetColor(_baseColorId, shaderMat.GetColor(_baseColorId) * tintColor);
                    applied = true;
                }

                if (shaderMat.HasProperty(_colorId))
                {
                    _tintPropBlock.SetColor(_colorId, shaderMat.GetColor(_colorId) * tintColor);
                    applied = true;
                }

                if (shaderMat.HasProperty(_glTFBaseColorId))
                {
                    _tintPropBlock.SetColor(_glTFBaseColorId, shaderMat.GetColor(_glTFBaseColorId) * tintColor);
                    applied = true;
                }

                if (applied)
                {
                    r.SetPropertyBlock(_tintPropBlock, m);
                    _hasTintApplied = true;
                }
                else
                {
                    Debug.LogWarning($"색조 프로퍼티를 찾지 못했습니다. Shader: {shaderMat.shader.name}");
                }
            }
        }
    }

    private void ClearVisualTint(bool force = false)
    {
        if ((!force && !_hasTintApplied) || _renderers == null)
        {
            return;
        }

        for (int i = 0; i < _renderers.Length; i++)
        {
            Renderer r = _renderers[i];
            if (r == null)
            {
                continue;
            }

            r.SetPropertyBlock(null);
            Material[] shaderMats = r.sharedMaterials;
            if (shaderMats != null)
            {
                for (int m = 0; m < shaderMats.Length; m++)
                {
                    r.SetPropertyBlock(null, m);
                }
            }
        }

        _hasTintApplied = false;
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
        bool groggyStateChanged = false;

        if (_isStunned && Time.time >= _stunEndTime)
        {
            _isStunned = false;
            groggyStateChanged = true;
            SetState(EEnemyState.Move);
        }

        if (_isArmorBroken && Time.time >= _armorBreakEndTime)
        {
            _isArmorBroken = false;
            groggyStateChanged = true;
        }

        if (_moveSpeedMultiplier < 1.0f && Time.time >= _slowEndTime)
        {
            _moveSpeedMultiplier = 1.0f;
            UpdateAnimatorSpeed();
        }

        if (_isHitStaggered && Time.time >= _hitStaggerEndTime)
        {
            _isHitStaggered = false;
            UpdateAnimatorSpeed();
        }

        if (groggyStateChanged)
        {
            RefreshGroggyAnimation();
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

    private Vector3 GetLaneTargetPosition()
    {
        Vector3 playerPos = _playerTarget.Transform.position;
        return new Vector3(playerPos.x, transform.position.y, playerPos.z + _attackLaneOffsetZ);
    }

    private void UpdateMove()
    {
        _attackTimer = Mathf.Min(_attackTimer + Time.deltaTime, GetReadyAttackTimer());

        // [총알 경직] 공격 대기 시간은 그대로 흐르고 걸음만 멈춘다
        if (_isHitStaggered)
        {
            return;
        }

        Vector3 toTarget = GetLaneTargetPosition() - transform.position;
        toTarget.y = 0.0f;
        float distance = toTarget.magnitude;

        if (distance <= _effectiveAttackRange)
        {
            FacePlayer();
            SetState(EEnemyState.Attack);
            return;
        }

        Vector3 dir = toTarget / distance;
        transform.rotation = Quaternion.LookRotation(dir);

        float moveStep = _runtimeStat.MoveSpeed * _moveSpeedMultiplier * Time.deltaTime;
        float clampedStep = Mathf.Min(moveStep, distance - _effectiveAttackRange);
        transform.position = ClampPositionInsideCorridor(transform.position + (dir * clampedStep));

        if (distance - clampedStep <= _effectiveAttackRange + 0.01f)
        {
            FacePlayer();
            SetState(EEnemyState.Attack);
        }
    }

    private void UpdateAttack()
    {
        Vector3 toTarget = GetLaneTargetPosition() - transform.position;
        toTarget.y = 0.0f;

        if (toTarget.magnitude > _effectiveAttackRange + _attackExitBuffer)
        {
            SetState(EEnemyState.Move);
            return;
        }

        FacePlayer();

        _attackTimer += Time.deltaTime;
        float interval = GetAttackInterval();

        if (_attackTimer >= interval)
        {
            _attackTimer = 0.0f;
            TriggerAttack();
        }
    }

    private void FacePlayer()
    {
        if (_playerTarget == null)
        {
            return;
        }

        Vector3 lookDir = _playerTarget.Transform.position - transform.position;
        lookDir.y = 0.0f;

        if (lookDir.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(lookDir);
        }
    }

    public void ApplySeparationOffset(Vector3 offset, float minZ, float maxZ)
    {
        if (!IsAlive)
        {
            return;
        }

        Vector3 nextPos = transform.position + offset;
        nextPos.z = ClampZInsideCorridor(nextPos.z, minZ, maxZ);

        if (_hasCorridorBounds)
        {
            nextPos.x = Mathf.Clamp(nextPos.x, _corridorMinX, _corridorMaxX);
        }

        if (_playerTarget != null)
        {
            Vector3 playerPos = _playerTarget.Transform.position;
            Vector3 fromPlayer = nextPos - playerPos;
            fromPlayer.y = 0.0f;

            float dist = fromPlayer.magnitude;
            if (dist > 0.0001f && dist < _effectiveAttackRange)
            {
                Vector3 clamped = fromPlayer * (_effectiveAttackRange / dist);
                nextPos.x = playerPos.x + clamped.x;
                nextPos.z = ClampZInsideCorridor(playerPos.z + clamped.z, minZ, maxZ);

                if (_hasCorridorBounds)
                {
                    nextPos.x = Mathf.Clamp(nextPos.x, _corridorMinX, _corridorMaxX);
                }
            }
        }

        transform.position = nextPos;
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

        if(CSpawnSoundEffectEnemy.Instance != null)
        {
            CSpawnSoundEffectEnemy.Instance.PlayAttack(transform);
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

        float remainingDamage = context.FinalDamage;

        if (_currentArmor > 0.0f)
        {
            float absorbed = Mathf.Min(_currentArmor, remainingDamage);
            _currentArmor -= absorbed;
            remainingDamage -= absorbed;
            OnArmorChanged?.Invoke(_currentArmor, _maxArmor);

            if (_currentArmor <= 0.0f)
            {
                TriggerArmorBreak();
            }
        }

        if (remainingDamage > 0.0f)
        {
            _currentHp = Mathf.Max(0.0f, _currentHp - remainingDamage);
            OnHpChanged?.Invoke(_currentHp, _runtimeStat.MaxHp);
        }

        if(CSpawnSoundEffectEnemy.Instance != null && _currentHp > 0f)
        {
            CSpawnSoundEffectEnemy.Instance.PlayDamaged(transform);
        }
        

        if (_currentHp <= 0.0f)
        {
            Die();
            return;
        }

        if (context.SourceType == EDamageSourceType.Bullet)
        {
            TryStartHitStagger(GetHitStaggerDuration(context.Attacker));
        }
    }

    // [총알 경직] 총알에 맞으면 잠깐 멈칫한다. 아머가 남았거나 기절/그로기 중이면 적용하지 않는다
    private void TryStartHitStagger(float duration)
    {
        if (duration <= 0.0f || HasArmor || _isStunned || _isArmorBroken)
        {
            return;
        }

        if (Time.time >= _nextHitStaggerTime)
        {
            _appliedStaggerDuration = 0.0f;
            _nextHitStaggerTime = Time.time + Mathf.Max(duration, _hitStaggerInterval);
        }

        // 간격 안에서는 더 강한 총에 맞았을 때만 차이만큼 더 멈춘다
        float additionalDuration = duration - _appliedStaggerDuration;
        if (additionalDuration <= 0.0f)
        {
            return;
        }

        _appliedStaggerDuration = duration;
        _hitStaggerEndTime = Mathf.Max(_hitStaggerEndTime, Time.time) + additionalDuration;
        _isHitStaggered = true;
        UpdateAnimatorSpeed();
    }

    // [총알 경직] 쏜 총의 종류에 맞는 경직 시간. 총 종류를 알 수 없으면 권총 값을 쓴다
    private float GetHitStaggerDuration(GameObject attacker)
    {
        GunType gunType = GunType.Pistol;
        if (attacker != null && attacker.TryGetComponent(out CWeaponShooter shooter))
        {
            gunType = shooter.AmmoType;
        }

        switch (gunType)
        {
            case GunType.AR:
                return _arStaggerDuration;
            case GunType.Shotgun:
                return _shotgunStaggerDuration;
            case GunType.Sniper:
                return _sniperStaggerDuration;
            default:
                return _pistolStaggerDuration;
        }
    }

    private void ResetHitStagger()
    {
        _isHitStaggered = false;
        _hitStaggerEndTime = 0.0f;
        _nextHitStaggerTime = 0.0f;
        _appliedStaggerDuration = 0.0f;
    }

    private void TriggerArmorBreak()
    {
        _isArmorBroken = true;
        _armorBreakEndTime = Time.time + _breakDuration;

        ApplyStun(_breakDuration);
        OnArmorBroken?.Invoke(_breakDuration);
    }

    public void ApplyKnockback(Vector3 direction, float distance)
    {
        if (!IsAlive || HasArmor)
        {
            return;
        }

        direction.y = 0.0f;
        if (direction.sqrMagnitude > 0.0001f)
        {
            Vector3 nextPos = transform.position + (direction.normalized * distance);
            transform.position = ClampPositionInsideCorridor(nextPos);
        }

        if (!_isStunned)
        {
            SetState(EEnemyState.Move);
        }
    }

    public void SetTargeted(bool isTargeted)
    {
        if (_isTargeted == isTargeted)
        {
            return;
        }

        _isTargeted = isTargeted;
        OnTargetedChanged?.Invoke(_isTargeted);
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
        _isHitStaggered = false;
        if (_animator != null) _animator.ResetTrigger(_animAttackHash);
        SetMovingAnimation(false);
        RefreshGroggyAnimation();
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
        UpdateAnimatorSpeed();
    }

    private void CacheAnimatorParameters()
    {
        if (_isAnimParamsCached || _animator == null || !_animator.isActiveAndEnabled)
        {
            return;
        }

        _isAnimParamsCached = true;
        _hasAnimOffsetParam = false;
        _hasMoveMirrorParam = false;
        _hasStunParam = false;
        _hasIsGroggyParam = false;

        AnimatorControllerParameter[] parameters = _animator.parameters;
        for (int i = 0; i < parameters.Length; i++)
        {
            int hash = parameters[i].nameHash;
            if (hash == _animOffsetHash)
            {
                _hasAnimOffsetParam = true;
            }
            else if (hash == _animMirrorHash)
            {
                _hasMoveMirrorParam = true;
            }
            else if (hash == _animStunHash)
            {
                _hasStunParam = true;
            }
            else if (hash == _animIsGroggyHash)
            {
                _hasIsGroggyParam = true;
            }
        }
    }

    private void ApplyAnimationVariation()
    {
        if (_animator == null)
        {
            return;
        }

        CacheAnimatorParameters();

        _baseAnimSpeed = UnityEngine.Random.Range(_animSpeedMin, _animSpeedMax);

        if (_hasAnimOffsetParam)
        {
            _animator.SetFloat(_animOffsetHash, UnityEngine.Random.value);
        }

        if (_hasMoveMirrorParam)
        {
            _animator.SetBool(_animMirrorHash, UnityEngine.Random.value < 0.5f);
        }

        UpdateAnimatorSpeed();
    }

    private void UpdateAnimatorSpeed()
    {
        if (_animator == null)
        {
            return;
        }

        if (_isHitStaggered)
        {
            _animator.speed = 0.0f;
            return;
        }

        bool isStunOrGroggy = IsGroggyAnimActive || (_hasStunParam && IsAlive && _isStunned);
        _animator.speed = (_state == EEnemyState.Dead || isStunOrGroggy) ? 1.0f : _baseAnimSpeed * _moveSpeedMultiplier;
    }

    private void ResetAnimatorState()
    {
        if (_animator == null)
        {
            return;
        }

        _animator.ResetTrigger(_animAttackHash);
        _animator.ResetTrigger(_animDieHash);
        _animator.SetBool(_animIsMovingHash, true);

        if (_hasStunParam)
        {
            _animator.SetBool(_animStunHash, false);
        }

        if (_hasIsGroggyParam)
        {
            _animator.SetBool(_animIsGroggyHash, false);
        }

        if (_animator.HasState(0, _animMoveStateHash))
        {
            float startNormalizedTimie = _hasAnimOffsetParam ? 0.0f : UnityEngine.Random.value;
            _animator.Play(_animMoveStateHash, 0, startNormalizedTimie);
            _animator.Update(0.0f);
        }
        else
        {
            _animator.Rebind();
            _animator.Update(0.0f);
        }
    }

    private void RefreshGroggyAnimation()
    {
        bool playStun = _hasStunParam && IsAlive && _isStunned && !_isArmorBroken;
        if (_animator != null && _hasStunParam)
        {
            _animator.SetBool(_animStunHash, playStun);
        }

        if (_animator != null && _hasIsGroggyParam)
        {
            _animator.SetBool(_animIsGroggyHash, IsGroggyAnimActive && !playStun);
        }

        UpdateAnimatorSpeed();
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
        _isStunned = false;
        _isArmorBroken = false;
        ResetHitStagger();
        SetTargeted(false);
        RefreshGroggyAnimation();

        if (_hitCollider != null)
        {
            _hitCollider.enabled = false;
        }

        SetMovingAnimation(false);

        if (_animator != null)
        {
            _animator.SetTrigger(_animDieHash);
        }
        
        if (CSpawnSoundEffectEnemy.Instance != null)
        {
            CSpawnSoundEffectEnemy.Instance.PlayDead(transform);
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

    private float GetAttackInterval()
    {
        return 1.0f / Mathf.Max(0.1f, _runtimeStat.AttackSpeed);
    }

    private float GetReadyAttackTimer()
    {
        return Mathf.Max(0.0f, GetAttackInterval() - Mathf.Max(0.0f, _firstAttackDelay));
    }

    public void SetCorridorBounds(float minZ, float maxZ, float minX, float maxX)
    {
        _hasCorridorBounds = true;
        _corridorMinZ = minZ;
        _corridorMaxZ = maxZ;
        _corridorMinX = minX;
        _corridorMaxX = maxX;

        transform.position = ClampPositionInsideCorridor(transform.position);

        if (_playerTarget != null)
        {
            float playerZ = _playerTarget.Transform.position.z;
            float clampedTargetZ = ClampZInsideCorridor(playerZ + _attackLaneOffsetZ, _corridorMinZ, _corridorMaxZ);
            _attackLaneOffsetZ = clampedTargetZ - playerZ;
        }
    }

    private float ClampZInsideCorridor(float z, float minZ, float maxZ)
    {
        float radius = SeparationRadius;
        float safeMin = minZ + radius;
        float safeMax = maxZ - radius;

        if (safeMin > safeMax)
        {
            return (minZ + maxZ) * 0.5f;
        }

        return Mathf.Clamp(z, safeMin, safeMax);
    }

    private Vector3 ClampPositionInsideCorridor(Vector3 pos)
    {
        if (!_hasCorridorBounds)
        {
            return pos;
        }

        pos.z = ClampZInsideCorridor(pos.z, _corridorMinZ, _corridorMaxZ);
        pos.x = Mathf.Clamp(pos.x, _corridorMinX, _corridorMaxX);
        return pos;
    }
}
