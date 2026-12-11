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
    [SerializeField] private List<CStageDataSO> _stages = new List<CStageDataSO>();
    [SerializeField] private int _defaultFloorIndex = 0;
    [SerializeField] private bool _autoStartOnStart = true;

    [Header("References")]
    [SerializeField] private CPlayerController _player;
    [SerializeField] private CPlayerStat _playerStat;
    [SerializeField] private CWeaponShooter _playerShooter;
    [SerializeField] private Transform _spawnPoint;

    [Header("Spawn Settings")]
    [SerializeField] private float _spawnHalfWidth = 2.0f;

    [Header("Pool Prefabs & Capacities")]
    [SerializeField] private CEnemyController _enemyPrefab;
    [SerializeField] private int _enemyPoolCapacity = 30;
    [SerializeField] private CProjectile _projectilePrefab;
    [SerializeField] private int _projectilePoolCapacity = 40;
    [SerializeField] private Transform _poolRoot;
    #endregion

    #region Fields
    // 마을/엘리베이터 에서 전투 씬 넘오올 때 요청한 층 번호 임시로 보관하는 곳
    private static int? _pendingFloorIndex;

    private CDamagePipeline _damagePipeline;
    private CObjectPool<CProjectile> _projectilePool;

    private readonly Dictionary<CEnemyController, CObjectPool<CEnemyController>> _enemyPoolsByPrefab =
        new Dictionary<CEnemyController, CObjectPool<CEnemyController>>();
    private readonly Dictionary<CEnemyController, CObjectPool<CEnemyController>> _activeEnemyPoolMap =
        new Dictionary<CEnemyController, CObjectPool<CEnemyController>>();

    private CStageDataSO _currentStage;
    private ECombatState _state;

    private readonly List<CEnemyController> _activeEnemies = new List<CEnemyController>();
    private readonly List<CEnemyController> _returnBuffer = new List<CEnemyController>(32);
    private readonly List<CWeaponShooter> _registeredShooters = new List<CWeaponShooter>(8);

    private IDamageable _cachedNearestEnemy;
    private float _cachedNearestSqrDistance;

    private int _killedCount;
    private int _earnedGoldInSession;
    private float _spawnTimer;
    private bool _hordeTriggered;
    #endregion

    #region Properties
    public CStageDataSO CurrentStage => _currentStage;
    public int CurrentFloorIndex => _currentStage != null ? _currentStage.FloorIndex : _defaultFloorIndex;
    public bool HasNextStage => GetStageByFloor(CurrentFloorIndex + 1) != null;
    public CDamagePipeline DamagePipeline => _damagePipeline;
    public CObjectPool<CProjectile> ProjectilePool => _projectilePool;
    public ECombatState State => _state;
    public bool IsCombatActive => _state == ECombatState.Battle || _state == ECombatState.Horde;
    public int RegisteredShooterCount => _registeredShooters.Count;
    public IReadOnlyList<CEnemyController> ActiveEnemies => _activeEnemies;
    public float Progress => _currentStage == null || _currentStage.TargetKillCount <= 0 ? 0.0f
        : Mathf.Clamp01((float)_killedCount / _currentStage.TargetKillCount);
    #endregion

    public event Action<float> OnProgressChanged;
    public event Action<int> OnSessionGoldChanged;
    public event Action<CStageDataSO, int> OnStageCleared;
    public event Action<CStageDataSO, int> OnStageFailed;
    public event Action<CStageDataSO, int> OnStageRetreated;

    /// <summary>
    /// 마을/엘베 씬에서 전투 씬 로드전에 호출하여 진입할 층 지정
    /// </summary>
    public static void SetPendingFloorIndex(int floorIndex)
    {
        _pendingFloorIndex = floorIndex;
    }

    private void Start()
    {
        if (!_autoStartOnStart || _currentStage != null)
        {
            return;
        }

        int targetFloor = _pendingFloorIndex ?? _defaultFloorIndex;
        _pendingFloorIndex = null;

        if (!StartStageByFloor(targetFloor) && _stages.Count > 0)
        {
            Debug.LogWarning($"[CombatManager] {targetFloor}층 데이터가 없어 1 스테이지로 시작합니다.");
            StartStage(_stages[0]);
        }
    }

    public CStageDataSO GetStageByFloor(int floorIndex)
    {
        for (int i = 0; i < _stages.Count; i++)
        {
            if (_stages[i] != null && _stages[i].FloorIndex == floorIndex)
            {
                return _stages[i];
            }
        }

        return null;
    }

    public bool StartStageByFloor(int floorIndex)
    {
        CStageDataSO stageData = GetStageByFloor(floorIndex);
        if (stageData == null)
        {
            Debug.LogWarning($"[CombatManager] {floorIndex}층에 해당하는 CStageDataSO를 찾을 수 없습니다.");
            return false;
        }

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

        GetOrCreateEnemyPool(_enemyPrefab, _enemyPoolCapacity);
        _projectilePool = new CObjectPool<CProjectile>(_projectilePrefab, _projectilePoolCapacity, _poolRoot);

        RegisterShooter(_playerShooter);
    }

    private void OnEnable()
    {
        _player.OnDeath += HandlePlayerDeath;
    }

    private void OnDisable()
    {
        _player.OnDeath -= HandlePlayerDeath;
    }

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
        _hordeTriggered = false;

        EnsureStageEnemyPools(stageData);
        ReturnAllActiveEnemies();
        ReturnAllActiveProjectiles();

        _player.ResetForStage();
        _state = ECombatState.Battle;

        _playerShooter.Initalize(this, _projectilePool, _playerStat.FinalStat);
        SetAllShootersCanFire(true);
        
        OnProgressChanged?.Invoke(0.0f);
        OnSessionGoldChanged?.Invoke(0);
    }

    public void ReturnAllActiveProjectiles()
    {
        if (_projectilePool != null)
        {
            _projectilePool.ReturnAllActive();
        }
    }

    public IDamageable GetCachedNearestEnemy(float maxRange)
    {
        if (_cachedNearestEnemy == null || !_cachedNearestEnemy.IsAlive)
        {
            return null;
        }
        
        return _cachedNearestSqrDistance <= (maxRange * maxRange) ? _cachedNearestEnemy : null;
    }

    public IDamageable GetNearestEnemy(Vector3 origin, float maxRange)
    {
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

    private void Update()
    {
        if (_state != ECombatState.Battle && _state != ECombatState.Horde)
        {
            return;
        }

        RefreshNearestEnemyCache();

        if (_activeEnemies.Count >= _currentStage.MaxActiveEnemies)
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
        if (table == null)
        {
            return;
        }

        for (int i = 0; i < table.Count; i++)
        {
            CEnemyDataSO enemyData = table[i].EnemyData;
            if (enemyData == null)
            {
               continue; 
            }

            CEnemyController prefab = enemyData.EnemyPrefab != null ? enemyData.EnemyPrefab : _enemyPrefab;
            int capacity = enemyData.PoolCapacity > 0 ? enemyData.PoolCapacity : _enemyPoolCapacity;
            GetOrCreateEnemyPool(prefab, capacity);
        }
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

        CEnemyController prefab = selectedData.EnemyPrefab != null ? selectedData.EnemyPrefab : _enemyPrefab;
        int capacity = selectedData.PoolCapacity > 0 ? selectedData.PoolCapacity : _enemyPoolCapacity;
        CObjectPool<CEnemyController> pool = GetOrCreateEnemyPool(prefab, capacity);

        Vector3 spawnPosition = GetSpreadSpawnPosition();
        CEnemyController enemy = pool.Get(spawnPosition, Quaternion.identity);
        enemy.Initialize
        (
            selectedData,
            _currentStage.EnemyStatMultiplier,
            _player,
            _damagePipeline
        );

        enemy.OnEnemyDied += HandleEnemyDied;
        enemy.OnReadyToReturnPool += HandleEnemyReadyToReturnPool;
        _activeEnemies.Add(enemy);
        _activeEnemyPoolMap[enemy] = pool;
    }

    private Vector3 GetSpreadSpawnPosition()
    {
        Vector3 spawnPosition = _spawnPoint.position;

        if (_spawnHalfWidth <= 0.0f)
        {
            return spawnPosition;
        }

        spawnPosition.z += UnityEngine.Random.Range(-_spawnHalfWidth, _spawnHalfWidth);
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
            totalWeight += Mathf.Max(0.0f, table[i].Weight);
        }

        if (totalWeight <= 0.0f)
        {
            return table[0].EnemyData;
        }

        float roll = UnityEngine.Random.Range(0.0f, totalWeight);
        float cumulative = 0.0f;

        for (int i = 0; i < table.Count; i++)
        {
            cumulative += Mathf.Max(0.0f, table[i].Weight);
            if (roll <= cumulative)
            {
                return table[i].EnemyData
;            }
        }

        return table[0].EnemyData;
    }

    private void HandleEnemyDied(CEnemyController enemy)
    {
        enemy.OnEnemyDied -= HandleEnemyDied;
        _activeEnemies.Remove(enemy);

        if (_state != ECombatState.Battle && _state != ECombatState.Horde)
        {
            return;
        }

        _killedCount++;
        _earnedGoldInSession += enemy.Data.GoldReward;

        OnSessionGoldChanged?.Invoke(_earnedGoldInSession);
        OnProgressChanged?.Invoke(Progress);

        if (!_hordeTriggered && Progress >= _currentStage.HordeTriggerProgress)
        {
            _hordeTriggered = true;
            _state = ECombatState.Horde;
            //TODO : UniTask기반으로 호드 지속시간 타이머 연결
        }

        if (_killedCount >= _currentStage.TargetKillCount)
        {
            _state = ECombatState.Clear;
            SetAllShootersCanFire(false);
            ReturnAllActiveProjectiles();
            ReturnAllActiveEnemies();
            OnStageCleared?.Invoke(_currentStage, _earnedGoldInSession);
            // TODO: UniTask 기반 5초 후 자동 다음 스테이지 연동
        }
    }

    private void HandleEnemyReadyToReturnPool(CEnemyController enemy)
    {
        enemy.OnReadyToReturnPool -= HandleEnemyReadyToReturnPool;
        ReturnEnemyToPool(enemy);
    }

    private void HandlePlayerDeath()
    {
        if (_state != ECombatState.Battle && _state != ECombatState.Horde)
        {
            return;
        }

        _state = ECombatState.Fail;
        SetAllShootersCanFire(false);
        ReturnAllActiveProjectiles();
        OnStageFailed?.Invoke(_currentStage, _earnedGoldInSession);
        // TODO: 사망 판업 및 미조작시 5초 후 자동 재시작 연결
    }

    private void ReturnEnemyToPool(CEnemyController enemy)
    {
        if (enemy == null)
        {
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

        _returnBuffer.Clear();
        _activeEnemies.Clear();
        _activeEnemyPoolMap.Clear();
        _cachedNearestEnemy = null;
    }

    public void RetreatToTown()
    {
        bool wasCombatActive = IsCombatActive;

        _state = ECombatState.Ready;
        SetAllShootersCanFire(false);
        ReturnAllActiveProjectiles();
        ReturnAllActiveEnemies();

        // 전투 이탈 시 누적 골드 정산 이벤트 발생
        if (wasCombatActive)
        {
            OnStageRetreated?.Invoke(_currentStage, _earnedGoldInSession);
        }
    }
}
