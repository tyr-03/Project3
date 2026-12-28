using System.Collections.Generic;
using UnityEngine;

#region 상세 설명
/*
[팀원 코드에서 읽는 곳]
- 보유 목록과 정렬: CPartyManager.Inventory.GetList (레벨, 등급 정렬은 팀원 정렬을 그대로 씀)
  획득순: 팀원 보유 목록(Inventory.owned)은 새로 얻을 때마다 맨 뒤에 붙으므로, 그 순서를 거꾸로 읽으면 최근 것이 앞이다.
  속성: 팀원 정렬에 없어서 속성마다 등급순 목록을 받아 이어 붙인다.
- 표시 값(레벨 상한, 비용, 보유 조각과 복제 물질)과 능력치: CCompanionDetailInfo.Build
- 판정과 실행: CCompanionUpgradeService.CheckLevelUp / TryLevelUp / CheckStarUp / TryStarUp
- 바뀜 알림: CCompanionUpgradeService.OnUpgraded, Inventory.OnChanged
*/
#endregion
/// <summary>
/// 동료 강화 제공자. 보유 동료 목록과 레벨업·성급 강화를 강화 화면에 연결한다.
/// 사용 방법
///  - UICampManage 프리팹에 붙이고 CCampManageScreen의 구역(연구실) source에 연결한다. 씬에 CPartyManager, CGameDatabase, CCurrencyManager가 있어야 값이 나온다.
/// </summary>
public class CCompanionUpgradeSource : CUpgradeSource
{
    #region 내부 변수
    private EStatKind[] _statKinds =
    {
        EStatKind.Attack, EStatKind.SkillEffect, EStatKind.AttackSpeed, EStatKind.CritChance, EStatKind.CritDamage
    };
    // 속성으로 정렬할 때 놓는 순서
    private CompanionType[] _typeOrder =
    {
        CompanionType.Healer, CompanionType.Dealer, CompanionType.Esper, CompanionType.Operator
    };
    private CPartyManager _subscribedParty;     // 구독해 둔 매니저 (해제할 때 같은 대상에서 빼기 위해)
    #endregion

    #region 프로퍼티
    public override string KindSortLabel => "속성";
    public override EStatKind[] StatKinds => _statKinds;
    #endregion

    /// <summary>
    /// 강화 화면이 이 제공자를 보여 주는 동안 바뀜 알림을 받는다.
    /// </summary>
    public override void StartWatching()
    {
        CCompanionUpgradeService.OnUpgraded -= HandleUpgraded;
        CCompanionUpgradeService.OnUpgraded += HandleUpgraded;

        // 매니저는 씬에 따라 없을 수 있음
        _subscribedParty = CPartyManager.Instance;

        if (_subscribedParty != null)
        {
            _subscribedParty.Inventory.OnChanged -= HandleInventoryChanged;
            _subscribedParty.Inventory.OnChanged += HandleInventoryChanged;
        }
    }

