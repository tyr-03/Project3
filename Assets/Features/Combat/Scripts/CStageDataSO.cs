using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct EnemySpawnWeight
{
    public CEnemyDataSO EnemyData;
    public float Weight;
}

public enum EFormationLayout
{
    Center,          // 중앙 스폰
    HorizontalWall,  // 복도 폭 전체 가로 일렬 벽
    Flanks,          // 좌우 양 끝 측면 돌파시키는 대형
    VFormation       // 중앙 선두 + V자 대형
}

[Serializable]
public struct EnemySpawnModifier
{
    public float ScaleMultiplier;
    public float HpMultiplier;
    public float AttackMultiplier;
    public float MoveSpeedMultiplier;
    public float GoldMultiplier;
    public bool UseTintColor;
    public Color TintColor;
    public bool OverrideLaneOffsetZ;
    public float LaneOffsetZ;

    public bool IsGiant => ScaleMultiplier > 1.01f;

    public static EnemySpawnModifier Default => new EnemySpawnModifier
    {
        ScaleMultiplier = 1.0f,
        HpMultiplier = 1.0f,
        AttackMultiplier = 1.0f,
        MoveSpeedMultiplier = 1.0f,
        GoldMultiplier = 1.0f,
        UseTintColor = true,
        TintColor = Color.white,
        OverrideLaneOffsetZ = false,
        LaneOffsetZ = 0.0f
    };
}

[Serializable]
public class FormationSpawnUnit
{
    public CEnemyDataSO EnemyData;
    [Min(1)] public int Count = 1;
    public EFormationLayout Layout = EFormationLayout.Center;
    [Tooltip("스폰선보다 뒤쪽으로 물려 배치할 거리")]
    public float DepthOffset = 0.0f;

    [Header("Giant / Variant Options")]
    [Min(0.5f)] public float ScaleMultiplier = 1.0f;
    [Min(0.1f)] public float HpMultiplier = 1.0f;
    [Min(0.1f)] public float AttackMultiplier = 1.0f;
    [Min(0.1f)] public float MoveSpeedMultiplier = 1.0f;
    [Min(0.1f)] public float GoldMultiplier = 1.0f;
    public bool UseTintColor = false;
    public Color TintColor = new Color(1.0f, 0.35f, 0.35f, 1.0f);

    public EnemySpawnModifier ToModifier(float laneOffsetZ)
    {
        return new EnemySpawnModifier
        {
            ScaleMultiplier = ScaleMultiplier > 0.0f ? ScaleMultiplier : 1.0f,
            HpMultiplier = HpMultiplier > 0.0f ? HpMultiplier : 1.0f,
            AttackMultiplier = AttackMultiplier > 0.0f ? AttackMultiplier : 1.0f,
            MoveSpeedMultiplier = MoveSpeedMultiplier > 0.0f ? MoveSpeedMultiplier : 1.0f,
            GoldMultiplier = GoldMultiplier > 0.0f ? GoldMultiplier : 1.0f,
            UseTintColor = UseTintColor,
            TintColor = TintColor,
            OverrideLaneOffsetZ = true,
            LaneOffsetZ = laneOffsetZ
        };
    }
}

[Serializable]
public class ScriptedWaveData
{
    public string WaveName = "Special Wave";
    [Range(0.0f, 1.0f)] public float TriggerProgress = 0.5f;
    public List<FormationSpawnUnit> Units = new List<FormationSpawnUnit>();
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
    [Tooltip("비워 둘 시 1회 사용")]
    [SerializeField][Range(0.0f, 1.0f)] private List<float> _hordeTriggerProgresses = new List<float>(); 
    [SerializeField] private float _hordeSpawnInterval = 0.4f;
    [SerializeField] private float _hordeDuration = 10.0f;
    [SerializeField] private float _hordeSpecialWeightMultiplier = 2.5f;

    [Header("Spawn Table")]
    [SerializeField] private List<EnemySpawnWeight> _spawnTable = new List<EnemySpawnWeight>();

    [Header("Scripted Formations & Giant Waves")]
    [SerializeField] private List<ScriptedWaveData> _scriptedWaves = new List<ScriptedWaveData>();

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
    public IReadOnlyList<float> HordeTriggerProgresses => _hordeTriggerProgresses;
    public float HordeSpawnInterval => _hordeSpawnInterval;
    public float HordeDuration => _hordeDuration;
    public float HordeSpecialWeightMultiplier => _hordeSpecialWeightMultiplier;
    public IReadOnlyList<EnemySpawnWeight> SpawnTable => _spawnTable;
    public IReadOnlyList<ScriptedWaveData> ScriptedWaves => _scriptedWaves;
    public int ClearCoreReward => _clearCoreReward;
    public int ClearTicketReward => _clearTicketReward;
    public string UnlockFeatureId => _unlockFeatureId;
    #endregion
}