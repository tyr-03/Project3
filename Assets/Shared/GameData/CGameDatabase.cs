using System.Collections.Generic;
using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// [CM-03] 동료 / 스킬 / 장비 / 스탯 지표 / 강화 테이블 SO 전체를 모아 관리하는 DB 매니저
/// 씬에 하나만 두고, 다른 시스템은 CGameDatabase.Instance로 ID 조회
/// </summary>
public class CGameDatabase : MonoBehaviour
{
    #region 싱글톤
    public static CGameDatabase Instance { get; private set; }
    #endregion

    #region 인스펙터
    [SerializeField] private List<CCompanionData> companions = new List<CCompanionData>();
    [SerializeField] private List<CSkillData> skills = new List<CSkillData>();
    [SerializeField] private List<CEquipmentData> equipments = new List<CEquipmentData>();
    [SerializeField] private List<CStatUpgradeData> statUpgrades = new List<CStatUpgradeData>();
    [SerializeField] private List<CUpgradeTableData> upgradeTables = new List<CUpgradeTableData>();
    #endregion

    #region 내부 변수
    private readonly Dictionary<string, CCompanionData> companionMap = new Dictionary<string, CCompanionData>();

    // 튜토리얼 존 전용 동료. ID 조회만 되고 AllCompanions / GetCompanionsByType(뽑기, 목록)에는 나오지 않음
    private CCompanionData tutorialCompanion;

    private readonly Dictionary<string, CSkillData> skillMap = new Dictionary<string, CSkillData>();

    private readonly Dictionary<string, CEquipmentData> equipmentMap = new Dictionary<string, CEquipmentData>();

    private readonly Dictionary<string, CStatUpgradeData> statUpgradeMap = new Dictionary<string, CStatUpgradeData>();

    // 스탯 종류로 조회하기 위한 맵 (스탯 종류마다 SO는 하나)
    private readonly Dictionary<StatType, CStatUpgradeData> statTypeMap = new Dictionary<StatType, CStatUpgradeData>();

    private readonly Dictionary<string, CUpgradeTableData> tableMap = new Dictionary<string, CUpgradeTableData>();
    #endregion

    #region 프로퍼티
    // ----- 조회 ------
    public CCompanionData GetCompanion(string id)
    {
        if (tutorialCompanion != null && tutorialCompanion.Id == id)
        {
            return tutorialCompanion;
        }

        return companionMap.TryGetValue(id, out CCompanionData v) ? v : null;
    }

    public CSkillData GetSkill(string id) => skillMap.TryGetValue(id, out var v) ? v : null;
    public CEquipmentData GetEquipment(string id) => equipmentMap.TryGetValue(id, out var v) ? v : null;
    public CStatUpgradeData GetStatUpgrade(string id) => statUpgradeMap.TryGetValue(id, out var v) ? v : null;
    public CStatUpgradeData GetStatUpgrade(StatType type) => statTypeMap.TryGetValue(type, out var v) ? v : null;
    public CUpgradeTableData GetUpgradeTable(string id) => tableMap.TryGetValue(id, out var v) ? v : null;

    public IEnumerable<CCompanionData> AllCompanions => companionMap.Values;
    public IEnumerable<CEquipmentData> AllEquipments => equipmentMap.Values;
    public IEnumerable<CStatUpgradeData> AllStatUpgrades => statUpgradeMap.Values;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        Build();
    }
    #endregion

    #region 커스텀 (private)
    private void Build()
    {
        BuildMap(companions, companionMap, "Companion");
        BuildMap(skills, skillMap, "Skill");
        BuildMap(equipments, equipmentMap, "Equipment");
        BuildMap(statUpgrades, statUpgradeMap, "StatUpgrade");
        BuildMap(upgradeTables, tableMap, "UpgradeTable");
        BuildStatTypeMap();
        ValidateReferences();
    }

    private static void BuildMap<T>(List<T> source, Dictionary<string, T> map, string label) where T : ScriptableObject, IDataId
    {
        map.Clear();

        foreach (var item in source)
        {
            if (item == null)
            {
                Debug.LogWarning($"[GameDatabase] {label} 목록에 빈 항목이 있음.");
                continue;
            }

            if (string.IsNullOrEmpty(item.Id))
            {
                Debug.LogWarning($"[GameDatabase] {label} '{item.name}'의 ID가 비어 있음.");
                continue;
            }

            if (!map.TryAdd(item.Id, item))
            {
                Debug.LogError($"[GameDatabase] {label} 중복 ID: {item.Id} ('{item.name}')");
            }
        }
    }

    /// <summary>
    /// 스탯 종류별 맵 구성. 같은 종류의 스탯 SO가 둘 이상이면 오류 로그
    /// </summary>
    private void BuildStatTypeMap()
    {
        statTypeMap.Clear();

        foreach (var s in statUpgradeMap.Values)
        {
            if (!statTypeMap.TryAdd(s.statType, s))
            {
                Debug.LogError($"[GameDatabase] 스탯 종류 중복: {s.statType} ('{s.Id}')");
            }
        }
    }

    /// <summary>
    /// 누락된 참조 확인 (스킬 / 강화 테이블 / 스탯 지표)
    /// </summary>
    private void ValidateReferences()
    {
        foreach (var c in companionMap.Values)
        {
            if (c.skill == null)
            {
                Debug.LogWarning($"[GameDatabase] 동료 '{c.Id}'에 스킬이 없음. (오퍼레이터가 아니라면 확인 필요)");
            }

            if (c.upgradeTable == null)
            {
                Debug.LogWarning($"[GameDatabase] 동료 '{c.Id}'에 강화 테이블이 없음.");
            }
        }

        foreach (var e in equipmentMap.Values)
        {
            if (e.upgradeTable == null)
            {
                Debug.LogWarning($"[GameDatabase] 장비 '{e.Id}'에 강화 테이블이 없음.");
            }
        }

        // 강화 대상 스탯 6종이 모두 등록되어 있는지 확인
        foreach (StatType type in System.Enum.GetValues(typeof(StatType)))
        {
            if (!statTypeMap.ContainsKey(type))
            {
                Debug.LogWarning($"[GameDatabase] 스탯 지표 '{type}'가 등록되지 않음.");
            }
        }
    }

