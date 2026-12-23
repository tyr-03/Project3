using System.Collections.Generic;
using UnityEngine;

#region 상세 설명
/*
[동료 강화와 총기 강화를 화면 하나로 그리는 방법]
동료 강화와 총기 강화는 배치·조작이 같고, 이름·정렬 이름·조각 이름과 데이터를 가져오는 곳만 다르다.
그래서 강화 파트(CUpgradePart)는 이 부모 타입만 알고, 데이터는 "제공자"가 팀원 코드에서 읽어 CUpgradeEntry로 넘긴다.
목록·정렬·바뀜 알림은 부모 CListSource에 있고, 여기에는 강화에 필요한 것(사유, 실행, 미리보기, 조각 이름)만 있다.
  - CCompanionUpgradeSource: CPartyManager + CCompanionUpgradeService
  - CGunUpgradeSource: CEquipmentManager + CEquipmentUpgradeService
방어구 등 새 강화 대상이 생기면 제공자만 하나 더 만들어 화면에 연결하면 된다. (윤곽선 COutlineView와 같은 갈아 끼우는 구조)

- 강화 판정·재화 차감·저장 요청은 팀원 서비스가 한다. 제공자는 결과를 화면 문구로 바꾸는 일만 한다.
- 실패 사유 문구는 UI 문구라 여기 상수로 모았다. (팀원 서비스의 문구는 "골드"라고 쓰는 곳이 있어 화면 용어 "복제 물질"과 맞추기 위함)
*/
#endregion
/// <summary>
/// 보유 목록(CListSource)에 더해 강화를 실행하는 제공자의 부모 클래스 (동료·총기 등)
/// 사용 방법
///  - 직접 붙이지 않고 상속한 부품(CCompanionUpgradeSource, CGunUpgradeSource)을 UICampManage 프리팹에 붙여 CCampManageScreen의 구역에 연결한다.
///  - GetBlockReason으로 버튼을 막고, TryUpgrade / TryLevelUp으로 실행하고, GetPreviewRows로 미리보기 표를 채운다.
/// </summary>
public abstract class CUpgradeSource : CListSource
{
    #region 상수
    // 사유 문구 (CUpgradePart가 사유 상자의 색·문구를 고를 때도 비교하므로 public)
    public const string NotReadyText = "강화 정보를 불러오지 못했습니다.";
    public const string NotOwnedText = "보유하지 않은 대상입니다.";
    public const string NoTableText = "강화 데이터가 없습니다.";
    public const string AtLevelCapText = "레벨 상한입니다. 성급 강화가 필요합니다.";
    public const string MaxStarText = "이미 최대 성급입니다.";
    public const string NotEnoughMaterialText = "복제 물질이 부족합니다.";
    public const string NotEnoughPiecesText = "강화 조각이 부족합니다.";

    // 미리보기 표 공통 줄
    protected const string LevelRowLabel = "레벨 / 상한";
    protected const string StarRowLabel = "성급";
    protected const string StarSuffix = "성";
    #endregion

    #region 프로퍼티 - 화면 문구
    public abstract string PieceName { get; }       // 예: 동료 조각 (앞에 등급이 붙음)
    #endregion

    /// <summary>
    /// 지금 강화할 수 없는 사유. 할 수 있으면 빈 문자열
    /// </summary>
    public abstract string GetBlockReason(string id, EUpgradeMode mode);

    /// <summary>
    /// 강화를 실행한다. 성공하면 빈 문자열, 실패하면 사유
    /// </summary>
    public abstract string TryUpgrade(string id, EUpgradeMode mode);

    /// <summary>
    /// 레벨을 count만큼 올린다. 성공하면 빈 문자열, 실패하면 사유.
    /// 기본은 TryUpgrade(레벨업)를 count번 반복하고 중간에 실패하면 멈춘다. 한 번에 올리는 함수가 있는 제공자(동료, 총기)는 덮어쓴다.
    /// </summary>
    public virtual string TryLevelUp(string id, int count)
    {
        for (int i = 0; i < count; i++)
        {
            string reason = TryUpgrade(id, EUpgradeMode.LevelUp);

            if (!string.IsNullOrEmpty(reason))
            {
                return reason;
            }
        }

        return string.Empty;
    }

