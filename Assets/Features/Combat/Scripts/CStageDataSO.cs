using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct EnemySpawnWeight
{
    public CEnemyDataSO EnemyData;
    public float Weight;
}

[CreateAssetMenu(fileName = "StageData", menuName = "ScriptableObjects/Combat/StageData")]
public class CStageDataSO : ScriptableObject
{
    #region Inspector
    [Header("Stage Info")]
    [SerializeField] private int _floorIndex;
    [SerializeField] private int _targetKillCount = 30;
    [SerializeField] private int _maxActiveEnemies = 25;
    [SerializeField] private float _enemyStatMultiplier = 1.0f;
    [SerializeField] private float _baseSpawnInterval = 1.2f;

    [Header("Horde Settings")]
    [SerializeField][Range(0.0f, 1.0f)] private float _hordeTriggerProgress = 0.7f;
    [SerializeField] private float _hordeSpawnInterval = 0.4f;
    [SerializeField] private float _hordeDuration = 10.0f;
    [SerializeField] private float _hordeSpecialWeightMultiplier = 2.5f;

    [Header("Spawn Table")]
    [SerializeField] private List<EnemySpawnWeight> _spawnTable = new List<EnemySpawnWeight>();

    [Header("Clear Rewards")]
    [SerializeField] private int _clearCoreReward = 10;
    [SerializeField] private int _clearTicketReward = 1;
    [SerializeField] private string _unlockFeatureId;   // NPC 해금용
    #endregion

    #region Properties
    public int FloorIndex => _floorIndex;
    public int TargetKillCount => _targetKillCount;
    public int MaxActiveEnemies => _maxActiveEnemies;
    public float EnemyStatMultiplier => _enemyStatMultiplier;
    public float BaseSpawnInterval => _baseSpawnInterval;
    public float HordeTriggerProgress => _hordeTriggerProgress;
    public float HordeSpawnInterval => _hordeSpawnInterval;
    public float HordeDuration => _hordeDuration;
    public IReadOnlyList<EnemySpawnWeight> SpawnTable => _spawnTable;
    public int ClearCoreReward => _clearCoreReward;
    public int ClearTicketReward => _clearTicketReward;
    public string UnlockFeatureId => _unlockFeatureId;
    public float HordeSpecialWeightMultiplier => _hordeSpecialWeightMultiplier;
    #endregion
}