#if UNITY_EDITOR
    /// <summary>
    /// 인스펙터 우클릭 메뉴: 프로젝트 안의 모든 SO를 목록에 자동 등록
    /// </summary>
    [ContextMenu("Collect All Data From Project")]
    private void CollectAll()
    {
        Undo.RecordObject(this, "Collect GameData");

        companions = FindAll<CCompanionData>();
        companions.RemoveAll(c => c.isTutorial); // 튜토리얼 존 전용 동료는 뽑기 / 목록에 나오지 않도록 제외
        skills = FindAll<CSkillData>();
        equipments = FindAll<CEquipmentData>();
        statUpgrades = FindAll<CStatUpgradeData>();
        upgradeTables = FindAll<CUpgradeTableData>();

        EditorUtility.SetDirty(this);

        Debug.Log($"[GameDatabase] 수집 완료 - 동료 {companions.Count}, 스킬 {skills.Count}, 장비 {equipments.Count}, 스탯 지표 {statUpgrades.Count}, 강화 테이블 {upgradeTables.Count}");
    }

    private static List<T> FindAll<T>() where T : ScriptableObject
    {
        var list = new List<T>();

        foreach (var guid in AssetDatabase.FindAssets("t:" + typeof(T).Name))
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));

            if (asset != null)
            {
                list.Add(asset);
            }
        }

        return list;
    }
#endif
    #endregion

    #region 커스텀 (public)
    /// <summary>
    /// 튜토리얼 존 전용 동료를 ID로 조회할 수 있게 등록 (CTutorialZone이 호출)
    /// </summary>
    public void SetTutorialCompanion(CCompanionData data)
    {
        tutorialCompanion = data;
    }

    public List<CCompanionData> GetCompanionsByType(CompanionType type)
    {
        var list = new List<CCompanionData>();

        foreach (var c in companionMap.Values)
        {
            if (c.type == type)
            {
                list.Add(c);
            }
        }

        return list;
    }

    public List<CEquipmentData> GetEquipmentsByCategory(EquipCategory category)
    {
        var list = new List<CEquipmentData>();

        foreach (var e in equipmentMap.Values)
        {
            if (e.category == category)
            {
                list.Add(e);
            }
        }

        return list;
    }

    /// <summary>
    /// 뽑기에서 나올 수 있는 장비 목록 (튜토리얼 장비 제외). grade를 주면 해당 등급만
    /// </summary>
    public List<CEquipmentData> GetGachaEquipments(Grade? grade = null)
    {
        var list = new List<CEquipmentData>();

        foreach (var e in equipmentMap.Values)
        {
            if (e.isTutorial)
            {
                continue;
            }

            if (grade.HasValue && e.grade != grade.Value)
            {
                continue;
            }

            list.Add(e);
        }

        return list;
    }

    /// <summary>
    /// 튜토리얼에서 지급하는 장비 (없으면 null)
    /// </summary>
    public CEquipmentData GetTutorialEquipment()
    {
        foreach (var e in equipmentMap.Values)
        {
            if (e.isTutorial)
            {
                return e;
            }
        }

        return null;
    }
    #endregion
}