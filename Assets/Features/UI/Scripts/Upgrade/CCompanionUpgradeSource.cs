using System.Collections.Generic;
using UnityEngine;

#region 상세 설명
/*
[팀원 코드에서 읽는 곳]
- 보유 목록·정렬: CPartyManager.Inventory.GetList (레벨·등급 정렬은 팀원 정렬을 그대로 씀)
  획득순: 팀원 보유 목록(Inventory.owned)은 새로 얻을 때마다 맨 뒤에 붙으므로, 그 순서를 거꾸로 읽으면 최근 것이 앞이다.
- 정렬: 기본 / 레벨 / 등급 / 획득순 / 속성. 기본·레벨·등급은 팀원 CCompanionInventory.GetList의 정렬 그대로
- 속성: 오른쪽 필터(전체 / 힐러 / 딜러 / 에스퍼 / 오퍼레이터)로 그 속성 동료만 보인다. (팀원 GetList의 filterType, 정렬은 레벨 순)
- 표시 값(레벨 상한, 비용, 보유 조각·복제 물질)과 강화 미리보기(현재·강화 후 스탯, 스킬 수치 변화): CCompanionDetailInfo.Build
- 판정·실행: CCompanionUpgradeService.CheckLevelUp / TryLevelUp / CheckStarUp / TryStarUp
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
    #region 상수
    private const string NoValueText = "-";         // 스킬 변화 줄: 새 효과라 현재 값이 없음
    private const string NewEffectText = "해금";    // 스킬 변화 줄: 수치 없는 새 효과
    private const string NewEffectPrefix = "[신규] ";
    private const string SkillMultiplierLabel = "스킬 효과 배율";
    private const string MultiplierSuffix = "배";
    private const string EmptyListText = "보유한 동료가 없습니다.\n<size=19><color=#9DB3C6>소환에서 동료를 획득할 수 있습니다.</color></size>";
    #endregion

    #region 내부 변수
    private CPartyManager _subscribedParty;     // 구독해 둔 매니저 (해제할 때 같은 대상에서 빼기 위해)
    #endregion

    #region 프로퍼티 - 화면 문구
    public override string ListTitle => "보유 동료";
    public override string EmptyText => EmptyListText;
    public override string KindSortLabel => "속성";
    public override string PieceName => "동료 조각";
    #endregion

    #region 프로퍼티 - 정렬 항목 / 속성 필터
    private EUpgradeSort[] _companionSortOptions =
    {
        EUpgradeSort.Default, EUpgradeSort.Level, EUpgradeSort.Grade, EUpgradeSort.Acquired, EUpgradeSort.Kind
    };

    // 필터 칸 순서 (0 = 전체, 1~ = 팀원 CompanionType)
    private string[] _kindFilterTexts = { "전체", "힐러", "딜러", "에스퍼", "오퍼레이터" };
    private CompanionType[] _kindFilterTypes =
    {
        CompanionType.Healer, CompanionType.Dealer, CompanionType.Esper, CompanionType.Operator
    };

    public override EUpgradeSort[] SortOptions => _companionSortOptions;
    public override IList<string> KindFilterNames => _kindFilterTexts;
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

        if (sort == EUpgradeSort.Acquired)
        {
            // 획득순: 보유 목록을 뒤에서부터 (최근에 얻은 동료가 앞)
            List<OwnedCompanion> owned = party.Inventory.owned;

            for (int i = owned.Count - 1; i >= 0; i--)
            {
                AddEntry(result, owned[i]);
            }
        }
        else
        {
            List<OwnedCompanion> sorted = party.Inventory.GetList(ToTeamSort(sort), GetFilterType(sort), party.Party.GetPartyIds());   // 기본 정렬은 편성된 동료가 앞

            for (int i = 0; i < sorted.Count; i++)
            {
                AddEntry(result, sorted[i]);
            }
        }

        ApplyOrder(result, isAscending);
        return result;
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

    // 팀원 정렬로 바꿈 (획득순은 GetList에서 따로 처리)
    private static CompanionSortType ToTeamSort(EUpgradeSort sort)
    {
        switch (sort)
        {
            case EUpgradeSort.Grade:
                return CompanionSortType.Grade;

            case EUpgradeSort.Default:
                return CompanionSortType.Default;

            case EUpgradeSort.Kind:
                // 속성은 필터로 고르고(GetFilterType), 그 안에서는 레벨 순
                return CompanionSortType.Level;

            default:
                return CompanionSortType.Level;
        }
    }

    // 속성 정렬일 때 고른 필터 (전체면 null = 모두)
    private CompanionType? GetFilterType(EUpgradeSort sort)
    {
        int index = KindFilter - 1;

        if (sort != EUpgradeSort.Kind || index < 0 || index >= _kindFilterTypes.Length)
        {
            return null;
        }

        return _kindFilterTypes[index];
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

    public override string GetBlockReason(string id, EUpgradeMode mode)
    {
        CompanionUpgradeResult result = mode == EUpgradeMode.LevelUp
            ? CCompanionUpgradeService.CheckLevelUp(id)
            : CCompanionUpgradeService.CheckStarUp(id);

        return ToText(result);
    }

    public override string TryUpgrade(string id, EUpgradeMode mode)
    {
        CompanionUpgradeResult result = mode == EUpgradeMode.LevelUp
            ? CCompanionUpgradeService.TryLevelUp(id)
            : CCompanionUpgradeService.TryStarUp(id);

        return ToText(result);
    }

    // 여러 레벨: 팀원 CCompanionUpgradeService.TryLevelUp(id, count)로 한 번에 (성급별 레벨 상한 유지, 재화 차감·저장 한 번)
    public override string TryLevelUp(string id, int count)
    {
        return ToText(CCompanionUpgradeService.TryLevelUp(id, count));
    }

    /*
    [강화 미리보기]
    - 현재 값과 강화 후 값 모두 팀원 CCompanionDetailInfo.Build로 만든다. (스탯·상한·스킬 배율 계산은 팀원 코드)
    - 강화 후 상태는 CCompanionDetailInfo가 정한 뜻을 그대로 따른다.
      레벨업: 레벨 +1, 성급 그대로 (nextLevelChanges와 같음)
      성급 강화: 성급 +1, 레벨 그대로 (nextStarChanges와 같음. 성급 강화는 레벨을 바꾸지 않음)
    - 레벨 상한이거나 최대 성급이면 강화 후 칸은 비운다.
    - 스킬 수치 변화 줄은 팀원이 계산한 nextLevelChanges / nextStarChanges를 그대로 옮긴다.
    */
    public override void GetPreviewRows(string id, EUpgradeMode mode, List<CStatRow> rows)
    {
        rows.Clear();
        CPartyManager party = CPartyManager.Instance;
        OwnedCompanion owned = party != null ? party.Inventory.Get(id) : null;
        CCompanionData data = owned != null && CGameDatabase.Instance != null ? CGameDatabase.Instance.GetCompanion(owned.companionId) : null;
        CCompanionDetailInfo now = data != null ? CCompanionDetailInfo.Build(owned) : null;

        if (now == null)
        {
            return;
        }

        bool isLevelUp = mode == EUpgradeMode.LevelUp;
        bool hasAfter = isLevelUp ? !now.isAtLevelCap : !now.isMaxStar;
        CCompanionDetailInfo after = null;

        if (hasAfter)
        {
            UpgradeState next = new UpgradeState(data.Id, data.StartStar);
            next.level = isLevelUp ? now.level + 1 : now.level;
            next.star = isLevelUp ? now.star : now.star + 1;
            after = CCompanionDetailInfo.Build(data, next);
            hasAfter = after != null;
        }

        rows.Add(new CStatRow(LevelRowLabel, now.level + " / " + now.levelCap, hasAfter ? after.level + " / " + after.levelCap : string.Empty));
        rows.Add(new CStatRow(StarRowLabel, now.star + StarSuffix, hasAfter ? after.star + StarSuffix : string.Empty));
        AddStatRows(rows, now.stat, hasAfter ? after.stat : now.stat, hasAfter, false, false);

        // 스킬 효과 배율·스킬 피해량 줄은 강화 미리보기에 넣지 않는다. (기본 스탯 6줄만)
        // 스킬 줄은 스킬 변경 화면의 "스킬 성장" 창(CSkillGrowthPopup)에서 GetSkillGrowthRows로 보여 준다.
    }

    /// <summary>
    /// "스킬 성장" 창 줄: 레벨업은 스킬 효과 배율 + 스킬 수치, 성급 강화는 스킬 수치만.
    /// 바뀌지 않는 수치도 같은 값으로 보여 준다. 더 강화할 수 없으면 강화 후 칸을 비운다.
    /// 스킬 변경 화면의 "스킬 성장" 버튼 → CSkillGrowthPopup이 부른다.
    /// </summary>
    public static void GetSkillGrowthRows(OwnedCompanion owned, CCompanionData data, EUpgradeMode mode, List<CStatRow> rows)
    {
        rows.Clear();
        CCompanionDetailInfo now = owned != null && data != null ? CCompanionDetailInfo.Build(owned) : null;

        if (now == null)
        {
            return;
        }

        bool isLevelUp = mode == EUpgradeMode.LevelUp;
        bool hasAfter = isLevelUp ? !now.isAtLevelCap : !now.isMaxStar;
        int nextLevel = isLevelUp && hasAfter ? now.level + 1 : now.level;
        int nextStar = !isLevelUp && hasAfter ? now.star + 1 : now.star;
        CCompanionDetailInfo after = null;

        if (hasAfter)
        {
            UpgradeState next = new UpgradeState(data.Id, data.StartStar);
            next.level = nextLevel;
            next.star = nextStar;
            after = CCompanionDetailInfo.Build(data, next);
            hasAfter = after != null;
        }

        if (isLevelUp)
        {
            rows.Add(new CStatRow(SkillMultiplierLabel, now.skillMultiplier.ToString("0.##") + MultiplierSuffix, hasAfter ? after.skillMultiplier.ToString("0.##") + MultiplierSuffix : string.Empty));
        }

        if (data.skill == null)
        {
            return;
        }

        // 지금 상태와 강화 후 상태의 스킬 수치를 팀원 계산으로 비교 (강화할 수 없으면 지금 상태끼리)
        List<SkillValueChange> changes = CSkillValuePreview.Compare(data.skill, data.skillGrowthRate, data.upgradeTable,
            now.star, now.level, nextStar, nextLevel);
        AddSkillChangeRows(rows, changes, hasAfter);
    }

    // 스킬 수치 한 줄씩. 새로 해금되는 효과는 현재 칸에 "-". 강화 후가 없으면 강화 후 칸을 비운다.
    private static void AddSkillChangeRows(List<CStatRow> rows, List<SkillValueChange> changes, bool hasAfter)
    {
        for (int i = 0; i < changes.Count; i++)
        {
            SkillValueChange change = changes[i];

            // 수치가 없는 효과는 새로 해금될 때만 보여 준다
            if (change.kind == SkillValueKind.None && !change.isNew)
            {
                continue;
            }

            // 증가 버프(+%)는 효과 이름이 이미 "공격력 증가"처럼 끝나므로 수치 이름(증가율)을 붙이지 않는다
            string name = change.kind == SkillValueKind.Percent ? change.effectName : change.effectName + " " + change.valueName;
            string label = change.isNew ? NewEffectPrefix + change.effectName : name;
            string left = change.isNew ? NoValueText : CSkillValuePreview.FormatValue(change.kind, change.from);
            string right = string.Empty;

            if (hasAfter)
            {
                right = change.kind != SkillValueKind.None ? CSkillValuePreview.FormatValue(change.kind, change.to) : NewEffectText;
            }

            rows.Add(new CStatRow(label, left, right));
        }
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
        entry.kindName = CCompanionDetailText.TypeName(info.type);
        entry.grade = info.grade;
        entry.portrait = info.illust;
        entry.icon = data != null ? data.icon : null;
        // 동료 → previewModel은 비워 두고 일러스트(portrait)로 보여 줌
        entry.badge = CFormationReader.GetPartyBadge(info.companionId);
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

    private static string ToText(CompanionUpgradeResult result)
    {
        switch (result)
        {
            case CompanionUpgradeResult.Success:
                return string.Empty;

            case CompanionUpgradeResult.NotOwned:
                return NotOwnedText;

            case CompanionUpgradeResult.NoTable:
                return NoTableText;

            case CompanionUpgradeResult.AtLevelCap:
                return AtLevelCapText;

            case CompanionUpgradeResult.MaxStar:
                return MaxStarText;

            case CompanionUpgradeResult.NotEnoughGold:
                return NotEnoughMaterialText;

            case CompanionUpgradeResult.NotEnoughPieces:
                return NotEnoughPiecesText;

            default:
                return NotReadyText;
        }
    }
}
