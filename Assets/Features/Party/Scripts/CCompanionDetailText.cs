using System.Collections.Generic;
using System.Text;

/// <summary>
/// [CP-01] CCompanionDetailInfo → 표시 문자열
/// 텍스트 위주 UI(테스트 UI, 임시 패널)에서 공용으로 쓴다. 본 UI가 아이콘/색으로 따로 그린다면 쓰지 않아도 된다.
/// </summary>
public static class CCompanionDetailText
{
    #region 커스텀 (public)
    public static string TypeName(CompanionType type)
    {
        switch (type)
        {
            case CompanionType.Healer:   return "힐러";
            case CompanionType.Esper:    return "에스퍼";
            case CompanionType.Dealer:   return "딜러";
            case CompanionType.Operator: return "오퍼레이터";
            default:                     return type.ToString();
        }
    }

    /// <summary>
    /// 예: ★2   Lv.5 / 20
    /// </summary>
    public static string StarLevel(CCompanionDetailInfo info)
    {
        return info.levelCap > 0 ? $"★{info.star}   Lv.{info.level} / {info.levelCap}" : $"★{info.star}   Lv.{info.level}";
    }

    /// <summary>
    /// 예: 쿨타임 10초  지속 3초 / 레벨당 +5%, 성급 x1.1 (현재 수치 x1.16)
    /// </summary>
    public static string SkillStat(CCompanionDetailInfo info)
    {
        var sb = new StringBuilder();
        bool isPassive = info.skill != null && info.skill.isPassive;
        sb.Append(isPassive ? "상시 적용 (편성 중)" : $"쿨타임 {info.cooldown:0.#}초");

        if (!isPassive && info.duration > 0f)
        {
            sb.Append($"  지속 {info.duration:0.#}초");
        }

        sb.Append($"\n레벨당 +{info.skillGrowthRate * 100f:0.#}%, 성급 x{info.skillStarMultiplier:0.##} (현재 수치 x{info.skillMultiplier:0.##})");

        return sb.ToString();
    }

    /// <summary>
    /// 현재 효과 수치 목록. 예: 힐 · 회복량 10.5
    /// </summary>
    public static string Effects(CCompanionDetailInfo info)
    {
        var sb = new StringBuilder();

        foreach (var e in info.effects)
        {
            sb.Append(e.effectName);

            if (e.usesDefault)
            {
                sb.Append($" · {e.valueName} 기본값");
            }
            else if (e.kind != SkillValueKind.None)
            {
                sb.Append($" · {e.valueName} {CSkillValuePreview.FormatValue(e.kind, e.value)}");
            }

            sb.AppendLine();
        }

        return sb.ToString().TrimEnd();
    }

    /// <summary>
    /// 성급 해금 목록. 아직 못 연 것은 회색 (TMP 리치 텍스트)
    /// </summary>
    public static string StarUnlocks(CCompanionDetailInfo info, bool richText = true)
    {
        var sb = new StringBuilder();

        foreach (var u in info.starUnlocks)
        {
            string line = $"★{u.star}  {u.description}";

            if (u.isPassive)
            {
                line += " [패시브]";
            }
            else if (u.selected)
            {
                line += " [선택]";
            }

            if (u.unlocked || !richText)
            {
                sb.AppendLine(u.unlocked ? line : $"{line} (잠김)");
            }
            else
            {
                sb.AppendLine($"<color=#888888>{line}</color>");
            }
        }

        return sb.ToString().TrimEnd();
    }

    /// <summary>
    /// 수치 변화 목록. 예: 회복량 10 → 10.5 / [신규] 쉴드
    /// 바뀌는 것이 없으면 emptyText
    /// </summary>
    public static string Changes(List<SkillValueChange> changes, string emptyText = "변화 없음")
    {
        var sb = new StringBuilder();

        foreach (var c in changes)
        {
            if (!c.HasChanged)
            {
                continue;
            }

            if (c.isNew)
            {
                sb.Append($"[신규] {c.effectName}");

                if (c.kind != SkillValueKind.None)
                {
                    sb.Append($" ({c.valueName} {CSkillValuePreview.FormatValue(c.kind, c.to)})");
                }
            }
            else
            {
                sb.Append($"{c.effectName} {c.valueName} {CSkillValuePreview.FormatValue(c.kind, c.from)} → {CSkillValuePreview.FormatValue(c.kind, c.to)}");
            }

            sb.AppendLine();
        }

        return sb.Length > 0 ? sb.ToString().TrimEnd() : emptyText;
    }