    /// <summary>
    /// 강화 미리보기 표의 줄들을 채운다. (레벨·상한, 성급, 공격력 등. 동료·총기 모두 강화 후 값까지. 최대일 때는 현재 값만)
    /// </summary>
    /// <param name="id">대상 id</param>
    /// <param name="mode">레벨업 / 성급 강화</param>
    /// <param name="rows">채울 목록 (안에서 비우고 채움)</param>
    public abstract void GetPreviewRows(string id, EUpgradeMode mode, List<CStatRow> rows);

    /// <summary>
    /// 동료·총기 공통 줄의 현재 값만 채운다: 레벨 / 상한, 성급, 공격력, 공격 속도, 관통력, 치명타 확률, 치명타 배율
    /// 스탯 계산은 팀원 CStatCalculator.GetStat을 그대로 쓴다. (UI는 숫자를 글자로만 바꿈)
    /// "강화 후" 칸은 비워 둔다. 강화하면 레벨·성급이 어떻게 되는지는 팀원 강화 규칙이라 UI가 따라 짜지 않는다.
    /// (동료는 팀원 CCompanionDetailInfo가 강화 후 값을 주므로 CCompanionUpgradeSource가 따로 채운다)
    /// (총기는 CEquipmentUpgradeService.TryPreviewLevelUp / TryPreviewStarUp로 CGunUpgradeSource가 따로 채운다. 이 함수는 강화 후가 없을 때만 씀)
    /// </summary>
    /// <param name="isGun">총기면 공격 속도를 "연사 배율 1.35배", 동료면 "공격 속도 보너스 8%"로 표시</param>
    protected static void AddCurrentRows(List<CStatRow> rows, StatBlock baseStat, CUpgradeTableData table, int level, int star, bool isGun)
    {
        int cap = table != null ? table.GetLevelCap(star) : 0;
        rows.Add(new CStatRow(LevelRowLabel, level + " / " + cap, string.Empty));
        rows.Add(new CStatRow(StarRowLabel, star + StarSuffix, string.Empty));

        StatBlock now = CStatCalculator.GetStat(baseStat, table, level, star);
        AddStatRows(rows, now, now, false, isGun, isGun);
    }

    /// <summary>
    /// 스탯 줄(공격력 ~ 치명타 배율)을 채운다. hasAfter가 false면 "강화 후" 칸은 비운다.
    /// 글자 모양은 공용 CStatText (총기 비교·최종 스탯 창과 같게)
    /// </summary>
    /// <param name="now">현재 스탯</param>
    /// <param name="after">강화 후 스탯 (hasAfter가 false면 안 씀)</param>
    /// <param name="hasAfter">강화 후 값을 보여 줄지</param>
    /// <param name="isGun">공격 속도 표시 방식 (AddCurrentRows와 같음)</param>
    /// <param name="withPenetration">관통력 줄을 넣을지 (동료 자체 강화에는 관통력 제외)</param>
    protected static void AddStatRows(List<CStatRow> rows, StatBlock now, StatBlock after, bool hasAfter, bool isGun, bool withPenetration = true)
    {
        rows.Add(new CStatRow(CStatText.AttackLabel, CStatText.Attack(now), hasAfter ? CStatText.Attack(after) : string.Empty));

        if (isGun)
        {
            rows.Add(new CStatRow(CStatText.FireRateLabel, CStatText.FireRate(now), hasAfter ? CStatText.FireRate(after) : string.Empty));
        }
        else
        {
            rows.Add(new CStatRow(CStatText.AttackSpeedLabel, CStatText.AttackSpeedBonus(now), hasAfter ? CStatText.AttackSpeedBonus(after) : string.Empty));
        }

        if (withPenetration)
        {
            rows.Add(new CStatRow(CStatText.PenetrationLabel, CStatText.Penetration(now), hasAfter ? CStatText.Penetration(after) : string.Empty));
        }
        rows.Add(new CStatRow(CStatText.CritChanceLabel, CStatText.CritChance(now), hasAfter ? CStatText.CritChance(after) : string.Empty));
        rows.Add(new CStatRow(CStatText.CritDamageLabel, CStatText.CritDamage(now), hasAfter ? CStatText.CritDamage(after) : string.Empty));
    }
}
