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

public class CCombatManager : MonoBehaviour
{
    #region Inspector
    [Header("References")]
    [SerializeField] private CPlayerController _player;
    [SerializeField] private CPlayerStat _playerStat;
    [SerializeField] private CWeaponShooter _playerShooter;
    [SerializeField] private Transform _spawnPoint;

    [Header("Pool Prefabs & Capacities")]
    [SerializeField] private CEnemyController _enemyPrefab;
    [SerializeField] private int _enemyPoolCapacity = 30;
    [SerializeField] private CProjectile _projectilePrefab;
    [SerializeField] private int _projectilePoolCapacity = 40;
    [SerializeField] private Transform _poolRoot;
    #endregion

    #region Fields
    private CDamagePipeline _damagePipeline;
    private CObjectPool<CEnemyController> _enemyPool;
    private CObjectPool<CProjectile> _projectilePool;

    private CStageDataSO _currentStage;
    private ECombatState _state;

    private readonly List<CEnemyController> _activeEnemies = new List<CEnemyController>();
    private IDamageable _cachedNearestEnemy;
    private float _cachedNearestSqrDistance;

    private int _killedCount;
    private int _earnedGoldInSession;
    private float _spawnTimer;
    private bool _hordeTriggered;
    #endregion

    #region Properties
    public CDamagePipeline DamagePipeline => _damagePipeline;
    public CObjectPool<CProjectile> ProjectilePool => _projectilePool;
    public ECombatState State => _state;
    public IReadOnlyList<CEnemyController> ActiveEnemies => _activeEnemies;
    public float Progress => _currentStage == null ? 0.0f
        : Mathf.Clamp01((float)_killedCount / _currentStage.TargetKillCount);
    #endregion

    public event Action<float> OnProgressChanged;
    public event Action<int> OnSessionGoldChanged;
    public event Action<CStageDataSO, int> OnStageCleared;
    public event Action<CStageDataSO, int> OnStageFailed;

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

        _enemyPool = new CObjectPool<CEnemyController>(_enemyPrefab, _enemyPoolCapacity, _poolRoot);
        _projectilePool = new CObjectPool<CProjectile>(_projectilePrefab, _projectilePoolCapacity, _poolRoot);
    }

    private void OnEnable()
    {
        _player.OnDeath += HandlePlayerDeath;
    }

    private void OnDisable()
    {
        _player.OnDeath -= HandlePlayerDeath;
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

        ReturnAllActiveEnemies();
        _player.ResetForStage();
        _playerShooter.Initalize(this, _projectilePool, _playerStat.FinalStat);

        _state = ECombatState.Battle;
        OnProgressChanged?.Invoke(0.0f);
        OnSessionGoldChanged?.Invoke(0);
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

        CEnemyController enemy = _enemyPool.Get(_spawnPoint.position, Quaternion.identity);
        enemy.Initialize
        (
            selectedData,
            _currentStage.EnemyStatMultiplier,
            _player,
            _damagePipeline
        );

        enemy.OnEnemyDied += HandleEnemyDied;
        _activeEnemies.Add(enemy);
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
            totalWeight += table[i].Weight;
        }

        float roll = UnityEngine.Random.Range(0.0f, totalWeight);
        float cumulative = 0.0f;

        for (int i = 0; i < table.Count; i++)
        {
            cumulative += table[i].Weight;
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
        _enemyPool.Return(enemy);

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
            _playerShooter.SetCanFire(false);
            ReturnAllActiveEnemies();
            OnStageCleared?.Invoke(_currentStage, _earnedGoldInSession);
            // TODO: UniTask 기반 5초 후 자동 다음 스테이지 연동
        }
    }

    private void HandlePlayerDeath()
    {
        if (_state != ECombatState.Battle && _state != ECombatState.Horde)
        {
            return;
        }

        _state = ECombatState.Fail;
        _playerShooter.SetCanFire(false);
        OnStageFailed?.Invoke(_currentStage, _earnedGoldInSession);
        // TODO: 사망 판업 및 미조작시 5초 후 자동 재시작 연결
    }

    private void ReturnAllActiveEnemies()
    {
        for (int i = 0; i < _activeEnemies.Count; i++)
        {
            if (_activeEnemies[i] != null)
            {
                _activeEnemies[i].OnEnemyDied -= HandleEnemyDied;
                _enemyPool.Return(_activeEnemies[i]);
            }
        }

        _activeEnemies.Clear();
        _cachedNearestEnemy = null;
    }
}