    /// <summary>
    /// 레벨업 / 성급 강화 시 스킬 수치 증가량 블록
    /// </summary>
    public static string Growth(CCompanionDetailInfo info)
    {
        var sb = new StringBuilder();

        if (info.isAtLevelCap)
        {
            sb.AppendLine("레벨업: 레벨 상한 도달 (성급 강화 필요)");
        }
        else
        {
            sb.AppendLine($"레벨업 (Lv.{info.level} → Lv.{info.level + 1})");
            sb.AppendLine(Changes(info.nextLevelChanges));
        }

        if (info.isMaxStar)
        {
            sb.Append("성급 강화: 최대 성급");
        }
        else
        {
            sb.AppendLine($"성급 강화 (★{info.star} → ★{info.star + 1}, 레벨 상한 {info.levelCap} → {info.nextLevelCap})");
            sb.Append(Changes(info.nextStarChanges));
        }

        return sb.ToString().TrimEnd();
    }

    /// <summary>
    /// 예: 강화 조각 3 / 5  · 보유 수 연동 전이면 "다음 성급 필요 조각 5개"
    /// </summary>
    public static string StarUp(CCompanionDetailInfo info)
    {
        if (info.isMaxStar)
        {
            return "최대 성급";
        }

        if (info.starUpPieceCost <= 0)
        {
            return string.Empty;    // 강화 테이블 없음
        }

        return info.HasPieceCount ? $"{info.grade} 강화 조각 {info.ownedPieces} / {info.starUpPieceCost}" : $"다음 성급 필요 조각 {info.starUpPieceCost}개";
    }

    /// <summary>
    /// 예: 레벨업 골드 120 (보유 500) · 상한이면 "레벨 상한 도달 · 성급 강화 필요"
    /// </summary>
    public static string LevelUp(CCompanionDetailInfo info)
    {
        if (info.isAtLevelCap)
        {
            return info.isMaxStar ? "최대 레벨" : "레벨 상한 도달 · 성급 강화 필요";
        }

        if (info.levelUpCost <= 0)
        {
            return string.Empty;    // 강화 테이블 없음
        }

        if (!info.HasGold)
        {
            return $"레벨업 골드 {info.levelUpCost}";
        }

        string lack = info.ownedGold < info.levelUpCost ? $" · {info.levelUpCost - info.ownedGold} 부족" : string.Empty;
        return $"레벨업 골드 {info.levelUpCost} (보유 {info.ownedGold}){lack}";
    }

    /// <summary>
    /// 레벨업 / 성급 강화 실패 안내 문구 (성공이면 빈 문자열)
    /// </summary>
    public static string UpgradeResult(CompanionUpgradeResult result)
    {
        switch (result)
        {
            case CompanionUpgradeResult.Success:         return string.Empty;
            case CompanionUpgradeResult.AtLevelCap:      return "레벨 상한입니다. 성급 강화가 필요합니다.";
            case CompanionUpgradeResult.MaxStar:         return "이미 최대 성급입니다.";
            case CompanionUpgradeResult.NotEnoughGold:   return "골드가 부족합니다.";
            case CompanionUpgradeResult.NotEnoughPieces: return "강화 조각이 부족합니다.";
            case CompanionUpgradeResult.NotOwned:        return "보유하지 않은 동료입니다.";
            case CompanionUpgradeResult.NoTable:         return "강화 데이터가 없습니다.";
            default:                                     return "지금은 강화할 수 없습니다.";
        }
    }

    public static string Gun(CCompanionDetailInfo info)
    {
        var gun = info.equippedGun;

        // [CP-05] 예: 장착 총기: 권총 C (SR · Pistol)
        return gun != null ? $"장착 총기: {gun.displayName} ({gun.grade} · {gun.gunType})" : "장착 총기: 없음";
    }
    #endregion
}
