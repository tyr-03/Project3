using System;
using System.Collections.Generic;
using UnityEngine;

public enum ECombatState
{
    Ready,
    Battle,
    Horde,
    Clear,
    Fail
}

[DefaultExecutionOrder(50)]
public class CCombatManager : MonoBehaviour
{
    #region Inspector
    [Header("Stage Settings")]
    [SerializeField] private int _defaultFloorIndex = 0;
    [SerializeField] private bool _autoStartOnStart = true;

    [Header("Auto Advance Defaults")]
    [SerializeField] private bool _isAutoAdvance = true;
    [SerializeField] private int _autoAdvanceDelaySeconds = 5;

    [Header("References")]
    [SerializeField] private CPlayerController _player;
    [SerializeField] private CPlayerStat _playerStat;
    [SerializeField] private CWeaponShooter _playerShooter;
    [SerializeField] private Transform _spawnPoint;

    [Header("Spawn Settings")]
    [SerializeField] private float _spawnHalfWidth = 2.0f;
    [SerializeField] private float _corridorHalfWidth = 1.4f;
    [SerializeField] private float _maxBackSpawnOffset = 0.0f;
    [SerializeField] private float _minSpawnZGap = 0.9f;
    [SerializeField] private float _enemySeparationStrength = 4.5f;

    [Header("Pool Prefabs & Capacities")]
    [SerializeField] private CEnemyController _enemyPrefab;
    [SerializeField] private int _enemyPoolCapacity = 30;
    [SerializeField] private CProjectile _projectilePrefab;
    [SerializeField] private int _projectilePoolCapacity = 40;
    [SerializeField] private Transform _poolRoot;

    [Header("Event Channel")]
    [SerializeField] private CStageFlowEventChannelSO _flowEvents;
    #endregion

    #region Fields
    // 마을/엘리베이터 에서 전투 씬 넘오올 때 요청한 층 번호 임시로 보관하는 곳
    private static int? _pendingFloorIndex;

    private CEnemyController _priorityTarget;
    private CDamagePipeline _damagePipeline;
    private CObjectPool<CProjectile> _projectilePool;

    private readonly Dictionary<CEnemyController, CObjectPool<CEnemyController>> _enemyPoolsByPrefab =
        new Dictionary<CEnemyController, CObjectPool<CEnemyController>>();
    private readonly Dictionary<CEnemyController, CObjectPool<CEnemyController>> _activeEnemyPoolMap =
        new Dictionary<CEnemyController, CObjectPool<CEnemyController>>();
    private readonly HashSet<CEnemyController> _nonPooledEnemies = new HashSet<CEnemyController>();

    private CStageDataSO _currentStage;
    private ECombatState _state;

    private readonly List<CEnemyController> _activeEnemies = new List<CEnemyController>();
    private readonly List<CEnemyController> _returnBuffer = new List<CEnemyController>(32);
    private readonly List<CWeaponShooter> _registeredShooters = new List<CWeaponShooter>(8);
    private readonly List<CEnemyController> _aliveRequiredTargets = new List<CEnemyController>(8);

    private IDamageable _cachedNearestEnemy;
    private float _cachedNearestSqrDistance;

    private int _killedCount;
    private int _earnedGoldInSession;
    private float _spawnTimer;
    private float _hordeRemainingTime;
    private bool _isRepeating;
    private float _lastSpawnOffsetZ = float.NaN;
    private readonly List<float> _sortedHordeTriggers = new List<float>(4);
    private int _nextHordeIndex;
    private readonly List<bool> _scriptedWaveTriggered = new List<bool>(8);
    #endregion

    #region Properties
    public CStageDataSO CurrentStage => _currentStage;
    public int CurrentFloorIndex => _currentStage != null ? _currentStage.FloorIndex : _defaultFloorIndex;
    public bool HasNextStage => GetStageByFloor(CurrentFloorIndex + 1) != null;
    public CDamagePipeline DamagePipeline => _damagePipeline;
    public CObjectPool<CProjectile> ProjectilePool => _projectilePool;
    public ECombatState State => _state;
    public bool IsCombatActive => _state == ECombatState.Battle || _state == ECombatState.Horde;
    public bool IsAutoAdvance => _isAutoAdvance;
    public int AutoAdvanceDelaySeconds => _autoAdvanceDelaySeconds;
    public bool IsRepeating => _isRepeating;
    public int RegisteredShooterCount => _registeredShooters.Count;
    public IReadOnlyList<CEnemyController> ActiveEnemies => _activeEnemies;
    public float Progress => _currentStage == null || _currentStage.TargetKillCount <= 0 ? 0.0f
        : Mathf.Clamp01((float)_killedCount / _currentStage.TargetKillCount);
    public CEnemyController PriorityTarget => _priorityTarget;
    public bool HasPriorityTarget => _priorityTarget != null && _priorityTarget.IsAlive;
    public int AliveRequiredTargetCount => _aliveRequiredTargets.Count;
    public bool IsKillGoalReached => _currentStage != null && _killedCount >= _currentStage.TargetKillCount;
    #endregion

    #region Events
    public event Action<CStageDataSO> OnStageStarted;
    public event Action<float> OnProgressChanged;
    public event Action<int> OnSessionGoldChanged;
    public event Action<float> OnHordeStarted;
    public event Action OnHordeEnded;
    
    // 재화 정산 / 기록 저장용
    public event Action<CStageDataSO, int> OnStageCleared;
    public event Action<CStageDataSO, int> OnStageFailed;
    public event Action<CStageDataSO, int> OnStageRetreated;

    // UI 승티 패배 확인 창 및 반복 상태 연동용
    public event Action<int> OnVictoryConfirmRequested;
    public event Action<int, int, int, int> OnDefeatConfirmRequested;
    public event Action<bool> OnRepeatModeChanged;
    public event Action<CEnemyController> OnPriorityTargetChanged;

    // UI에서 남은 보스 엘리트 표시용
    public event Action<int> OnRequiredTargetsChanged;

