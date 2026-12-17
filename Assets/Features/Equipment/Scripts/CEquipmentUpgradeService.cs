using System;

/// <summary>
/// 총기 레벨업 / 성급 강화 결과
/// </summary>
public enum EquipmentUpgradeResult
{
    Success,
    NotReady,           // CEquipmentManager / CGameDatabase / CCurrencyManager가 씬에 없음
    NotOwned,
    NoTable,            // 강화 테이블(SO) 없음
    AtLevelCap,         // 현재 성급의 레벨 상한 → 성급 강화 필요
    MaxStar,
    NotEnoughGold,
    NotEnoughPieces
}

/// <summary>
/// [EQ-02] 총기 레벨업(골드 소모) / 성급 강화(총기 조각 소모)
/// 동료 강화(CCompanionUpgradeService)와 같은 구조: 판정은 UpgradeState, 재화 차감은 CCurrencyManager, 이 클래스는 둘을 연결만 진행
///  - 레벨업: 복제물질(골드) 소모, 성급별 레벨 상한 적용 (★1~★5, 레벨 10~50)
///  - 성급 강화: 등급별 총기 조각 소모 (C 총기는 C 조각, 튜토리얼 권총도 자기 등급 조각 사용)
/// 성공하면 CEquipmentManager.NotifyUpgradeChanged로 주인공 / 동료 스탯, 목록 UI, 저장 요청이 갱신
/// 연동 방법 (장비창 UI)
///  - 버튼 활성화: CheckLevelUp / CheckStarUp → Success일 때만 활성화, 실패 사유는 ResultText로 표시
///  - 버튼 클릭: TryLevelUp / TryStarUp, 여러 레벨 한 번에: TryLevelUp(id, count)
///  - 강화 미리보기: TryPreviewLevelUp / TryPreviewStarUp → 강화 후 레벨·성급
///  - 비용 표시: GetLevelUpCost / GetStarUpCost / GetPieces / GetGold
/// </summary>
public static class CEquipmentUpgradeService
{
    #region 상수
    public const int UnknownCount = -1;
    #endregion

    #region 이벤트
    /// <summary>
    /// 레벨업 / 성급 강화 성공 시 (총기 ID)
    /// </summary>
    public static event Action<string> OnUpgraded;
    #endregion

    #region 초기화
    // static 이벤트 구독을 비우기
    [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        OnUpgraded = null;
    }
    #endregion

    #region 커스텀 (public) - 조회
    /// <summary>
    /// 보유 골드. 재화 매니저가 없으면 UnknownCount
    /// </summary>
    public static int GetGold()
    {
        CCurrencyManager currency = CCurrencyManager.Instance;
        return currency != null ? currency.Container.RepliMaterial : UnknownCount;
    }

    /// <summary>
    /// 해당 총기가 성급 강화에 쓰는 조각 보유 수 (총기 등급의 조각). 알 수 없으면 UnknownCount
    /// </summary>
    public static int GetPieces(string equipmentId)
    {
        CCurrencyManager currency = CCurrencyManager.Instance;
        CEquipmentData data = GetData(equipmentId);

        if (currency == null || data == null)
        {
            return UnknownCount;
        }

        return currency.TryGetWeaponPieces(data.grade);
    }

    /// <summary>
    /// 다음 레벨업 골드 비용. 보유하지 않았거나 테이블이 없으면 -1
    /// </summary>
    public static int GetLevelUpCost(string equipmentId)
    {
        CEquipmentData data = GetData(equipmentId);
        OwnedEquipment owned = GetOwned(equipmentId);

        if (data == null || owned == null || data.upgradeTable == null)
        {
            return -1;
        }

        return owned.upgrade.LevelUpCost(data.upgradeTable);
    }

    /// <summary>
    /// 다음 성급에 필요한 조각 수. 최대 성급이거나 보유하지 않았거나 테이블이 없으면 -1
    /// </summary>
    public static int GetStarUpCost(string equipmentId)
    {
        CEquipmentData data = GetData(equipmentId);
        OwnedEquipment owned = GetOwned(equipmentId);

        if (data == null || owned == null || data.upgradeTable == null)
        {
            return -1;
        }

        return owned.upgrade.StarUpCost(data.upgradeTable);
    }

    /// <summary>
    /// 현재 성급의 레벨 상한. 알 수 없으면 0
    /// </summary>
    public static int GetLevelCap(string equipmentId)
    {
        CEquipmentData data = GetData(equipmentId);
        OwnedEquipment owned = GetOwned(equipmentId);

        if (data == null || owned == null || data.upgradeTable == null)
        {
            return 0;
        }

        return owned.upgrade.LevelCap(data.upgradeTable);
    }

