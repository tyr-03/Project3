using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// [CP-01] 동료 상세 정보 표시용 데이터
/// UI와 무관하게 값만 담는다. 본 UI는 이 데이터를 받아 원하는 방식으로 그리면 된다.
/// 생성은 CCompanionDetailInfo.Build(...)
/// </summary>
public class CCompanionDetailInfo
{
    #region 상수
    public const int UnknownCount = -1;     // 아직 연동되지 않은 값 (보유 조각 수 등)
    #endregion

    #region 외부 연동
    /// <summary>
    /// 동료 ID → 보유 강화 조각 수 (동료 등급의 조각). CCompanionUpgradeService가 재화 파트와 연결
    /// </summary>
    public static Func<string, int> PieceCountProvider;

    /// <summary>
    /// 보유 골드(복제물질). CCompanionUpgradeService가 재화 파트와 연결. 없으면 UnknownCount
    /// </summary>
    public static Func<int> GoldProvider;

    /// <summary>
    /// [CP-05] 동료 ID → 장착 총기 데이터. CEquipmentManager가 연결하며, 장착이 없거나 매니저가 없으면 null (장착 없음으로 표시)
    /// </summary>
    public static Func<string, CEquipmentData> EquippedGunProvider;
    #endregion

    #region 필드 - 기본 정보
    public string companionId;
    public string displayName;
    public Grade grade;
    public CompanionType type;
    public Sprite illust;               // 일러스트가 없으면 아이콘

    public int star;
    public int level;
    public int levelCap;                // 강화 테이블이 없으면 0
    public bool isMaxStar;
    public bool isAtLevelCap;

    public StatBlock stat;              // 레벨·성급 반영 최종 스탯
    #endregion

    #region 필드 - 스킬
    public CSkillData skill;
    public float cooldown;
    public float duration;
    public float skillGrowthRate;       // 레벨당 스킬 수치 증가율 (0.05 = +5%)
    public float skillMultiplier;       // 현재 성장 배율 = 레벨 배율 x 성급 배율 (★1 Lv.1 = 1.0)
    public float skillStarMultiplier;   // 그중 성급 배율 (강화 테이블 없으면 1.0)

    /// <summary>
    /// 현재 성급까지 해금된 효과와 수치
    /// </summary>
    public List<SkillEffectValue> effects = new List<SkillEffectValue>();

    /// <summary>
    /// 스킬의 전체 성급 해금 목록 (★, 설명, 해금 여부)
    /// </summary>
    public List<StarUnlockInfo> starUnlocks = new List<StarUnlockInfo>();

    /// <summary>
    /// [캠프] 전투에서 시전할 스킬 성급 (선택값이 없으면 가장 높은 해금 성급). 고를 것이 없으면 0 (오퍼레이터)
    /// </summary>
    public int selectedSkillStar;

    /// <summary>
    /// 레벨 +1 시 스킬 수치 변화. 레벨 상한이면 비어 있음
    /// </summary>
    public List<SkillValueChange> nextLevelChanges = new List<SkillValueChange>();

    /// <summary>
    /// 성급 +1 시 스킬 변화 (새 효과 해금 + 수치 변화). 최대 성급이면 비어 있음
    /// 같은 레벨 기준으로 비교한다. (성급 강화는 레벨을 바꾸지 않음)
    /// </summary>
    public List<SkillValueChange> nextStarChanges = new List<SkillValueChange>();
    #endregion

    #region 필드 - 성급 강화 / 장비
    public int nextLevelCap;            // 다음 성급의 레벨 상한 (최대 성급이면 현재 상한)
    public int starUpPieceCost;         // 다음 성급 필요 조각 수 (최대 성급이면 -1, 테이블 없으면 0)
    public int ownedPieces = UnknownCount;
    public int levelUpCost;             // 다음 레벨 골드 비용 (레벨 상한이거나 테이블 없으면 0)
    public int ownedGold = UnknownCount;
    public CEquipmentData equippedGun;
    #endregion

    #region 프로퍼티
    public bool HasPieceCount => ownedPieces != UnknownCount;
    public bool CanStarUp => !isMaxStar && HasPieceCount && starUpPieceCost > 0 && ownedPieces >= starUpPieceCost;
    public bool HasGold => ownedGold != UnknownCount;
    public bool CanLevelUp => !isAtLevelCap && HasGold && levelUpCost > 0 && ownedGold >= levelUpCost;
    #endregion

    #region 생성
    /// <summary>
    /// 보유 동료의 상세 정보 (정적 데이터는 CGameDatabase에서 조회). 조회 실패 시 null
    /// </summary>
    public static CCompanionDetailInfo Build(OwnedCompanion owned)
    {
        if (owned == null || CGameDatabase.Instance == null)
        {
            return null;
        }

        return Build(CGameDatabase.Instance.GetCompanion(owned.companionId), owned.upgrade, owned.selectedSkillStar);
    }