    // 사운드 관련
    public event Action OnEliteSpawned;
    public event Action OnBossSpawned;
    #endregion

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        _pendingFloorIndex = null;
    }

    /// <summary>
    /// 캠프 씬에서 전투 씬 로드전에 호출하여 진입할 층 지정
    /// </summary>
    public static void SetPendingFloorIndex(int floorIndex)
    {
        _pendingFloorIndex = floorIndex;
    }

    private void Awake()
    {
        #region NullCheck
        if
        (
            _player == null ||
            _playerStat == null ||
            _playerShooter == null ||
            _spawnPoint == null ||
            _enemyPrefab == null ||
            _projectilePrefab == null
        )
        {
            Debug.LogError($"{gameObject.name}: 전투 매니저 필수 참조가 누락되었습니다.");
            enabled = false;
            return;
        }
        #endregion

        _damagePipeline = new CDamagePipeline();
        _damagePipeline.AddModifier(new CCriticalModifier());
        _damagePipeline.AddModifier(new CEnemyArmorDamageModifier());

        GetOrCreateEnemyPool(_enemyPrefab, _enemyPoolCapacity);
        _projectilePool = new CObjectPool<CProjectile>(_projectilePrefab, _projectilePoolCapacity, _poolRoot);

        RegisterShooter(_playerShooter);
    }

    private void OnEnable()
    {
        if (_player != null)
        {
            _player.OnDeath += HandlePlayerDeath;
        }
        SubscribeFlowEvents();
    }

    private void OnDisable()
    {
        if (_player != null)
        {
            _player.OnDeath -= HandlePlayerDeath;
        }
        UnsubscribeFlowEvents();
    }

    private void Start()
    {
        if (!_autoStartOnStart || _currentStage != null)
        {
            return;
        }

        SetRepeating(false);

        int targetFloor = _pendingFloorIndex ?? _defaultFloorIndex;
        _pendingFloorIndex = null;

        CStageProgressManager progress = CStageProgressManager.Instance;

        if (!StartStageByFloor(targetFloor) && progress != null && progress.Stages.Count > 0)
        {
            Debug.LogWarning($"[CombatManager] {targetFloor}층 데이터가 없어 1 스테이지로 시작합니다.");
            StartStage(progress.Stages[0]);
        }
    }

    #region Public API - Settings & Stage Flow
    public void SetAutoAdvance(bool enabled)
    {
        _isAutoAdvance = enabled;
    }

    public void SetAutoAdvanceDelay(int seconds)
    {
        _autoAdvanceDelaySeconds = Mathf.Max(0, seconds);
    }

    public CStageDataSO GetStageByFloor(int floorIndex)
    {
        CStageProgressManager progress = CStageProgressManager.Instance;

        if (progress == null)
        {
            Debug.LogError("[CombatManager] CStageProgressManager가 없어 층 데이터를 찾을 수 없습니다.");
            return null;
        }

        return progress.GetStageByFloor(floorIndex);
    }

    /// <summary>
    /// 외부에서 지정한 층으로 새 진행 시작
    /// </summary>
    public bool StartStageByFloor(int floorIndex)
    {
        CStageDataSO stageData = GetStageByFloor(floorIndex);
        if (stageData == null)
        {
            Debug.LogWarning($"[CombatManager] {floorIndex}층에 해당하는 CStageDataSO를 찾을 수 없습니다.");
            return false;
        }

        SetRepeating(false);
        StartStage(stageData);
        return true;
    }

    public bool StartNextStage()
    {
        return StartStageByFloor(CurrentFloorIndex + 1);
    }

    public void RestartCurrentStage()
    {
        if (_currentStage != null)
        {
            StartStage(_currentStage);
            return;
        }

        StartStageByFloor(_defaultFloorIndex);
    }

    /// <summary>
    /// 승리 확인 창 결과: 다음 층 이동 (다음 층 없을 시 같은 층)
    /// </summary>
    [ContextMenu("Test/Select Next Stage")]
    public void SelectNextStage()
    {
        if (_state != ECombatState.Clear)
        {
            return;
        }

        SetRepeating(false);
        StartStage(GetNextOrCurrentStage());
    }

    /// <summary>
    /// 승리 확인 창 결과 : 반복 모드를 켜고 같은 층 재시작
    /// </summary>
    [ContextMenu("Test/Select Repeat Stage")]
    public void SelectRepeatStage()
    {
        if (_state != ECombatState.Clear)
        {
            return;
        }

        SetRepeating(true);
        StartStage(_currentStage);
    }

    /// <summary>
    /// 패배 확인 창 결과: 한 층 아래로 이동하고 반복 모드 키기
    /// </summary>
    [ContextMenu("Test/Select Previous Stage")]
    public void SelectPreviousStage()
    {
        if (_state != ECombatState.Fail)
        {
            return;
        }

        SetRepeating(true);
        StartStage(GetPreviousOrCurrentStage());
    }

    /// <summary>
    /// 패배 확인 창 결과: 반복 모드 끄고 같은 층 재도전
    /// </summary>
    [ContextMenu("Test/Select Retry Stage")]
    public void SelectRetryStage()
    {
        if (_state != ECombatState.Fail)
        {
            return;
        }

        SetRepeating(false);
        StartStage(_currentStage);
    }

    /// <summary>
    /// 반복 중일 때만 반복 끄고 다음 층에 도전한다.
    /// </summary>
    public bool ChallengeNextFloor()
    {
        if (!_isRepeating)
        {
            return false;
        }

        CStageDataSO nextStage = GetStageByFloor(CurrentFloorIndex + 1);
        if (nextStage == null)
        {
            return false;
        }

        SetRepeating(false);
        StartStage(nextStage);
        return true;
    }

    public void StartStage(CStageDataSO stageData)
    {
        if (stageData == null)
        {
            return;
        }

        _currentStage = stageData;
        _killedCount = 0;
        _earnedGoldInSession = 0;
        _spawnTimer = 0.0f;
        _hordeRemainingTime = 0.0f;
        InitializeStageWaveTrackers(stageData);

        EnsureStageEnemyPools(stageData);
        ReturnAllActiveEnemies();
        ReturnAllActiveProjectiles();

        _player.ResetForStage();
        _state = ECombatState.Battle;

        _playerShooter.Initalize(this, _projectilePool, _playerStat.FinalStat);
        SetAllShootersCanFire(true);

        OnStageStarted?.Invoke(_currentStage);
        _flowEvents?.RaiseStageStarted(_currentStage, HasNextStage);

        OnProgressChanged?.Invoke(0.0f);
        _flowEvents?.RaiseProgressChanged(0.0f);

        OnSessionGoldChanged?.Invoke(0);
        _flowEvents?.RaiseSessionGoldChanged(0);
    }

    public void RetreatToCamp()
    {
        bool wasCombatActive = IsCombatActive;

        _state = ECombatState.Ready;
        _hordeRemainingTime = 0.0f;
        SetRepeating(false);
        SetAllShootersCanFire(false);
        ReturnAllActiveProjectiles();
        ReturnAllActiveEnemies();

        // 전투 이탈 시 누적 골드 정산 이벤트 발생
        if (wasCombatActive)
        {
            OnStageRetreated?.Invoke(_currentStage, _earnedGoldInSession);
            PublishStageResult(EStageResultType.Retreat);
        }
    }

    /// <summary>
    /// 저장된 최고 클리어 층 전달받아 자동 시작 층 정하기
    /// 캠프에서 지정한 층(_pendingFloorIndex)이 있으면 그쪽 우선도↑
    /// </summary>
    public void ApplySavedProgress(int highestClearedFloor)
    {
        if (_pendingFloorIndex.HasValue || highestClearedFloor < 0)
        {
            return;
        }

        int nextFloor = highestClearedFloor + 1;
        _defaultFloorIndex = GetStageByFloor(nextFloor) != null ? nextFloor : highestClearedFloor;
    }
    #endregion

    #region Public API - Shooters & Queries
    public void RegisterShooter(CWeaponShooter shooter)
    {
        if (shooter == null)
        {
            return;
        }

        if (!_registeredShooters.Contains(shooter))
        {
            _registeredShooters.Add(shooter);
        }

        shooter.SetCanFire(IsCombatActive);
    }

    public void UnregisterShooter(CWeaponShooter shooter)
    {
        if (shooter == null)
        {
            return;
        }

        _registeredShooters.Remove(shooter);
    }

    public void ReturnAllActiveProjectiles()
    {
        if (_projectilePool != null)
        {
            _projectilePool.ReturnAllActive();
        }
    }

    public void SetPriorityTarget(CEnemyController target)
    {
        if (!IsCombatActive)
        {
            return;
        }

        if (target != null && !target.IsAlive)
        {
            target = null;
        }

        if (_priorityTarget == target)
        {
            return;
        }

        if (_priorityTarget != null)
        {
            _priorityTarget.SetTargeted(false);
        }

        _priorityTarget = target;

        if (_priorityTarget != null)
        {
            _priorityTarget.SetTargeted(true);
        }

        OnPriorityTargetChanged?.Invoke(_priorityTarget);
    }

    public void ClearPriorityTarget()
    {
        if (_priorityTarget == null)
        {
            return;
        }

        _priorityTarget.SetTargeted(false);
        _priorityTarget = null;
        OnPriorityTargetChanged?.Invoke(null);
    }

    public IDamageable GetCachedNearestEnemy(float maxRange)
    {
        float maxSqrRange = maxRange * maxRange;

        if (_priorityTarget != null)
        {
            if (!_priorityTarget.IsAlive)
            {
                ClearPriorityTarget();
            }
            else
            {
                float sqrDist = (_priorityTarget.Transform.position - _player.Transform.position).sqrMagnitude;
                if (sqrDist <= maxSqrRange)
                {
                    return _priorityTarget;
                }
            }
        }

        if (_cachedNearestEnemy == null || !_cachedNearestEnemy.IsAlive)
        {
            return null;
        }

        return _cachedNearestSqrDistance <= maxSqrRange ? _cachedNearestEnemy : null;
    }

    public IDamageable GetNearestEnemy(Vector3 origin, float maxRange)
    {
        float maxSqrRange = maxRange * maxRange;

        if (_priorityTarget != null && _priorityTarget.IsAlive)
        {
            float prioritySqrDist = (_priorityTarget.Transform.position - origin).sqrMagnitude;
            if (prioritySqrDist <= maxSqrRange)
            {
                return _priorityTarget;
            }
        }

        IDamageable nearest = null;
        float minSqrDistance = maxRange * maxRange;

        for (int i = 0; i < _activeEnemies.Count; i++)
        {
            CEnemyController enemy = _activeEnemies[i];
            if (enemy == null || !enemy.IsAlive)
            {
                continue;
            }

            float sqrDist = (enemy.Transform.position - origin).sqrMagnitude;
            if (sqrDist < minSqrDistance)
            {
                minSqrDistance = sqrDist;
                nearest = enemy;
            }
        }

        return nearest;
    }

    /// <summary>
    /// 클릭 지정된 우선 타겟이 살아 있고 사거리 안에 있을시 우선 반환, 없을시 최근접 적 반환
    /// </summary>
    public IDamageable GetCombatTarget(float maxRange)
    {
        return GetCachedNearestEnemy(maxRange);
    }

    /// <summary>
    /// 특정 위치 기준 타겟 조회
    /// 클릭 지정된 우선 타겟이 살아 있고 사거리 안에 있으면 우선 반환, 없을시 origin 기준 최근접 적 반환
    /// </summary>
    public IDamageable GetCombatTarget(Vector3 origin, float maxRange)
    {
        return GetNearestEnemy(origin, maxRange);
    }
    #endregion
    private void Update()
    {
        if (!IsCombatActive)
        {
            return;
        }

        UpdateHordeTimer();
        ApplyEnemySeparation();
        RefreshNearestEnemyCache();

        if (_activeEnemies.Count >= _currentStage.MaxActiveEnemies)
        {
            return;
        }

        if (_currentStage.StopNormalSpawnAfterKillGoal && _killedCount >= _currentStage.TargetKillCount)
        {
            return;
        }

        float interval = _state == ECombatState.Horde 
            ? _currentStage.HordeSpawnInterval 
            : _currentStage.BaseSpawnInterval;

        _spawnTimer += Time.deltaTime;
        if (_spawnTimer >= interval)
        {
            _spawnTimer = 0.0f;
            SpawnRandomEnemy();
        }
    }

    private Vector3[] _separationPositions = new Vector3[64];
    private bool[] _separationAlive = new bool[64];

    private void ApplyEnemySeparation()
    {
        int count = _activeEnemies.Count;
        if (count < 2 || _enemySeparationStrength <= 0.0f)
        {
            return;
        }

        GetCorridorBounds(out float minZ, out float maxZ, out _, out _);
        float stepScale = Mathf.Min(1.0f, _enemySeparationStrength * Time.deltaTime);

        // Keep pair order and refresh both positions after each clamped push.
        if (_separationPositions.Length < count)
        {
            Array.Resize(ref _separationPositions, Mathf.NextPowerOfTwo(count));
            Array.Resize(ref _separationAlive, _separationPositions.Length);
        }

        for (int i = 0; i < count; i++)
        {
            var enemy = _activeEnemies[i];
            _separationAlive[i] = enemy != null && enemy.IsAlive;
            if (_separationAlive[i])
                _separationPositions[i] = enemy.Transform.position;
        }

        for (int i = 0; i < count - 1; i++)
        {
            CEnemyController enemyA = _activeEnemies[i];
            if (!_separationAlive[i])
            {
                continue;
            }

            Vector3 posA = _separationPositions[i];
            float radiusA = enemyA.SeparationRadius;

            for (int j = i + 1; j < count; j++)
            {
                CEnemyController enemyB = _activeEnemies[j];
                if (!_separationAlive[j])
                {
                    continue;
                }

                Vector3 posB = _separationPositions[j];
                float minDist = radiusA + enemyB.SeparationRadius;

                float dx = posB.x - posA.x;
                float dz = posB.z - posA.z;
                float sqrDist = (dx * dx) + (dz * dz);

                if (sqrDist >= minDist * minDist)
                {
                    continue;
                }

                float pushX;
                float pushZ;

                if (sqrDist > 0.0001f)
                {
                    float dist = Mathf.Sqrt(sqrDist);
                    float overlap = (minDist - dist) * 0.5f * stepScale;
                    pushX = (dx / dist) * overlap;
                    pushZ = (dz / dist) * overlap;
                }
                else
                {
                    float overlap = minDist * 0.5f * stepScale;
                    pushX = 0.0f;
                    pushZ = (i % 2 == 0) ? overlap : -overlap;
                }

                Vector3 push = new Vector3(pushX, 0.0f, pushZ);
                enemyA.ApplySeparationOffset(-push, minZ, maxZ);
                enemyB.ApplySeparationOffset(push, minZ, maxZ);
                posA = _separationPositions[i] = enemyA.Transform.position;
                _separationPositions[j] = enemyB.Transform.position;
            }
        }
    }
    private void UpdateHordeTimer()
    {
        if (_state != ECombatState.Horde || _hordeRemainingTime <= 0.0f)
        {
            return;
        }

        _hordeRemainingTime -= Time.deltaTime;
        if (_hordeRemainingTime <= 0.0f)
        {
            _hordeRemainingTime = 0.0f;
            _state = ECombatState.Battle;
            OnHordeEnded?.Invoke();
            _flowEvents?.RaiseHordeEnded();

            Debug.Log($"[CombatManager] 호드 종료 → 일반 전투 복귀");
        }
    }

    private void StartHorde()
    {
        _state = ECombatState.Horde;
        _hordeRemainingTime = Mathf.Max(0.0f, _currentStage.HordeDuration);

        OnHordeStarted?.Invoke(_hordeRemainingTime);
        _flowEvents?.RaiseHordeStarted(_hordeRemainingTime);

        Debug.Log($"[CombatManager] 호드 시작 (지속시간: {_hordeRemainingTime:F1}초)");
    }

    private void SetRepeating(bool isRepeating)
    {
        if (_isRepeating == isRepeating)
        {
            return;
        }

        _isRepeating = isRepeating;
        OnRepeatModeChanged?.Invoke(_isRepeating);
        _flowEvents?.RaiseRepeatModeChanged(_isRepeating);
    }

    private CStageDataSO GetNextOrCurrentStage()
    {
        CStageDataSO nextStage = GetStageByFloor(CurrentFloorIndex + 1);
        return nextStage != null ? nextStage : _currentStage;
    }

    private CStageDataSO GetPreviousOrCurrentStage()
    {
        if (CurrentFloorIndex <= 1)
        {
            return _currentStage;
        }

        CStageDataSO prevStage = GetStageByFloor(CurrentFloorIndex - 1);
        return prevStage != null ? prevStage : _currentStage;
    }

    private void HandleVictoryPostFlow()
    {
        if (_isRepeating || !_isAutoAdvance)
        {
            StartStage(_currentStage);
            return;
        }

        if (_autoAdvanceDelaySeconds <= 0)
        {
            StartStage(GetNextOrCurrentStage());
            return;
        }

        // 자동 진행 + 5,10초면 UI 확인 창 요청 후 팝업 띄우기
        OnVictoryConfirmRequested?.Invoke(_autoAdvanceDelaySeconds);
        _flowEvents?.RaiseVictoryConfirmRequested(_autoAdvanceDelaySeconds);

        Debug.Log($"[CombatManager] 승리 확인 창 요청 (대기: {_autoAdvanceDelaySeconds}초)");
    }

    private void HandleDefeatPostFlow()
    {
        if (_isAutoAdvance && _autoAdvanceDelaySeconds <= 0)
        {
            SetRepeating(true);
            StartStage(GetPreviousOrCurrentStage());
            return;
        }

        int delaySeconds = _isAutoAdvance ? _autoAdvanceDelaySeconds : 0;
        int earnedCore = 0;
        int earnedGold = GetEarnedGoldWithBonus();

        OnDefeatConfirmRequested?.Invoke
        (
            CurrentFloorIndex,
            earnedGold,
            earnedCore,
            delaySeconds
        );
        _flowEvents?.RaiseDefeatConfirmRequested
        (
            CurrentFloorIndex, 
            earnedGold, 
            earnedCore, 
            delaySeconds
        );

        Debug.Log($"[CombatManager] 패배 확인 창 요청 (층: {CurrentFloorIndex}, 골드: {earnedGold}, 코어: {earnedCore}, 대기: {delaySeconds}초)");
    }

    private void SetAllShootersCanFire(bool canFire)
    {
        for (int i = _registeredShooters.Count - 1; i >= 0; i--)
        {
            CWeaponShooter shooter = _registeredShooters[i];
            if (shooter == null)
            {
                _registeredShooters.RemoveAt(i);
                continue;
            }

            shooter.SetCanFire(canFire);
        }
    }

    private void EnsureStageEnemyPools(CStageDataSO stageData)
    {
        IReadOnlyList<EnemySpawnWeight> table = stageData.SpawnTable;
        if (table != null)
        {
            for (int i = 0; i < table.Count; i++)
            {
                EnsurePoolForEnemyData(table[i].EnemyData);
            }
        }

        IReadOnlyList<ScriptedWaveData> waves = stageData.ScriptedWaves;
        if (waves != null)
        {
            for (int i = 0; i < waves.Count; i++)
            {
                List<FormationSpawnUnit> units = waves[i]?.Units;
                if (units == null)
                {
                    continue;
                }
                
                for (int j = 0; j < units.Count; j++)
                {
                    FormationSpawnUnit unit = units[j];
                    if (unit == null || unit.EnemyData == null)
                    {
                        continue;
                    }

                    if (unit.IsEliteUnit || unit.EnemyData.EnemyType == EEnemyType.Boss)
                    {
                        continue;
                    }

                    EnsurePoolForEnemyData(unit.EnemyData);
                }
            }
        }
    }

    private void EnsurePoolForEnemyData(CEnemyDataSO enemyData)
    {
        if (enemyData == null)
        {
            return;
        }

        CEnemyController prefab = enemyData.EnemyPrefab != null ? enemyData.EnemyPrefab : _enemyPrefab;
        int capacity = enemyData.PoolCapacity > 0 ? enemyData.PoolCapacity : _enemyPoolCapacity;
        GetOrCreateEnemyPool(prefab, capacity);
    }

    private CObjectPool<CEnemyController> GetOrCreateEnemyPool(CEnemyController prefab, int capacity)
    {
        if (!_enemyPoolsByPrefab.TryGetValue(prefab, out CObjectPool<CEnemyController> pool))
        {
            pool = new CObjectPool<CEnemyController>(prefab, capacity, _poolRoot);
            _enemyPoolsByPrefab.Add(prefab, pool);
        }

        return pool;
    }

    private void RefreshNearestEnemyCache()
    {
        _cachedNearestEnemy = null;
        _cachedNearestSqrDistance = float.MaxValue;
        Vector3 playerPos = _player.Transform.position;

        for (int i = 0; i < _activeEnemies.Count; i++)
        {
            CEnemyController enemy = _activeEnemies[i];
            if (enemy == null || !enemy.IsAlive)
            {
                continue;
            }

            float sqrDist = (enemy.Transform.position - playerPos).sqrMagnitude;
            if (sqrDist < _cachedNearestSqrDistance)
            {
                _cachedNearestSqrDistance = sqrDist;
                _cachedNearestEnemy = enemy;
            }
        }
    }

    private void SpawnRandomEnemy()
    {
        CEnemyDataSO selectedData = PickEnemyByWeight(_currentStage.SpawnTable);
        if (selectedData == null)
        {
            return;
        }

        SpawnEnemy(selectedData, GetSpreadSpawnPosition(), EnemySpawnModifier.Default);
    }
    
    private void SpawnEnemy(CEnemyDataSO enemyData, Vector3 spawnPosition, EnemySpawnModifier modifier)
    {
        if (enemyData == null)
        {
            return;
        }

        CEnemyController prefab = enemyData.EnemyPrefab != null ? enemyData.EnemyPrefab : _enemyPrefab;
        bool isNonPooled = modifier.IsElite || enemyData.EnemyType == EEnemyType.Boss;
        CEnemyController enemy;

        if (isNonPooled)
        {
            enemy = Instantiate(prefab, spawnPosition, Quaternion.identity, _poolRoot);
            if (!enemy.gameObject.activeSelf)
            {
                enemy.gameObject.SetActive(true);
            }

            _nonPooledEnemies.Add(enemy);
        }
        else
        {
            int capacity = enemyData.PoolCapacity > 0 ? enemyData.PoolCapacity : _enemyPoolCapacity;
            CObjectPool<CEnemyController> pool = GetOrCreateEnemyPool(prefab, capacity);
            enemy = pool.Get(spawnPosition, Quaternion.identity);
            _activeEnemyPoolMap[enemy] = pool;
        }
        enemy.Initialize
        (
            enemyData,
            _currentStage.EnemyStatMultiplier,
            _player,
            _damagePipeline,
            modifier
        );

        GetCorridorBounds(out float minZ, out float maxZ, out float minX, out float maxX);
        enemy.SetCorridorBounds(minZ, maxZ, minX, maxX);

        enemy.OnEnemyDied += HandleEnemyDied;
        enemy.OnReadyToReturnPool += HandleEnemyReadyToReturnPool;
        _activeEnemies.Add(enemy);

        if (enemy.IsRequiredClearTarget)
        {
            _aliveRequiredTargets.Add(enemy);
            OnRequiredTargetsChanged?.Invoke(_aliveRequiredTargets.Count);
        }
    }
    
    private void CheckAndSpawnScriptedWaves()
    {
        IReadOnlyList<ScriptedWaveData> waves = _currentStage.ScriptedWaves;
        if (waves == null || waves.Count == 0)
        {
            return;
        }

        float currentProgress = Progress;
        for (int i = 0; i < waves.Count; i++)
        {
            if (i >= _scriptedWaveTriggered.Count || _scriptedWaveTriggered[i])
            {
                continue;
            }

            ScriptedWaveData wave = waves[i];
            if (wave != null && currentProgress >= wave.TriggerProgress)
            {
                _scriptedWaveTriggered[i] = true;
                SpawnScriptedWave(wave);
            }
        }
    }

    private void SpawnScriptedWave(ScriptedWaveData wave)
    {
        if (wave.Units == null || wave.Units.Count == 0)
        {
            return;
        }

        Vector3 forwardToPlayer = _player.Transform.position - _spawnPoint.position;
        forwardToPlayer.y = 0.0f;
        forwardToPlayer = forwardToPlayer.sqrMagnitude > 0.0001f ? forwardToPlayer.normalized : Vector3.right;

        bool spawnedEliteInWave = false;
        bool spawnedBossInWave = false;

        Debug.Log($"[CombatManager] 특수 대형 웨이브 발동: {wave.WaveName}");

        for (int u = 0; u < wave.Units.Count; u++)
        {
            FormationSpawnUnit unit = wave.Units[u];
            if (unit == null || unit.EnemyData == null || unit.Count <= 0)
            {
                continue;
            }

            if (unit.EnemyData.EnemyType == EEnemyType.Boss)
            {
                spawnedBossInWave = true;
            }
            else if (unit.IsEliteUnit)
            {
                spawnedEliteInWave = true;
            }
            

            for (int i = 0; i <unit.Count; i++)
            {
                CalculateFormationOffset
                (
                    unit.Layout,
                    i,
                    unit.Count,
                    out float zOffset,
                    out float extraBackOffset
                );

                float clampedBackOffset = Mathf.Min(unit.DepthOffset + extraBackOffset, Mathf.Max(0.0f, _maxBackSpawnOffset));
                Vector3 spawnPos = _spawnPoint.position;
                spawnPos.z += zOffset;
                spawnPos -= forwardToPlayer * clampedBackOffset;

                SpawnEnemy(unit.EnemyData, spawnPos, unit.ToModifier(zOffset));
            }
        }

        if (spawnedBossInWave)
        {
            OnBossSpawned?.Invoke();
        }
        else if (spawnedEliteInWave)
        {
            OnEliteSpawned?.Invoke();
        }
    }

    private void CalculateFormationOffset
    (
        EFormationLayout layout,
        int index,
        int totalCount,
        out float zOffset,
        out float extraBackOffset
    )
    {
        zOffset = 0.0f;
        extraBackOffset = 0.0f;

        float safeCorridorHalf = Mathf.Max(0.2f, _corridorHalfWidth - 0.5f);
        float halfWidth = Mathf.Min(Mathf.Max(0.2f, _spawnHalfWidth), safeCorridorHalf);

        switch (layout)
        {
            case EFormationLayout.Center:
                if (totalCount > 1)
                {
                    float clusterHalf = Mathf.Min(halfWidth * 0.45f, (totalCount - 1) * 0.45f);
                    float t = (float)index / (totalCount - 1);
                    zOffset = Mathf.Lerp(-clusterHalf, clusterHalf, t);
                }
                break;
            case EFormationLayout.HorizontalWall:
                if (totalCount > 1)
                {
                    float t = (float)index / (totalCount - 1);
                    zOffset = Mathf.Lerp(-halfWidth, halfWidth, t);
                }
                break;
            case EFormationLayout.Flanks:
                float sign = (index % 2 == 0) ? -1.0f : 1.0f;
                int row = index / 2;
                zOffset = sign * Mathf.Max(0.2f, halfWidth - (row * 0.2f));
                extraBackOffset = row * 0.9f;
                break;
            case EFormationLayout.VFormation:
                if (totalCount > 1)
                {
                    float t = (float)index / (totalCount - 1);
                    float normalizedZ = Mathf.Lerp(-1.0f, 1.0f, t);
                    zOffset = normalizedZ * halfWidth;
                    extraBackOffset = Mathf.Abs(normalizedZ) * 2.2f;
                }
                break;
        }
    }

    private Vector3 GetSpreadSpawnPosition()
    {
        Vector3 spawnPosition = _spawnPoint.position;
        float usableHalf = Mathf.Min(_spawnHalfWidth, Mathf.Max(0.1f, _corridorHalfWidth - 0.45f));

        if (usableHalf <= 0.0f)
        {
            return spawnPosition;
        }

        float chosenOffsetZ = UnityEngine.Random.Range(-usableHalf, usableHalf);

        if (!float.IsNaN(_lastSpawnOffsetZ))
        {
            float bestDistance = Mathf.Abs(chosenOffsetZ - _lastSpawnOffsetZ);
            for (int i = 0; i < 5 && bestDistance < _minSpawnZGap; i++)
            {
                float candidate = UnityEngine.Random.Range(-usableHalf, usableHalf);
                float candidateDistance = Mathf.Abs(candidate - _lastSpawnOffsetZ);
                if (candidateDistance > bestDistance)
                {
                    chosenOffsetZ = candidate;
                    bestDistance = candidateDistance;
                }
            }
        }

        _lastSpawnOffsetZ = chosenOffsetZ;
        spawnPosition.z += chosenOffsetZ;
        return spawnPosition;
    }

    private CEnemyDataSO PickEnemyByWeight(IReadOnlyList<EnemySpawnWeight> table)
    {
        if (table == null || table.Count == 0)
        {
            return null;
        }

        float totalWeight = 0.0f;
        for (int i = 0; i < table.Count; i++)
        {
            totalWeight += GetEffectiveSpawnWeight(table[i]);
        }

        if (totalWeight <= 0.0f)
        {
            return table[0].EnemyData;
        }

        float roll = UnityEngine.Random.Range(0.0f, totalWeight);
        float cumulative = 0.0f;

        for (int i = 0; i < table.Count; i++)
        {
            cumulative += GetEffectiveSpawnWeight(table[i]);
            if (roll <= cumulative)
            {
                return table[i].EnemyData;
            }
        }

        return table[0].EnemyData;
    }

    private float GetEffectiveSpawnWeight(EnemySpawnWeight entry)
    {
        float weight = Mathf.Max(0.0f, entry.Weight);
        if (weight <= 0.0f || entry.EnemyData == null)
        {
            return 0.0f;
        }

        if (_state == ECombatState.Horde && entry.EnemyData.EnemyType != EEnemyType.Normal)
        {
            float multiplier = _currentStage != null ? Mathf.Max(1.0f, _currentStage.HordeSpecialWeightMultiplier) : 1.0f;
            weight *= multiplier;
        }

        return weight;
    }

    private void HandleEnemyDied(CEnemyController enemy)
    {
        enemy.OnEnemyDied -= HandleEnemyDied;
        _activeEnemies.Remove(enemy);

        if (_aliveRequiredTargets.Remove(enemy))
        {
            OnRequiredTargetsChanged?.Invoke(_aliveRequiredTargets.Count);
        }

        if (_priorityTarget == enemy)
        {
            ClearPriorityTarget();
        }

        if (!IsCombatActive)
        {
            return;
        }

        _killedCount++;
        _earnedGoldInSession += enemy.RuntimeGoldReward;

        OnSessionGoldChanged?.Invoke(_earnedGoldInSession);
        _flowEvents?.RaiseSessionGoldChanged(_earnedGoldInSession);

        OnProgressChanged?.Invoke(Progress);
        _flowEvents?.RaiseProgressChanged(Progress);

        CheckAndSpawnScriptedWaves();

        if (CanClearStage())
        {
            CompleteStageClear();
            return;
        }

        bool shouldTriggerHorde = false;
        while (_nextHordeIndex < _sortedHordeTriggers.Count && Progress >= _sortedHordeTriggers[_nextHordeIndex])
        {
            _nextHordeIndex++;
            shouldTriggerHorde = true;
        }

        if (shouldTriggerHorde)
        {
            StartHorde();
        }
    }

    private bool CanClearStage()
    {
        if (_currentStage == null || _killedCount < _currentStage.TargetKillCount)
        {
            return false;
        }

        if (HasPendingRequiredWaves())
        {
            return false;
        }

        return !HasAliveRequiredTargets();
    }

    private bool HasPendingRequiredWaves()
    {
        IReadOnlyList<ScriptedWaveData> waves = _currentStage.ScriptedWaves;
        if (waves == null)
        {
            return false;
        }

        for (int i = 0; i < waves.Count; i++)
        {
            if (i < _scriptedWaveTriggered.Count && _scriptedWaveTriggered[i])
            {
                continue;
            }

            ScriptedWaveData wave = waves[i];
            if (wave != null && wave.HasRequiredClearTarget())
            {
                return true;
            }
        }
        return false;
    }

    private bool HasAliveRequiredTargets()
    {
        bool pruned = false;

        for (int i = _aliveRequiredTargets.Count - 1; i >= 0; i--)
        {
            CEnemyController target = _aliveRequiredTargets[i];
            if (target == null || !target.IsAlive)
            {
                _aliveRequiredTargets.RemoveAt(i);
                pruned = true;
            }
        }

        if (pruned)
        {
            OnRequiredTargetsChanged?.Invoke(_aliveRequiredTargets.Count);
        }

        return _aliveRequiredTargets.Count > 0;
    }

    private void CompleteStageClear()
    {
        EndHordeIfActive();
        _state = ECombatState.Clear;
        SetAllShootersCanFire(false);
        ReturnAllActiveProjectiles();
        ReturnAllActiveEnemies();

        OnStageCleared?.Invoke(_currentStage, _earnedGoldInSession);
        PublishStageResult(EStageResultType.Clear);
        HandleVictoryPostFlow();
    }

    private void HandleEnemyReadyToReturnPool(CEnemyController enemy)
    {
        enemy.OnReadyToReturnPool -= HandleEnemyReadyToReturnPool;
        ReturnEnemyToPool(enemy);
    }

    private void HandlePlayerDeath()
    {
        if (!IsCombatActive)
        {
            return;
        }

        _state = ECombatState.Fail;
        _hordeRemainingTime = 0.0f;
        SetAllShootersCanFire(false);
        ReturnAllActiveProjectiles();

        OnStageFailed?.Invoke(_currentStage, _earnedGoldInSession);
        PublishStageResult(EStageResultType.Fail);
        HandleDefeatPostFlow();
    }

    private void ReturnEnemyToPool(CEnemyController enemy)
    {
        if (enemy == null)
        {
            return;
        }

        if (_nonPooledEnemies.Remove(enemy))
        {
            enemy.OnEnemyDied -= HandleEnemyDied;
            enemy.OnReadyToReturnPool -= HandleEnemyReadyToReturnPool;
            Destroy(enemy.gameObject);
            return;
        }

        if (_activeEnemyPoolMap.TryGetValue(enemy, out CObjectPool<CEnemyController> pool))
        {
            _activeEnemyPoolMap.Remove(enemy);
            pool.Return(enemy);
        }
        else
        {
            enemy.gameObject.SetActive(false);
        }
    }

    private void ReturnAllActiveEnemies()
    {
        _returnBuffer.Clear();
        foreach (CEnemyController enemy in _activeEnemyPoolMap.Keys)
        {
            _returnBuffer.Add(enemy);
        }

        foreach (CEnemyController enemy in _nonPooledEnemies)
        {
            _returnBuffer.Add(enemy);
        }

        for (int i = 0; i < _returnBuffer.Count; i++)
        {
            CEnemyController enemy = _returnBuffer[i];
            if (enemy != null)
            {
                enemy.OnEnemyDied -= HandleEnemyDied;
                enemy.OnReadyToReturnPool -= HandleEnemyReadyToReturnPool;
                ReturnEnemyToPool(enemy);
            }
        }

        ClearPriorityTarget();
        _cachedNearestEnemy = null;
        _returnBuffer.Clear();
        _activeEnemies.Clear();
        _activeEnemyPoolMap.Clear();
        _nonPooledEnemies.Clear();

        if (_aliveRequiredTargets.Count > 0)
        {
            _aliveRequiredTargets.Clear();
            OnRequiredTargetsChanged?.Invoke(0);
        }
    }

    private void SubscribeFlowEvents()
    {
        if (_flowEvents == null)
        {
            return;
        }

        _flowEvents.OnAutoAdvanceChanged += SetAutoAdvance;
        _flowEvents.OnAutoAdvanceDelayChanged += SetAutoAdvanceDelay;
        _flowEvents.OnNextStageRequested += SelectNextStage;
        _flowEvents.OnRepeatStageRequested += SelectRepeatStage;
        _flowEvents.OnPreviousStageRequested += SelectPreviousStage;
        _flowEvents.OnRetryStageRequested += SelectRetryStage;
        _flowEvents.OnChallengeNextFloorRequested += HandleChallengeNextFloorRequested;
        _flowEvents.OnRetreatToCampRequested += RetreatToCamp;
    }

    private void UnsubscribeFlowEvents()
    {
        if (_flowEvents == null)
        {
            return;
        }

        _flowEvents.OnAutoAdvanceChanged -= SetAutoAdvance;
        _flowEvents.OnAutoAdvanceDelayChanged -= SetAutoAdvanceDelay;
        _flowEvents.OnNextStageRequested -= SelectNextStage;
        _flowEvents.OnRepeatStageRequested -= SelectRepeatStage;
        _flowEvents.OnPreviousStageRequested -= SelectPreviousStage;
        _flowEvents.OnRetryStageRequested -= SelectRetryStage;
        _flowEvents.OnChallengeNextFloorRequested -= HandleChallengeNextFloorRequested;
        _flowEvents.OnRetreatToCampRequested -= RetreatToCamp;
    }

    [ContextMenu("Test/Select Next Floor")]
    private void HandleChallengeNextFloorRequested()
    {
        ChallengeNextFloor();
    }

    private void PublishStageResult(EStageResultType resultType)
    {
        if (_flowEvents == null || _currentStage == null)
        {
            return;
        }

        bool isClear = resultType == EStageResultType.Clear;
        StageResultData result = new StageResultData
        {
            ResultType = resultType,
            FloorIndex = _currentStage.FloorIndex,
            EarnedGold = GetEarnedGoldWithBonus(),
            ClearCoreReward = isClear ? _currentStage.ClearCoreReward : 0,
            ClearTicketReward = isClear ? _currentStage.ClearTicketReward : 0,
            UnlockFeatureId = isClear ? _currentStage.UnlockFeatureId : string.Empty
        };

        _flowEvents.RaiseStageResult(result);
    }

    /// <summary>
    /// 결과 창에 보여 줄 골드. 오퍼레이터의 재화 획득량 증가를 적용한 실제 지급액
    /// 지급은 CCurrencyControllerStage가 하므로 계산식(배율을 곱하고 소수점 버림)을 같게 유지
    /// </summary>
    private int GetEarnedGoldWithBonus()
    {
        if (CSkillSystem.Instance == null)
        {
            return _earnedGoldInSession;
        }

        return Mathf.FloorToInt(_earnedGoldInSession * CSkillSystem.Instance.Buffs.GetMultiplier(SkillEffectType.GoldGainUp));
    }

    private void InitializeStageWaveTrackers(CStageDataSO stageData)
    {
        _sortedHordeTriggers.Clear();
        _nextHordeIndex = 0;

        IReadOnlyList<float> multiTriggers = stageData.HordeTriggerProgresses;
        if (multiTriggers != null && multiTriggers.Count > 0)
        {
            for (int i = 0; i < multiTriggers.Count; i++)
            {
                if (multiTriggers[i] > 0.0f)
                {
                    _sortedHordeTriggers.Add(multiTriggers[i]);
                }
            }

            _sortedHordeTriggers.Sort();
        }
        else if (stageData.HordeTriggerProgress > 0.0f)
        {
            _sortedHordeTriggers.Add(stageData.HordeTriggerProgress);
        }

        _scriptedWaveTriggered.Clear();
        IReadOnlyList<ScriptedWaveData> waves = stageData.ScriptedWaves;
        if (waves != null)
        {
            for (int i = 0; i < waves.Count; i++)
            {
                _scriptedWaveTriggered.Add(false);
            }
        }
    }

    private void GetCorridorBounds(out float minZ, out float maxZ, out float minX, out float maxX)
    {
        float centerZ = _spawnPoint.position.z;
        float corridorHalf = Mathf.Max(0.3f, _corridorHalfWidth);
        minZ = centerZ - corridorHalf;
        maxZ = centerZ + corridorHalf;

        float playerX = _player.Transform.position.x;
        float spawnX = _spawnPoint.position.x;
        float forwardDirX = Mathf.Sign(playerX - spawnX);
        if (Mathf.Approximately(playerX, spawnX))
        {
            forwardDirX = 1.0f;
        }

        float backLimitX = spawnX - (forwardDirX * Mathf.Max(0.0f, _maxBackSpawnOffset));
        minX = Mathf.Min(playerX, backLimitX);
        maxX = Mathf.Max(playerX, backLimitX);
    }

    private void EndHordeIfActive()
    {
        bool wasHorde = _state == ECombatState.Horde;
        _hordeRemainingTime = 0.0f;

        if (wasHorde)
        {
            OnHordeEnded?.Invoke();
            _flowEvents.RaiseHordeEnded();
        }
    }
}