    /// <summary>
    /// 지금 성급의 레벨 상한(성급당 10레벨: ★1 = 10, ★2 = 20 …)까지 남은 레벨 수. 알 수 없으면 0
    /// </summary>
    public static int GetRemainingLevels(string equipmentId)
    {
        OwnedEquipment owned = GetOwned(equipmentId);
        int cap = GetLevelCap(equipmentId);

        if (owned == null || cap <= 0)
        {
            return 0;
        }

        return Math.Max(0, cap - owned.Level);
    }

    /// <summary>
    /// count 레벨을 올리는 데 드는 골드 합계 (레벨마다 비용이 다름). 상한을 넘는 만큼은 세지 않는다.
    /// </summary>
    public static int GetLevelUpCost(string equipmentId, int count)
    {
        if (Resolve(equipmentId, out CEquipmentData data, out OwnedEquipment owned) != EquipmentUpgradeResult.Success)
        {
            return 0;
        }

        int levels = Math.Min(count, GetRemainingLevels(equipmentId));
        int total = 0;

        for (int i = 0; i < levels; i++)
        {
            total += data.upgradeTable.GetLevelUpCost(owned.Level + i);
        }

        return total;
    }

    /// <summary>
    /// 실패 사유 안내 문구 (성공이면 빈 문자열)
    /// </summary>
    public static string ResultText(EquipmentUpgradeResult result)
    {
        switch (result)
        {
            case EquipmentUpgradeResult.Success:         return string.Empty;
            case EquipmentUpgradeResult.AtLevelCap:      return "레벨 상한입니다. 성급 강화가 필요합니다.";
            case EquipmentUpgradeResult.MaxStar:         return "이미 최대 성급입니다.";
            case EquipmentUpgradeResult.NotEnoughGold:   return "골드가 부족합니다.";
            case EquipmentUpgradeResult.NotEnoughPieces: return "총기 조각이 부족합니다.";
            case EquipmentUpgradeResult.NotOwned:        return "보유하지 않은 총기입니다.";
            case EquipmentUpgradeResult.NoTable:         return "강화 데이터가 없습니다.";
            default:                                     return "지금은 강화할 수 없습니다.";
        }
    }
    #endregion

    #region 커스텀 (public) - 레벨업
    public static EquipmentUpgradeResult CheckLevelUp(string equipmentId)
    {
        EquipmentUpgradeResult result = Resolve(equipmentId, out CEquipmentData data, out OwnedEquipment owned);

        if (result != EquipmentUpgradeResult.Success)
        {
            return result;
        }

        CUpgradeTableData table = data.upgradeTable;

        if (owned.upgrade.IsAtLevelCap(table))
        {
            return EquipmentUpgradeResult.AtLevelCap;
        }

        return GetGold() >= owned.upgrade.LevelUpCost(table) ? EquipmentUpgradeResult.Success : EquipmentUpgradeResult.NotEnoughGold;
    }

    public static EquipmentUpgradeResult TryLevelUp(string equipmentId)
    {
        EquipmentUpgradeResult result = CheckLevelUp(equipmentId);

        if (result != EquipmentUpgradeResult.Success)
        {
            return result;
        }

        Resolve(equipmentId, out CEquipmentData data, out OwnedEquipment owned);

        if (!CCurrencyManager.Instance.SpendMaterial(owned.upgrade.LevelUpCost(data.upgradeTable)))
        {
            return EquipmentUpgradeResult.NotEnoughGold;
        }

        owned.upgrade.ApplyLevelUp(data.upgradeTable);
        NotifyUpgraded(equipmentId);

        return EquipmentUpgradeResult.Success;
    }

    /// <summary>
    /// count 레벨을 한 번에 올린다. 성급별 레벨 상한을 넘으면 올리지 않고 AtLevelCap,
    /// 골드가 모자라면 NotEnoughGold (중간까지만 올리지 않음). 재화 차감 / 저장 요청 / 알림은 한 번만 한다.
    /// </summary>
    public static EquipmentUpgradeResult TryLevelUp(string equipmentId, int count)
    {
        if (count <= 1)
        {
            return TryLevelUp(equipmentId);
        }

        EquipmentUpgradeResult result = CheckLevelUp(equipmentId);

        if (result != EquipmentUpgradeResult.Success)
        {
            return result;
        }

        if (count > GetRemainingLevels(equipmentId))
        {
            return EquipmentUpgradeResult.AtLevelCap;
        }

        int cost = GetLevelUpCost(equipmentId, count);

        if (GetGold() < cost)
        {
            return EquipmentUpgradeResult.NotEnoughGold;
        }

        Resolve(equipmentId, out CEquipmentData data, out OwnedEquipment owned);

        if (!CCurrencyManager.Instance.SpendMaterial(cost))
        {
            return EquipmentUpgradeResult.NotEnoughGold;
        }

        for (int i = 0; i < count; i++)
        {
            owned.upgrade.ApplyLevelUp(data.upgradeTable);
        }

        NotifyUpgraded(equipmentId);
        return EquipmentUpgradeResult.Success;
    }
    #endregion

