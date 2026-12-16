using System;
using System.Collections.Generic;
using UnityEngine;

#region 상세 설명
/*
[동료 강화와 총기 강화를 화면 하나로 그리는 방법]
시안에서 동료 강화와 총기 강화는 배치·조작이 같고, 이름·정렬 이름·조각 이름과 데이터를 가져오는 곳만 다르다.
그래서 화면(CCampManageScreen과 파트들)은 이 부모 타입만 알고, 데이터는 "제공자"가 팀원 코드에서 읽어 CUpgradeEntry로 넘긴다.
  - CCompanionUpgradeSource: CPartyManager + CCompanionUpgradeService
  - CGunUpgradeSource: CEquipmentManager + CEquipmentUpgradeService
방어구 등 새 강화 대상이 생기면 제공자만 하나 더 만들어 화면에 연결하면 된다. (윤곽선 COutlineView와 같은 갈아 끼우는 구조)

- 강화 판정·재화 차감·저장 요청은 팀원 서비스가 한다. 제공자는 결과를 화면 문구로 바꾸는 일만 한다.
- 실패 사유 문구는 UI 문구라 여기 상수로 모았다. (팀원 서비스의 문구는 "골드"라고 쓰는 곳이 있어 화면 용어 "복제 물질"과 맞추기 위함)
*/
#endregion
/// <summary>
/// 강화 화면에 보여 줄 강화 대상(동료·총기 등) 목록을 주고, 강화를 실행하는 제공자의 부모 클래스
/// 사용 방법
///  - 직접 붙이지 않고 상속한 부품(CCompanionUpgradeSource, CGunUpgradeSource)을 UICampManage 프리팹에 붙여 CCampManageScreen에 연결한다.
///  - 화면은 보여 주는 동안 StartWatching / StopWatching으로 바뀜 알림을 켜고 끈다. GetList / Get으로 그리고, GetBlockReason으로 버튼을 막고, TryUpgrade로 실행한다. 바깥에서 값이 바뀌면 OnChanged로 알린다.
/// </summary>
public abstract class CUpgradeSource : MonoBehaviour
{
    #region 상수
    protected const string NotReadyText = "강화 정보를 불러오지 못했습니다.";
    protected const string NotOwnedText = "보유하지 않은 대상입니다.";
    protected const string NoTableText = "강화 데이터가 없습니다.";
    protected const string AtLevelCapText = "레벨 상한입니다. 성급 강화가 필요합니다.";
    protected const string MaxStarText = "이미 최대 성급입니다.";
    protected const string NotEnoughMaterialText = "복제 물질이 부족합니다.";
    protected const string NotEnoughPiecesText = "강화 조각이 부족합니다.";

    // 미리보기 표 공통 줄
    protected const string LevelRowLabel = "레벨 / 상한";
    protected const string StarRowLabel = "성급";
    protected const string StarSuffix = "성";
    #endregion

    #region 이벤트
    // 강화 성공, 보유 목록 변경 등으로 다시 그려야 할 때
    public event Action OnChanged;
    #endregion

    #region 프로퍼티 - 화면 문구
    public abstract string Title { get; }           // 예: 동료 강화
    public abstract string ListTitle { get; }       // 예: 보유 동료
    public abstract string KindSortLabel { get; }   // 종류 정렬 이름 (속성 / 총기 종류)
    public abstract string PieceName { get; }       // 예: 동료 조각 (앞에 등급이 붙음)
    #endregion

    #region 프로퍼티 - 정렬 항목 / 종류 필터
    private static readonly EUpgradeSort[] DefaultSortOptions =
    {
        EUpgradeSort.Acquired, EUpgradeSort.Level, EUpgradeSort.Grade, EUpgradeSort.Kind
    };

    /// <summary>
    /// 정렬 펼침 목록에 보일 항목 순서. 제공자마다 바꿀 수 있다. (기본: 획득순 / 레벨 / 등급 / 종류)
    /// </summary>
    public virtual EUpgradeSort[] SortOptions => DefaultSortOptions;

