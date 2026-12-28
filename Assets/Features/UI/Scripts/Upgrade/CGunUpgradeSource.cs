using System.Collections.Generic;
using UnityEngine;

#region 상세 설명
/*
[팀원 코드에서 읽는 곳]
- 보유 목록과 정렬: CEquipmentManager.GetGunList (레벨, 등급 정렬은 팀원 정렬을 그대로 씀)
  획득순: 팀원 보유 목록(Inventory.owned)은 새로 얻을 때마다 맨 뒤에 붙으므로, 들어온 순서의 반대로 정렬한다.
  총기 종류: 종류마다 등급순 목록을 받아 이어 붙인다.
- 표시 값: GunListItem(레벨, 성급, 장착한 동료) + CEquipmentUpgradeService.GetLevelCap / GetLevelUpCost / GetStarUpCost / GetPieces / GetGold
- 능력치: CStatCalculator.GetEquipmentStat
- 판정과 실행: CEquipmentUpgradeService.CheckLevelUp / TryLevelUp / CheckStarUp / TryStarUp
- 바뀜 알림: CEquipmentUpgradeService.OnUpgraded, Inventory.OnChanged
*/
#endregion
/// <summary>
/// 총기 강화 제공자. 보유 총기 목록과 레벨업·성급 강화를 강화 화면에 연결한다.
/// 사용 방법
///  - UICampManage 프리팹에 붙이고 CCampManageScreen의 구역(무기고) source에 연결한다. 씬에 CEquipmentManager, CGameDatabase, CCurrencyManager가 있어야 값이 나온다.
/// </summary>
public class CGunUpgradeSource : CUpgradeSource
{
    #region 상수
    // 총기 종류 이름
    private const string PistolName = "권총";
    private const string ARName = "돌격소총";
    private const string ShotgunName = "산탄총";
    private const string SniperName = "저격총";
    #endregion

    #region 내부 변수
    private EStatKind[] _statKinds =
    {
        EStatKind.Attack, EStatKind.Penetration, EStatKind.AttackSpeed, EStatKind.CritChance, EStatKind.CritDamage
    };
    // 총기 종류로 정렬할 때 놓는 순서
    private GunType[] _typeOrder =
    {
        GunType.Pistol, GunType.AR, GunType.Shotgun, GunType.Sniper
    };
    private CEquipmentManager _subscribedManager;   // 구독해 둔 매니저 (해제할 때 같은 대상에서 빼기 위해)
    #endregion

    #region 프로퍼티
    public override string KindSortLabel => "총기 종류";
    public override EStatKind[] StatKinds => _statKinds;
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
            _subscribedManager.Inventory.OnChanged -= HandleInventoryChanged;
            _subscribedManager.Inventory.OnChanged += HandleInventoryChanged;
        }
    }

    public override void StopWatching()
    {
        CEquipmentUpgradeService.OnUpgraded -= HandleUpgraded;

        if (_subscribedManager != null)
        {
            _subscribedManager.Inventory.OnChanged -= HandleInventoryChanged;
            _subscribedManager = null;
        }
    }

    // 보유 목록 OnChanged 이벤트를 받았을 때: 화면에 바뀜 알림
    private void HandleInventoryChanged()
    {
        NotifyChanged();
    }

    public override List<CUpgradeEntry> GetList(EUpgradeSort sort, bool isAscending)
    {
        List<CUpgradeEntry> result = new List<CUpgradeEntry>();
        CEquipmentManager manager = CEquipmentManager.Instance;

        if (manager == null || CGameDatabase.Instance == null)
        {
            return result;
        }

        switch (sort)
        {
            case EUpgradeSort.Acquired:
                // 보유 목록에 들어온 순서의 반대 (최근에 얻은 총기가 앞)
                List<OwnedEquipment> owned = manager.Inventory.owned;
                List<GunListItem> guns = manager.GetGunList(EquipmentSortType.Level);
                guns.Sort((a, b) => IndexOf(owned, b.Id).CompareTo(IndexOf(owned, a.Id)));
                AddEntries(result, guns);
                break;

            case EUpgradeSort.Kind:
                for (int i = 0; i < _typeOrder.Length; i++)
                {
                    AddEntries(result, manager.GetGunList(EquipmentSortType.Grade, _typeOrder[i]));
                }

                break;

            case EUpgradeSort.Grade:
                AddEntries(result, manager.GetGunList(EquipmentSortType.Grade));
                break;

            default:
                AddEntries(result, manager.GetGunList(EquipmentSortType.Level));
                break;
        }

        ApplyOrder(result, isAscending);
        return result;
    }

    private void AddEntries(List<CUpgradeEntry> result, List<GunListItem> guns)
    {
        for (int i = 0; i < guns.Count; i++)
        {
            result.Add(Build(guns[i]));
        }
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

    public override bool CanUpgrade(string id, EUpgradeMode mode)
    {
        EquipmentUpgradeResult result = mode == EUpgradeMode.LevelUp
            ? CEquipmentUpgradeService.CheckLevelUp(id)
            : CEquipmentUpgradeService.CheckStarUp(id);

        return result == EquipmentUpgradeResult.Success;
    }

    public override void TryLevelUp(string id, int count)
    {
        CEquipmentUpgradeService.TryLevelUp(id, count);
    }

    public override void TryStarUp(string id)
    {
        CEquipmentUpgradeService.TryStarUp(id);
    }

    public override CStatValues GetStats(string id, int level, int star)
    {
        CEquipmentData data = CGameDatabase.Instance != null && !string.IsNullOrEmpty(id) ? CGameDatabase.Instance.GetEquipment(id) : null;
        return data != null ? new CStatValues(CStatCalculator.GetEquipmentStat(data, level, star), 0f) : null;
    }

    protected override void FillMaxStats(CStatValues max)
    {
        if (CGameDatabase.Instance == null)
        {
            return;
        }

        foreach (CEquipmentData data in CGameDatabase.Instance.AllEquipments)
        {
            if (data.category == EquipCategory.Gun && data.upgradeTable != null)
            {
                int star = CUpgradeTableData.MaxStar;
                StatBlock stat = CStatCalculator.GetEquipmentStat(data, data.upgradeTable.GetLevelCap(star), star);
                max.TakeHigher(new CStatValues(stat, 0f));
            }
        }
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
        entry.gunType = data.gunType;
        entry.isTutorialGun = data.isTutorial;
        entry.grade = data.grade;
        entry.icon = data.icon;
        entry.previewModel = data.previewModel;
        entry.combatPrefab = data.combatPrefab;
        entry.partyNumber = CFormationReader.FindPartySlot(item.EquippedCompanionId) + 1;
        entry.ownerFace = CFormationReader.GetCompanionFace(item.EquippedCompanionId);
        entry.isAlphaGun = item.IsEquipped;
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

    /// <summary>
    /// 총 종류의 표시 이름. 소환 확률 창에서도 같은 이름을 쓴다.
    /// </summary>
    public static string GunTypeName(GunType type)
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
}