    #region 커스텀 (public) - 강화 미리보기
    /// <summary>
    /// 레벨업 1번 후의 레벨·성급 (레벨 +1, 성급 그대로). 레벨 상한이거나 알 수 없으면 false
    /// 재화 부족은 보지 않는다. (결과 미리보기용)
    /// </summary>
    public static bool TryPreviewLevelUp(string equipmentId, out int nextLevel, out int nextStar)
    {
        nextLevel = 0;
        nextStar = 0;

        if (Resolve(equipmentId, out CEquipmentData data, out OwnedEquipment owned) != EquipmentUpgradeResult.Success
            || owned.upgrade.IsAtLevelCap(data.upgradeTable))
        {
            return false;
        }

        nextLevel = owned.Level + 1;
        nextStar = owned.Star;
        return true;
    }

    /// <summary>
    /// 성급 강화 1번 후의 레벨·성급 (성급 +1, 레벨 그대로). 최대 성급이거나 알 수 없으면 false
    /// 조각 부족은 보지 않는다. (결과 미리보기용)
    /// </summary>
    public static bool TryPreviewStarUp(string equipmentId, out int nextLevel, out int nextStar)
    {
        nextLevel = 0;
        nextStar = 0;

        if (Resolve(equipmentId, out CEquipmentData data, out OwnedEquipment owned) != EquipmentUpgradeResult.Success
            || owned.Star >= CUpgradeTableData.MaxStar)
        {
            return false;
        }

        nextLevel = owned.Level;
        nextStar = owned.Star + 1;
        return true;
    }
    #endregion

    #region 커스텀 (public) - 성급 강화
    public static EquipmentUpgradeResult CheckStarUp(string equipmentId)
    {
        EquipmentUpgradeResult result = Resolve(equipmentId, out CEquipmentData data, out OwnedEquipment owned);

        if (result != EquipmentUpgradeResult.Success)
        {
            return result;
        }

        if (owned.Star >= CUpgradeTableData.MaxStar)
        {
            return EquipmentUpgradeResult.MaxStar;
        }

        return owned.upgrade.CanStarUp(data.upgradeTable, GetPieces(equipmentId)) ? EquipmentUpgradeResult.Success : EquipmentUpgradeResult.NotEnoughPieces;
    }

    public static EquipmentUpgradeResult TryStarUp(string equipmentId)
    {
        EquipmentUpgradeResult result = CheckStarUp(equipmentId);

        if (result != EquipmentUpgradeResult.Success)
        {
            return result;
        }

        Resolve(equipmentId, out CEquipmentData data, out OwnedEquipment owned);

        if (!CCurrencyManager.Instance.TrySpendWeaponPieces(data.grade, owned.upgrade.StarUpCost(data.upgradeTable)))
        {
            return EquipmentUpgradeResult.NotEnoughPieces;
        }

        owned.upgrade.ApplyStarUp();
        NotifyUpgraded(equipmentId);

        return EquipmentUpgradeResult.Success;
    }
    #endregion

    #region 커스텀 (private)
    private static CEquipmentData GetData(string equipmentId)
    {
        if (string.IsNullOrEmpty(equipmentId) || CGameDatabase.Instance == null)
        {
            return null;
        }

        return CGameDatabase.Instance.GetEquipment(equipmentId);
    }

    private static OwnedEquipment GetOwned(string equipmentId)
    {
        CEquipmentManager manager = CEquipmentManager.Instance;
        return manager != null ? manager.Inventory.Get(equipmentId) : null;
    }

    private static EquipmentUpgradeResult Resolve(string equipmentId, out CEquipmentData data, out OwnedEquipment owned)
    {
        data = null;
        owned = null;

        if (CEquipmentManager.Instance == null || CGameDatabase.Instance == null || CCurrencyManager.Instance == null)
        {
            return EquipmentUpgradeResult.NotReady;
        }

        data = GetData(equipmentId);
        owned = GetOwned(equipmentId);

        if (data == null || owned == null)
        {
            return EquipmentUpgradeResult.NotOwned;
        }

        return data.upgradeTable != null ? EquipmentUpgradeResult.Success : EquipmentUpgradeResult.NoTable;
    }

    private static void NotifyUpgraded(string equipmentId)
    {
        // 주인공 장착 총기면 스탯 반영, 동료가 쓰는 총기면 동료 전투 스탯 / 상세 패널 갱신, 목록 UI 갱신 + 저장 요청
        CEquipmentManager.Instance.NotifyUpgradeChanged(equipmentId);
        OnUpgraded?.Invoke(equipmentId);
    }
    #endregion
}
