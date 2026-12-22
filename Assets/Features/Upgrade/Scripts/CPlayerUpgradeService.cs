using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 주인공 스탯 강화 결과
/// </summary>
public enum PlayerUpgradeResult
{
    Success,
    NotReady,           // CGameDatabase / CCurrencyManager가 씬에 없음
    NoData,             // 강화 데이터(SO)가 없거나 단계당 증가량이 0
    MaxStep,
    NotEnoughMaterial
}

/// <summary>
/// [EQ-04] 주인공 스탯 강화 (복제 물질 소모)
/// 동료 / 총기 강화 서비스와 같은 구조: 판정은 StatUpgradeState, 재화 차감은 CCurrencyManager, 이 클래스는 둘을 연결하고 단계를 저장
///  - 강화 수치 = CStatUpgradeData.valuePerStep x 단계. 기본 스탯은 전투 씬의 CPlayerStat이 이미 더하므로 강화 수치만 넘김.
///  - CStatUpgradeData.baseValue는 캠프에서 능력치를 보여 줄 때 쓰는 기본값. Stage 씬 CPlayerStat의 기본 스탯과 같게 맞춤.
///  - 씬이 열릴 때마다 저장 파일에서 단계를 읽고, 그 씬에 CPlayerStat이 있으면 강화 수치를 반영 (씬에 따로 배치할 것 없음)
/// 연동 방법 (강화 UI)
///  - 버튼 활성화: CheckUpgrade → Success일 때만 활성화, 실패 사유는 ResultText로 표시
///  - 버튼 클릭: TryUpgrade(스탯, 단계 수)
///  - 표시: GetStep / GetCost / GetValue / GetFinalStat, 바뀜 알림은 OnUpgraded
/// </summary>
public static class CPlayerUpgradeService
{
    #region 내부 변수
    private static CPlayerUpgradeSaveData _saveData = new CPlayerUpgradeSaveData();
    #endregion

    #region 이벤트
    /// <summary>
    /// 강화 성공 시 (강화한 스탯)
    /// </summary>
    public static event Action<StatType> OnUpgraded;
    #endregion

    #region 초기화
    // 첫 씬이 열리기 전에 static 상태를 비우고 씬 로드를 구독
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        _saveData = new CPlayerUpgradeSaveData();
        OnUpgraded = null;

        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    // 씬 오브젝트의 Awake 뒤, Start 앞에 불린다. (전투 시작 시 체력을 채우기 전에 강화 수치가 들어감)
    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Load();

        CPlayerStat playerStat = UnityEngine.Object.FindObjectOfType<CPlayerStat>();

