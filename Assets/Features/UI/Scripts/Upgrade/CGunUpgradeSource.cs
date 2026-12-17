using System.Collections.Generic;
using UnityEngine;

#region 상세 설명
/*
[팀원 코드에서 읽는 곳]
- 보유 목록·정렬: CEquipmentManager.GetGunList (레벨·등급·총기 종류 정렬 모두 팀원 정렬을 그대로 씀)
  획득순: 팀원 보유 목록(Inventory.owned)은 새로 얻을 때마다 맨 뒤에 붙으므로, 들어온 순서의 반대로 정렬한다.
- 표시 값: GunListItem(레벨·성급·장착 여부) + CEquipmentUpgradeService.GetLevelCap / GetLevelUpCost / GetStarUpCost / GetPieces / GetGold
- 판정·실행: CEquipmentUpgradeService.CheckLevelUp / TryLevelUp / CheckStarUp / TryStarUp
  여러 레벨: CEquipmentUpgradeService.TryLevelUp(id, count) (재화 차감·알림 한 번)
- 강화 미리보기: CEquipmentUpgradeService.TryPreviewLevelUp / TryPreviewStarUp로 받은 레벨·성급을 CStatCalculator.GetStat에 넣어 "강화 후" 칸을 채움
- 바뀜 알림: CEquipmentUpgradeService.OnUpgraded, Inventory.OnChanged
- 3D 모델: 총기 데이터에 미리보기 모델 칸이 없어 지금은 그림(icon)으로 보여 준다.
TODO: [요청 · 장비 데이터 담당 · CEquipmentData.cs] 총기별 미리보기 전용 모델 프리팹
      예: public GameObject previewModel;
      연결: GetPreviewModel에서 data.previewModel을 돌려준다.
*/
#endregion
/// <summary>
/// 총기 강화 제공자. 보유 총기 목록과 레벨업·성급 강화를 강화 화면에 연결한다.
/// 사용 방법
///  - UICampManage 프리팹에 붙이고 CCampManageScreen의 _gunSource에 연결한다. 씬에 CEquipmentManager, CGameDatabase, CCurrencyManager가 있어야 값이 나온다.
/// </summary>
public class CGunUpgradeSource : CUpgradeSource
{
    #region 상수
    private const string PlayerBadge = "장착";
    private const string CompanionBadge = "동료 장착";

    // 총기 종류 이름
    private const string PistolName = "권총";
    private const string ARName = "돌격소총";
    private const string ShotgunName = "샷건";
    private const string SniperName = "저격총";
    #endregion

    #region 내부 변수
    private CEquipmentManager _subscribedManager;   // 구독해 둔 매니저 (해제할 때 같은 대상에서 빼기 위해)
    #endregion

    #region 프로퍼티 - 화면 문구
    public override string Title => "총기 강화";
    public override string ListTitle => "보유 총기";
    public override string KindSortLabel => "총기 종류";
    public override string PieceName => "총기 조각";
    #endregion

    /// <summary>
    /// 강화 화면이 이 제공자를 보여 주는 동안 바뀜 알림을 받는다.
    /// </summary>
    public override void StartWatching()
    {
        CEquipmentUpgradeService.OnUpgraded -= HandleUpgraded;
        CEquipmentUpgradeService.OnUpgraded += HandleUpgraded;

        // 매니저는 씬에 따라 없을 수 있음
        _subscribedManager = CEquipmentManager.Instance;

        if (_subscribedManager != null)
        {
            _subscribedManager.Inventory.OnChanged -= NotifyChanged;
            _subscribedManager.Inventory.OnChanged += NotifyChanged;
        }
    }

    public override void StopWatching()
    {
        CEquipmentUpgradeService.OnUpgraded -= HandleUpgraded;

        if (_subscribedManager != null)
        {
            _subscribedManager.Inventory.OnChanged -= NotifyChanged;
            _subscribedManager = null;
        }
    }

    public override List<CUpgradeEntry> GetList(EUpgradeSort sort, bool isAscending)
    {
        List<CUpgradeEntry> result = new List<CUpgradeEntry>();
        CEquipmentManager manager = CEquipmentManager.Instance;

        if (manager == null || CGameDatabase.Instance == null)
        {
            return result;
        }

        List<GunListItem> guns = manager.GetGunList(ToTeamSort(sort));

        // 획득순: 팀원 보유 목록(Inventory.owned)에 들어온 순서의 반대 (최근에 얻은 총기가 앞)
        if (sort == EUpgradeSort.Acquired)
        {
            List<OwnedEquipment> owned = manager.Inventory.owned;
            guns.Sort((a, b) => IndexOf(owned, b.Id).CompareTo(IndexOf(owned, a.Id)));
        }

        for (int i = 0; i < guns.Count; i++)
        {
            result.Add(Build(guns[i]));
        }

        ApplyOrder(result, isAscending);
        return result;
    }

    // 보유 목록에서 몇 번째로 들어왔는지 (없으면 -1)
    private static int IndexOf(List<OwnedEquipment> owned, string id)
    {
        for (int i = 0; i < owned.Count; i++)
        {
            if (owned[i].equipmentId == id)
            {
                return i;
            }
        }

        return -1;
    }

    public override CUpgradeEntry Get(string id)
    {
        CEquipmentManager manager = CEquipmentManager.Instance;

        if (manager == null || string.IsNullOrEmpty(id))
        {
            return null;
        }

        GunListItem item = manager.GetGun(id);
        return item.Owned != null && item.Data != null ? Build(item) : null;
    }