    /// <summary>
    /// 종류 정렬을 고르면 오른쪽에 펼칠 필터 이름 (첫 칸 = 전체). null이면 필터 없이 종류 정렬만 한다.
    /// </summary>
    public virtual IList<string> KindFilterNames => null;

    /// <summary>
    /// 고른 종류 필터 번호 (KindFilterNames의 칸, 0 = 전체). 종류 정렬일 때만 GetList에 적용된다.
    /// </summary>
    public int KindFilter { get; set; }
    #endregion

    /// <summary>
    /// 바뀜 알림(OnChanged)을 보내기 시작한다. 강화 화면이 이 제공자를 보여 줄 때 부른다.
    /// (매니저가 씬에 늦게 생길 수 있어 켜질 때가 아니라 화면을 열 때 구독)
    /// </summary>
    public abstract void StartWatching();

    /// <summary>
    /// 바뀜 알림을 멈춘다. 화면을 닫거나 다른 제공자로 바꿀 때 부른다.
    /// </summary>
    public abstract void StopWatching();

    /// <summary>
    /// 보유 목록을 정렬해서 준다. 매니저가 없으면 빈 목록
    /// </summary>
    /// <param name="sort">정렬 기준</param>
    /// <param name="isAscending">기본 순서를 뒤집으려면 true (기본: 높은 레벨·등급, 최근 획득이 앞, 속성·종류는 종류 순)</param>
    public abstract List<CUpgradeEntry> GetList(EUpgradeSort sort, bool isAscending);

    /// <summary>
    /// 대상 하나의 최신 값. 없으면 null
    /// </summary>
    public abstract CUpgradeEntry Get(string id);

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
    /// 기본은 TryUpgrade(레벨업)를 count번 반복하고 중간에 실패하면 멈춘다. 한 번에 올리는 함수가 있는 제공자(동료)는 덮어쓴다.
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
        AddStatRows(rows, now, now, false, isGun);
    }

    /// <summary>
    /// 스탯 줄(공격력 ~ 치명타 배율)을 채운다. hasAfter가 false면 "강화 후" 칸은 비운다.
    /// 글자 모양은 공용 CStatText (총기 비교·최종 스탯 창과 같게)
    /// </summary>
    /// <param name="now">현재 스탯</param>
    /// <param name="after">강화 후 스탯 (hasAfter가 false면 안 씀)</param>
    /// <param name="hasAfter">강화 후 값을 보여 줄지</param>
    /// <param name="isGun">공격 속도 표시 방식 (AddCurrentRows와 같음)</param>
    protected static void AddStatRows(List<CStatRow> rows, StatBlock now, StatBlock after, bool hasAfter, bool isGun)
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

        rows.Add(new CStatRow(CStatText.PenetrationLabel, CStatText.Penetration(now), hasAfter ? CStatText.Penetration(after) : string.Empty));
        rows.Add(new CStatRow(CStatText.CritChanceLabel, CStatText.CritChance(now), hasAfter ? CStatText.CritChance(after) : string.Empty));
        rows.Add(new CStatRow(CStatText.CritDamageLabel, CStatText.CritDamage(now), hasAfter ? CStatText.CritDamage(after) : string.Empty));
    }

    /// <summary>
    /// 상속한 쪽이 데이터 변경을 알릴 때 부른다. (event는 선언한 클래스에서만 호출할 수 있어 함수로 열어 둠)
    /// </summary>
    protected void NotifyChanged()
    {
        OnChanged?.Invoke();
    }

    /// <summary>
    /// 오름차순이면 기본 정렬 결과를 뒤집는다.
    /// </summary>
    protected static void ApplyOrder(List<CUpgradeEntry> list, bool isAscending)
    {
        if (isAscending)
        {
            list.Reverse();
        }
    }
}