        if (playerStat != null)
        {
            ApplyTo(playerStat);
        }
    }
    #endregion

    #region 커스텀 (public) - 조회
    /// <summary>
    /// 지금 강화 단계 (강화한 적이 없으면 0)
    /// </summary>
    public static int GetStep(StatType statType)
    {
        return _saveData.GetState(statType).step;
    }

    /// <summary>
    /// 최대 단계까지 남은 단계 수. 단계 제한이 없으면 int.MaxValue, 강화 데이터가 없으면 0
    /// </summary>
    public static int GetRemainingSteps(StatType statType)
    {
        CStatUpgradeData data = GetData(statType);

        if (data == null)
        {
            return 0;
        }

        return data.maxStep > 0 ? Mathf.Max(0, data.maxStep - GetStep(statType)) : int.MaxValue;
    }

    /// <summary>
    /// count 단계를 올리는 데 드는 복제 물질 합계. 강화 데이터가 없으면 0, int 범위를 넘으면 int.MaxValue
    /// </summary>
    public static int GetCost(StatType statType, int count = 1)
    {
        CStatUpgradeData data = GetData(statType);

        if (data == null)
        {
            return 0;
        }

        int steps = Mathf.Min(count, GetRemainingSteps(statType));
        int current = GetStep(statType);
        long total = 0;

        for (int i = 0; i < steps; i++)
        {
            int cost = data.GetCost(current + i);

            // 비용이 int 범위를 넘으면 음수가 되므로 살 수 없는 값으로 처리
            if (cost < 0 || total + cost > int.MaxValue)
            {
                return int.MaxValue;
            }

            total += cost;
        }

        return (int)total;
    }

    /// <summary>
    /// 해당 스탯의 강화 수치 합 (기본값 제외). 강화 데이터가 없으면 0
    /// </summary>
    public static float GetValue(StatType statType)
    {
        CStatUpgradeData data = GetData(statType);
        return data != null ? data.GetValue(GetStep(statType)) - data.baseValue : 0f;
    }

    /// <summary>
    /// 모든 스탯의 강화 수치 (기본값 제외). 전투에서 주인공 기본 스탯에 더해진다.
    /// </summary>
    public static StatBlock GetUpgradeStat()
    {
        StatBlock stat = default(StatBlock);

        foreach (StatType statType in Enum.GetValues(typeof(StatType)))
        {
            stat = CStatCalculator.AddStat(stat, statType, GetValue(statType));
        }

        return stat;
    }

    /// <summary>
    /// 캠프에서 보여 줄 주인공 최종 능력치 (기본 + 강화 + 장착 총기)
    /// 전투와 같은 규칙: 총기 공속은 더하지 않고 연사 배율로 곱하며, 치명타 확률은 0 ~ 1로 제한한다.
    /// </summary>
    public static StatBlock GetFinalStat()
    {
        StatBlock stat = GetUpgradeStat();

        foreach (StatType statType in Enum.GetValues(typeof(StatType)))
        {
            CStatUpgradeData data = GetData(statType);

            if (data != null)
            {
                stat = CStatCalculator.AddStat(stat, statType, data.baseValue);
            }
        }

        if (CEquipmentManager.Instance != null)
        {
            StatBlock gunStat = CEquipmentManager.Instance.GetEquippedGunStat();
            float fireRate = gunStat.attackSpeed > 0f ? gunStat.attackSpeed : 1f;

            gunStat.attackSpeed = 0f;
            stat = CStatCalculator.Add(stat, gunStat);
            stat.attackSpeed *= fireRate;
        }

        stat.critChance = Mathf.Clamp01(stat.critChance);

        return stat;
    }

    /// <summary>
    /// 실패 사유 안내 문구 (성공이면 빈 문자열)
    /// </summary>
    public static string ResultText(PlayerUpgradeResult result)
    {
        switch (result)
        {
            case PlayerUpgradeResult.Success:           return string.Empty;
            case PlayerUpgradeResult.NoData:            return "강화 데이터가 없습니다.";
            case PlayerUpgradeResult.MaxStep:           return "이미 최대 단계입니다.";
            case PlayerUpgradeResult.NotEnoughMaterial: return "복제 물질이 부족합니다.";
            default:                                    return "지금은 강화할 수 없습니다.";
        }
    }
    #endregion

    #region 커스텀 (public) - 강화
    /// <summary>
    /// count 단계를 올릴 수 있는지 판정한다. (상태는 바꾸지 않음)
    /// </summary>
    public static PlayerUpgradeResult CheckUpgrade(StatType statType, int count = 1)
    {
        if (CGameDatabase.Instance == null || CCurrencyManager.Instance == null)
        {
            return PlayerUpgradeResult.NotReady;
        }

        CStatUpgradeData data = GetData(statType);

        if (data == null || data.valuePerStep <= 0f)
        {
            return PlayerUpgradeResult.NoData;
        }

        if (count < 1 || count > GetRemainingSteps(statType))
        {
            return PlayerUpgradeResult.MaxStep;
        }

        return CCurrencyManager.Instance.GetMaterial() >= GetCost(statType, count) ? PlayerUpgradeResult.Success : PlayerUpgradeResult.NotEnoughMaterial;
    }

    /// <summary>
    /// count 단계를 한 번에 올린다. 최대 단계를 넘거나 복제 물질이 모자라면 하나도 올리지 않는다.
    /// </summary>
    public static PlayerUpgradeResult TryUpgrade(StatType statType, int count = 1)
    {
        PlayerUpgradeResult result = CheckUpgrade(statType, count);

        if (result != PlayerUpgradeResult.Success)
        {
            return result;
        }

        if (!CCurrencyManager.Instance.SpendMaterial(GetCost(statType, count)))
        {
            return PlayerUpgradeResult.NotEnoughMaterial;
        }

        CStatUpgradeData data = GetData(statType);
        StatUpgradeState state = _saveData.GetState(statType);

        for (int i = 0; i < count; i++)
        {
            state.ApplyUpgrade(data);
        }

        Save();
        OnUpgraded?.Invoke(statType);

        return PlayerUpgradeResult.Success;
    }

    /// <summary>
    /// 강화 수치를 전투 주인공에게 반영한다.
    /// </summary>
    public static void ApplyTo(CPlayerStat playerStat)
    {
        playerStat.SetGoldUpgradeStat(CEquipmentManager.ToCombatStat(GetUpgradeStat()));
    }
    #endregion

    #region 커스텀 (private)
    private static CStatUpgradeData GetData(StatType statType)
    {
        return CGameDatabase.Instance != null ? CGameDatabase.Instance.GetStatUpgrade(statType) : null;
    }

    // 저장 매니저가 없는 씬(전투 단독 테스트)에서는 지금 단계를 그대로 쓴다.
    private static void Load()
    {
        if (CSaveLoadManager.Instance == null)
        {
            return;
        }

        // 새 게임이면 파일이 비어 있으므로, 이전 단계가 남지 않게 새로 만들어서 읽는다.
        _saveData = new CPlayerUpgradeSaveData();
        CSaveLoadManager.Instance.LoadData(_saveData);
    }

    private static void Save()
    {
        if (CSaveLoadManager.Instance != null)
        {
            CSaveLoadManager.Instance.SaveData(_saveData);
        }
    }
    #endregion
}