    public override string GetBlockReason(string id, EUpgradeMode mode)
    {
        EquipmentUpgradeResult result = mode == EUpgradeMode.LevelUp
            ? CEquipmentUpgradeService.CheckLevelUp(id)
            : CEquipmentUpgradeService.CheckStarUp(id);

        return ToText(result);
    }

    public override string TryUpgrade(string id, EUpgradeMode mode)
    {
        EquipmentUpgradeResult result = mode == EUpgradeMode.LevelUp
            ? CEquipmentUpgradeService.TryLevelUp(id)
            : CEquipmentUpgradeService.TryStarUp(id);

        return ToText(result);
    }

    public override string TryLevelUp(string id, int count)
    {
        return ToText(CEquipmentUpgradeService.TryLevelUp(id, count));
    }

    public override void GetPreviewRows(string id, EUpgradeMode mode, List<CStatRow> rows)
    {
        rows.Clear();
        CEquipmentManager manager = CEquipmentManager.Instance;

        if (manager == null || string.IsNullOrEmpty(id))
        {
            return;
        }

        GunListItem item = manager.GetGun(id);

        if (item.Owned == null || item.Data == null)
        {
            return;
        }

        CUpgradeTableData table = item.Data.upgradeTable;
        bool hasAfter = mode == EUpgradeMode.LevelUp
            ? CEquipmentUpgradeService.TryPreviewLevelUp(id, out int nextLevel, out int nextStar)
            : CEquipmentUpgradeService.TryPreviewStarUp(id, out nextLevel, out nextStar);

        if (!hasAfter || table == null)
        {
            AddCurrentRows(rows, item.Data.baseStat, table, item.Level, item.Star, true);
            return;
        }

        int cap = table.GetLevelCap(item.Star);
        int nextCap = table.GetLevelCap(nextStar);
        rows.Add(new CStatRow(LevelRowLabel, item.Level + " / " + cap, nextLevel + " / " + nextCap));
        rows.Add(new CStatRow(StarRowLabel, item.Star + StarSuffix, nextStar + StarSuffix));

        StatBlock now = CStatCalculator.GetStat(item.Data.baseStat, table, item.Level, item.Star);
        StatBlock after = CStatCalculator.GetStat(item.Data.baseStat, table, nextLevel, nextStar);
        AddStatRows(rows, now, after, true, true);
    }

    /// <summary>
    /// 총기 목록 한 칸을 화면 표시 값으로 바꾼다.
    /// </summary>
    private CUpgradeEntry Build(GunListItem item)
    {
        CEquipmentData data = item.Data;
        string id = item.Id;

        CUpgradeEntry entry = new CUpgradeEntry();
        entry.id = id;
        entry.displayName = data.displayName;
        entry.kindName = GunTypeName(data.gunType);
        entry.grade = data.grade;
        entry.portrait = data.icon;
        entry.icon = data.icon;
        entry.previewModel = GetPreviewModel(data);
        entry.badge = item.IsEquipped ? PlayerBadge : (item.IsEquippedByCompanion ? CompanionBadge : string.Empty);
        entry.level = item.Level;
        entry.levelCap = CEquipmentUpgradeService.GetLevelCap(id);
        entry.star = item.Star;
        entry.isMaxStar = item.Star >= CUpgradeTableData.MaxStar;
        entry.isAtLevelCap = entry.levelCap > 0 && item.Level >= entry.levelCap;
        entry.levelUpCost = CEquipmentUpgradeService.GetLevelUpCost(id);
        entry.starUpCost = CEquipmentUpgradeService.GetStarUpCost(id);
        entry.ownedMaterial = CEquipmentUpgradeService.GetGold();
        entry.ownedPieces = CEquipmentUpgradeService.GetPieces(id);
        entry.upgradeTable = data.upgradeTable;
        return entry;
    }

    // 미리보기 모델. 없으면 null (화면은 그림으로 대신 보여 줌)
    // TODO: [요청 · 장비 데이터 담당 · CEquipmentData.cs] 총기별 미리보기 전용 모델 프리팹 (상세 설명의 TODO)
    private GameObject GetPreviewModel(CEquipmentData data)
    {
        return null;
    }

    private static EquipmentSortType ToTeamSort(EUpgradeSort sort)
    {
        switch (sort)
        {
            case EUpgradeSort.Grade:
                return EquipmentSortType.Grade;

            case EUpgradeSort.Kind:
                return EquipmentSortType.GunType;

            default:
                return EquipmentSortType.Level;
        }
    }

    private static string GunTypeName(GunType type)
    {
        switch (type)
        {
            case GunType.Pistol:
                return PistolName;

            case GunType.AR:
                return ARName;

            case GunType.Shotgun:
                return ShotgunName;

            case GunType.Sniper:
                return SniperName;

            default:
                return type.ToString();
        }
    }

    private void HandleUpgraded(string equipmentId)
    {
        NotifyChanged();
    }

    private static string ToText(EquipmentUpgradeResult result)
    {
        switch (result)
        {
            case EquipmentUpgradeResult.Success:
                return string.Empty;

            case EquipmentUpgradeResult.NotOwned:
                return NotOwnedText;

            case EquipmentUpgradeResult.NoTable:
                return NoTableText;

            case EquipmentUpgradeResult.AtLevelCap:
                return AtLevelCapText;

            case EquipmentUpgradeResult.MaxStar:
                return MaxStarText;

            case EquipmentUpgradeResult.NotEnoughGold:
                return NotEnoughMaterialText;

            case EquipmentUpgradeResult.NotEnoughPieces:
                return NotEnoughPiecesText;

            default:
                return NotReadyText;
        }
    }
}
