using System;
using UnityEngine;

/// <summary>
/// 레벨업 / 성급 강화 결과
/// </summary>
public enum CompanionUpgradeResult
{
    Success,
    NotReady,           // CPartyManager / CGameDatabase / CCurrencyManager가 씬에 없음
    NotOwned,
    NoTable,            // 강화 테이블(SO) 없음
    AtLevelCap,         // 현재 성급의 레벨 상한 → 성급 강화 필요
    MaxStar,
    NotEnoughGold,
    NotEnoughPieces
}

/// <summary>
/// [CP-02, CP-03] 동료 레벨업(골드 소모) / 성급 강화(강화 조각 소모)
/// 판정은 UpgradeState, 재화 차감은 CCurrencyManager를 사용하고 이 클래스는 둘을 연결만 한다.
///  - 레벨업: 복제물질(골드) 소모, 성급별 레벨 상한 적용
///  - 성급 강화: 등급별 동료 조각 소모 (C 동료는 C 조각)
/// 성공하면 보유 목록 변경을 알려 저장 요청 / 오퍼레이터 상시 효과 / UI가 갱신된다.
/// </summary>
public static class CCompanionUpgradeService
{
    #region 이벤트
    /// <summary>
    /// 레벨업 / 성급 강화 성공 시 (동료 ID)
    /// </summary>
    public static event Action<string> OnUpgraded;
    #endregion

    #region 초기화
    /// <summary>
    /// 상세 정보 패널의 보유 조각 수 / 보유 골드를 재화 파트와 연결
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        OnUpgraded = null;
        CCompanionDetailInfo.PieceCountProvider = GetPieces;
        CCompanionDetailInfo.GoldProvider = GetGold;
    }
    #endregion

    #region 커스텀 (public) - 조회
    /// <summary>
    /// 보유 골드. 재화 매니저가 없으면 CCompanionDetailInfo.UnknownCount
    /// </summary>
    public static int GetGold()
    {
        var currency = CCurrencyManager.Instance;
        return currency != null ? currency.Container.RepliMaterial : CCompanionDetailInfo.UnknownCount;
    }

    /// <summary>
    /// 해당 동료가 성급 강화에 쓰는 조각 보유 수 (동료 등급의 조각). 알 수 없으면 UnknownCount
    /// </summary>
    public static int GetPieces(string companionId)
    {
        var currency = CCurrencyManager.Instance;
        var data = CGameDatabase.Instance != null ? CGameDatabase.Instance.GetCompanion(companionId) : null;

        if (currency == null || data == null)
        {
            return CCompanionDetailInfo.UnknownCount;
        }

        return currency.TryGetCompanionPieces(data.grade);
    }
    #endregion

    #region 커스텀 (public) - 레벨업
    public static CompanionUpgradeResult CheckLevelUp(string companionId)
    {
        var result = Resolve(companionId, out var data, out var owned);

        if (result != CompanionUpgradeResult.Success)
        {
            return result;
        }

        var table = data.upgradeTable;

        if (owned.upgrade.IsAtLevelCap(table))
        {
            return CompanionUpgradeResult.AtLevelCap;
        }

        return GetGold() >= owned.upgrade.LevelUpCost(table) ? CompanionUpgradeResult.Success : CompanionUpgradeResult.NotEnoughGold;
    }

    public static CompanionUpgradeResult TryLevelUp(string companionId)
    {
        var result = CheckLevelUp(companionId);

        if (result != CompanionUpgradeResult.Success)
        {
            return result;
        }

        Resolve(companionId, out var data, out var owned);

        if (!CCurrencyManager.Instance.SpendMaterial(owned.upgrade.LevelUpCost(data.upgradeTable)))
        {
            return CompanionUpgradeResult.NotEnoughGold;
        }

        owned.upgrade.ApplyLevelUp(data.upgradeTable);
        NotifyUpgraded(companionId);

        return CompanionUpgradeResult.Success;
    }
    #endregion

    #region 커스텀 (public) - 성급 강화
    public static CompanionUpgradeResult CheckStarUp(string companionId)
    {
        var result = Resolve(companionId, out var data, out var owned);

        if (result != CompanionUpgradeResult.Success)
        {
            return result;
        }

        if (owned.Star >= CUpgradeTableData.MaxStar)
        {
            return CompanionUpgradeResult.MaxStar;
        }

        return owned.upgrade.CanStarUp(data.upgradeTable, GetPieces(companionId)) ? CompanionUpgradeResult.Success : CompanionUpgradeResult.NotEnoughPieces;
    }

    public static CompanionUpgradeResult TryStarUp(string companionId)
    {
        var result = CheckStarUp(companionId);

        if (result != CompanionUpgradeResult.Success)
        {
            return result;
        }

        Resolve(companionId, out var data, out var owned);

        if (!CCurrencyManager.Instance.TrySpendCompanionPieces(data.grade, owned.upgrade.StarUpCost(data.upgradeTable)))
        {
            return CompanionUpgradeResult.NotEnoughPieces;
        }

        owned.upgrade.ApplyStarUp();
        NotifyUpgraded(companionId);

        return CompanionUpgradeResult.Success;
    }
    #endregion

    #region 커스텀 (private)
    private static CompanionUpgradeResult Resolve(string companionId, out CCompanionData data, out OwnedCompanion owned)
    {
        data = null;
        owned = null;

        var party = CPartyManager.Instance;
        var db = CGameDatabase.Instance;

        if (party == null || db == null || CCurrencyManager.Instance == null)
        {
            return CompanionUpgradeResult.NotReady;
        }

        data = db.GetCompanion(companionId);
        owned = party.Inventory.Get(companionId);

        if (data == null || owned == null)
        {
            return CompanionUpgradeResult.NotOwned;
        }

        return data.upgradeTable != null ? CompanionUpgradeResult.Success : CompanionUpgradeResult.NoTable;
    }

    private static void NotifyUpgraded(string companionId)
    {
        // 보유 목록 변경 → 저장 요청(PT-04), 오퍼레이터 상시 효과 재계산(SK-06), 목록 UI 갱신
        CPartyManager.Instance.Inventory.NotifyChanged();
        OnUpgraded?.Invoke(companionId);
    }
    #endregion
}