    /// <summary>
    /// 정적 데이터 + 강화 상태로 상세 정보 생성. state가 null이면 시작 상태(시작 성급, 레벨 1)
    /// </summary>
    public static CCompanionDetailInfo Build(CCompanionData data, UpgradeState state)
    {
        return Build(data, state, 0);
    }

    /// <summary>
    /// 정적 데이터 + 강화 상태 + 캠프에서 고른 스킬 성급(0 = 선택 안 함)으로 상세 정보 생성
    /// </summary>
    public static CCompanionDetailInfo Build(CCompanionData data, UpgradeState state, int selectedSkillStar)
    {
        if (data == null)
        {
            return null;
        }

        int star = state != null ? state.star : data.StartStar;
        int level = state != null ? state.level : 1;
        var table = data.upgradeTable;

        var info = new CCompanionDetailInfo
        {
            companionId = data.Id,
            displayName = data.displayName,
            grade = data.grade,
            type = data.type,
            illust = data.illust != null ? data.illust : data.icon,
            star = star,
            level = level,
            isMaxStar = star >= CUpgradeTableData.MaxStar,
            stat = CStatCalculator.GetCompanionStat(data, level, star),
            skill = data.skill,
            skillGrowthRate = data.skillGrowthRate,
            skillMultiplier = CStatCalculator.GetSkillMultiplier(data.skillGrowthRate, level, star, table),
            skillStarMultiplier = table != null ? table.GetStarMultiplier(star) : 1f
        };

        // 레벨 상한 / 성급 강화 비용
        if (table != null)
        {
            info.levelCap = table.GetLevelCap(star);
            info.nextLevelCap = info.isMaxStar ? info.levelCap : table.GetLevelCap(star + 1);
            info.starUpPieceCost = table.GetStarUpCost(star);
            info.isAtLevelCap = level >= info.levelCap;
            info.levelUpCost = info.isAtLevelCap ? 0 : table.GetLevelUpCost(level);
        }
        else
        {
            info.starUpPieceCost = info.isMaxStar ? -1 : 0;
        }

        BuildSkill(info, data, selectedSkillStar);

        // 외부 파트 연동 값
        if (PieceCountProvider != null)
        {
            info.ownedPieces = PieceCountProvider(data.Id);
        }

        if (GoldProvider != null)
        {
            info.ownedGold = GoldProvider();
        }

        if (EquippedGunProvider != null)
        {
            info.equippedGun = EquippedGunProvider(data.Id);
        }

        return info;
    }
    #endregion

    #region 커스텀 (private)
    private static void BuildSkill(CCompanionDetailInfo info, CCompanionData data, int selectedSkillStar)
    {
        var skill = data.skill;

        if (skill == null)
        {
            return;
        }

        info.cooldown = data.SkillCooldown;
        info.duration = skill.duration;
        info.effects = CSkillValuePreview.GetEffects(skill, info.star, info.level, data.skillGrowthRate, data.upgradeTable);
        info.selectedSkillStar = skill.ResolveSelectedStar(info.star, selectedSkillStar);

        foreach (StarUnlock u in skill.starUnlocks)
        {
            bool unlocked = u.star <= info.star;
            bool passive = skill.isPassive || u.isPassive;

            info.starUnlocks.Add(new StarUnlockInfo
            {
                star = u.star,
                effect = u.effect,
                description = string.IsNullOrEmpty(u.description) ? CSkillValuePreview.GetEffectName(u.effect) : u.description,
                unlocked = unlocked,
                isPassive = passive,
                selectable = unlocked && !passive,
                selected = unlocked && !passive && u.star == info.selectedSkillStar
            });
        }

        info.starUnlocks.Sort((a, b) => a.star.CompareTo(b.star));

        // 레벨업 미리보기 (상한이면 없음, 테이블이 없으면 상한을 모르므로 +1 허용)
        if (!info.isAtLevelCap)
        {
            info.nextLevelChanges = CSkillValuePreview.Compare(skill, data.skillGrowthRate, data.upgradeTable, info.star, info.level, info.star, info.level + 1);
        }

        // 성급 강화 미리보기
        if (!info.isMaxStar)
        {
            info.nextStarChanges = CSkillValuePreview.Compare(skill, data.skillGrowthRate, data.upgradeTable, info.star, info.level, info.star + 1, info.level);
        }
    }
    #endregion
}

/// <summary>
/// 성급 해금 목록 1줄
/// </summary>
public struct StarUnlockInfo
{
    public int star;
    public SkillEffectType effect;
    public string description;
    public bool unlocked;
    public bool isPassive;      // 선택 없이 항상 적용 (딜러/힐러 ★5, 오퍼레이터 전체)
    public bool selectable;     // 캠프에서 고를 수 있음 (해금 + 액티브)
    public bool selected;       // 현재 전투에서 시전할 효과
}