    public override void StopWatching()
    {
        CCompanionUpgradeService.OnUpgraded -= HandleUpgraded;

        if (_subscribedParty != null)
        {
            _subscribedParty.Inventory.OnChanged -= HandleInventoryChanged;
            _subscribedParty = null;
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
        CPartyManager party = CPartyManager.Instance;

        if (party == null || CGameDatabase.Instance == null)
        {
            return result;
        }

        switch (sort)
        {
            case EUpgradeSort.Acquired:
                // 보유 목록을 뒤에서부터 (최근에 얻은 동료가 앞)
                List<OwnedCompanion> owned = party.Inventory.owned;

                for (int i = owned.Count - 1; i >= 0; i--)
                {
                    AddEntry(result, owned[i]);
                }

                break;

            case EUpgradeSort.Kind:
                for (int i = 0; i < _typeOrder.Length; i++)
                {
                    AddEntries(result, party.Inventory.GetList(CompanionSortType.Grade, _typeOrder[i]));
                }

                break;

            case EUpgradeSort.Grade:
                AddEntries(result, party.Inventory.GetList(CompanionSortType.Grade));
                break;

            default:
                AddEntries(result, party.Inventory.GetList(CompanionSortType.Level));
                break;
        }

        ApplyOrder(result, isAscending);
        return result;
    }

    private void AddEntries(List<CUpgradeEntry> result, List<OwnedCompanion> companions)
    {
        for (int i = 0; i < companions.Count; i++)
        {
            AddEntry(result, companions[i]);
        }
    }

    // 데이터가 있는 동료만 목록에 넣음
    private void AddEntry(List<CUpgradeEntry> result, OwnedCompanion owned)
    {
        CUpgradeEntry entry = Build(owned);

        if (entry != null)
        {
            result.Add(entry);
        }
    }

    public override CUpgradeEntry Get(string id)
    {
        CPartyManager party = CPartyManager.Instance;

        if (party == null || string.IsNullOrEmpty(id))
        {
            return null;
        }

        return Build(party.Inventory.Get(id));
    }

    public override bool CanUpgrade(string id, EUpgradeMode mode)
    {
        CompanionUpgradeResult result = mode == EUpgradeMode.LevelUp
            ? CCompanionUpgradeService.CheckLevelUp(id)
            : CCompanionUpgradeService.CheckStarUp(id);

        return result == CompanionUpgradeResult.Success;
    }

    public override void TryLevelUp(string id, int count)
    {
        CCompanionUpgradeService.TryLevelUp(id, count);
    }

    public override void TryStarUp(string id)
    {
        CCompanionUpgradeService.TryStarUp(id);
    }

    public override CStatValues GetStats(string id, int level, int star)
    {
        CCompanionData data = CGameDatabase.Instance != null && !string.IsNullOrEmpty(id) ? CGameDatabase.Instance.GetCompanion(id) : null;
        return data != null ? BuildStats(data, level, star) : null;
    }

    protected override void FillMaxStats(CStatValues max)
    {
        if (CGameDatabase.Instance == null)
        {
            return;
        }

        foreach (CCompanionData data in CGameDatabase.Instance.AllCompanions)
        {
            if (data.upgradeTable != null)
            {
                int star = CUpgradeTableData.MaxStar;
                max.TakeHigher(BuildStats(data, data.upgradeTable.GetLevelCap(star), star));
            }
        }
    }

    // 능력치와 스킬 배율은 팀원 CCompanionDetailInfo가 계산한다
    private static CStatValues BuildStats(CCompanionData data, int level, int star)
    {
        UpgradeState state = new UpgradeState(data.Id, data.StartStar);
        state.level = level;
        state.star = star;
        CCompanionDetailInfo info = CCompanionDetailInfo.Build(data, state);

        // 배율 1이 처음 상태이므로 늘어난 만큼만 보여 준다
        return new CStatValues(info.stat, info.skillMultiplier - 1f);
    }

    /// <summary>
    /// 보유 동료 하나를 화면 표시 값으로 바꾼다. 데이터가 없으면 null
    /// </summary>
    private CUpgradeEntry Build(OwnedCompanion owned)
    {
        CCompanionDetailInfo info = CCompanionDetailInfo.Build(owned);

        if (info == null)
        {
            return null;
        }

        CCompanionData data = CGameDatabase.Instance.GetCompanion(owned.companionId);
        CUpgradeEntry entry = new CUpgradeEntry();
        entry.id = info.companionId;
        entry.displayName = info.displayName;
        entry.companionType = info.type;
        entry.grade = info.grade;
        entry.portrait = data != null && data.fullIllust != null ? data.fullIllust : info.illust;
        entry.icon = data != null ? data.icon : null;
        entry.partyNumber = CFormationReader.FindPartySlot(info.companionId) + 1;
        entry.level = info.level;
        entry.levelCap = info.levelCap;
        entry.star = info.star;
        entry.isMaxStar = info.isMaxStar;
        entry.isAtLevelCap = info.isAtLevelCap;
        entry.levelUpCost = info.levelUpCost;
        entry.starUpCost = info.starUpPieceCost;
        entry.ownedMaterial = info.ownedGold;
        entry.ownedPieces = info.ownedPieces;
        entry.upgradeTable = data != null ? data.upgradeTable : null;
        return entry;
    }

    private void HandleUpgraded(string companionId)
    {
        NotifyChanged();
    }
}
