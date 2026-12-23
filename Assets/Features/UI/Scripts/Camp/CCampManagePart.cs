using System;
using System.Collections.Generic;
using UnityEngine;

#region 상세 설명
/*
연구실·무기고의 탭은 위 제목·버튼과 열고 닫기가 똑같다. 그 공통 부분은 CCampManageScreen이 갖고,
탭마다 다른 부분(왼쪽 아래 줄들, 아래 줄 버튼, 그 파트만의 단축키)만 이 부품을 상속한 파트(CFormationPart, CUpgradePart 등)가 갖는다.
- 왼쪽 위 그림 칸과 오른쪽 보유 목록은 Screen이 빌려준다. 쓰지 않는 파트는 UsesList를 false로 덮어쓰고 자기 배치를 직접 가진다.
- 같은 파트를 여러 구역(연구실, 무기고)이 같이 쓸 수 있다. 동료/총기 구분은 Screen.IsGunMode로 읽는다.
Screen(CCampManageScreen)은 지금 파트만 켜 두고(Enter) 나머지는 꺼 둔다(Exit). 전환해도 Screen은 그대로라 열고 닫는 순서 문제가 없다.

- 파트 오브젝트는 처음에 꺼져 있을 수 있어 Awake가 늦게 불린다. 그래서 준비(버튼 연결 등)는 Awake 대신
  Screen이 Awake에서 불러 주는 OnSetup에서 한다.
- 여러 파트가 똑같이 쓰는 것(Style, NoValueText, 총기 비교 줄 FillGunCompareRows)도 여기에 둔다.
- 다른 파트로 넘어가거나 화면을 닫기 전에 RequestLeave를 부른다. 편성처럼 적용하지 않은 변경이 있으면 묻고, 괜찮을 때 leave를 실행한다.
*/
#endregion
/// <summary>
/// 캠프 연구실·무기고 공통 화면(CCampManageScreen) 안에서 탭마다 갈아 끼우는 파트의 부모 클래스
/// 사용 방법
///  - 직접 붙이지 않고 상속한 클래스(CFormationPart, CUpgradePart 등)를 파트 오브젝트에 붙이고, Screen의 구역별 parts에 탭 순서대로 연결한다.
///  - Screen 기능(목록, 그림 칸, 확인 창, 지금 고른 대상 등)은 Screen으로 쓴다.
/// </summary>
public abstract class CCampManagePart : MonoBehaviour
{
    #region 상수
    // 보여 줄 값이 없을 때 글자
    protected const string NoValueText = "-";
    #endregion

    #region 프로퍼티
    // 이 파트를 가진 Screen 화면
    protected CCampManageScreen Screen { get; private set; }

    // 강화·편성 화면이 같이 쓰는 색·그림 모음 (화면에 없으면 null)
    protected CCompanionUpgradeStyle Style { get; private set; }

    // 다음 탭 버튼에 보일 이름 ("알파", "편성", "강화")
    public abstract string PartName { get; }

    // Screen의 왼쪽 위 그림 칸과 오른쪽 보유 목록을 쓰는지 (기본: 씀)
    public virtual bool UsesList => true;
    #endregion

    /// <summary>
    /// Screen이 Awake에서 한 번 부른다. 꺼진 채로 시작하고, OnSetup에서 버튼 연결 등을 한다.
    /// </summary>
    public void Setup(CCampManageScreen screen)
    {
        Screen = screen;
        Style = screen.GetComponentInChildren<CCompanionUpgradeStyle>(true);
        gameObject.SetActive(false);
        OnSetup();
    }

    /// <summary>
    /// 이 파트를 켠다. (화면이 열리거나 이 파트로 넘어올 때)
    /// </summary>
    public void Enter()
    {
        gameObject.SetActive(true);
        OnEnter();
    }

    /// <summary>
    /// 이 파트를 끈다. (화면이 닫히거나 다른 파트로 넘어갈 때)
    /// </summary>
    public void Exit()
    {
        OnExit();
        gameObject.SetActive(false);
    }

    /// <summary>
    /// 제목 글자. 구역이 동료·총기 중 어느 쪽인지에 따라 다를 수 있다. (예: "동료 편성", "총기 강화")
    /// </summary>
    public abstract string GetTitle(bool isGunMode);

    /// <summary>
    /// 이 파트 내용(목록 카드, 왼쪽 상세, 아래 줄)을 다시 그린다. Screen이 제목을 그린 뒤 부른다.
    /// </summary>
    public abstract void Refresh();

    /// <summary>
    /// 이 파트가 켜졌을 때 처음 선택할 UI
    /// </summary>
    public abstract GameObject GetFirstSelected();

    /// <summary>
    /// 다른 파트로 넘어가거나 화면을 닫기 전에 불린다. 괜찮으면 leave를 실행한다. (기본: 바로 실행)
    /// </summary>
    /// <param name="leave">떠나도 될 때 실행할 함수</param>
    public virtual void RequestLeave(Action leave)
    {
        leave();
    }

    /// <summary>
    /// 뒤로가기를 파트가 먼저 받는다. 파트 안에서 처리했으면 true (편성: 자리 바꾸기 취소, 스킬 편성에서 돌아가기)
    /// false면 Screen이 화면을 닫는다. (기본: false)
    /// </summary>
    public virtual bool HandleBack()
    {
        return false;
    }

    /// <summary>
    /// Screen의 구역 이동, 다음 탭을 막을지. true면 버튼을 숨기고 단축키를 무시한다. (편성: 스킬 편성 중)
    /// </summary>
    public virtual bool LocksSwitch => false;

    /// <summary>
    /// 구역이 바뀌었을 때. 같은 파트를 다른 구역에서 다시 켜기 전에 부른다. (파트마다 지울 문구 등)
    /// </summary>
    public virtual void OnZoneChanged()
    {
    }

    protected virtual void OnSetup()
    {
    }

    protected virtual void OnEnter()
    {
    }

    protected virtual void OnExit()
    {
    }

    /// <summary>
    /// 총기 두 개의 스탯을 비교하는 줄 5개를 채운다. (공격력, 연사 배율, 관통력, 치명타 확률, 치명타 배율 순)
    /// </summary>
    /// <param name="rows">채울 목록 (비우고 다시 채움)</param>
    /// <param name="current">왼쪽 총기. 비어 있으면 "-"</param>
    /// <param name="candidate">오른쪽 총기. 비어 있으면 "-"</param>
    protected static void FillGunCompareRows(List<CStatRow> rows, GunListItem current, GunListItem candidate)
    {
        bool hasCurrent = current.Data != null;
        bool hasCandidate = candidate.Data != null;
        StatBlock left = hasCurrent ? current.Stat : new StatBlock();
        StatBlock right = hasCandidate ? candidate.Stat : new StatBlock();

        // 한쪽이라도 총기가 없으면 비교하지 않음 (차이 0)
        bool canCompare = hasCurrent && hasCandidate;

        rows.Clear();
        rows.Add(new CStatRow(CStatText.AttackLabel, hasCurrent ? CStatText.Attack(left) : NoValueText, hasCandidate ? CStatText.Attack(right) : NoValueText, canCompare ? right.attack - left.attack : 0f));
        rows.Add(new CStatRow(CStatText.FireRateLabel, hasCurrent ? CStatText.FireRate(left) : NoValueText, hasCandidate ? CStatText.FireRate(right) : NoValueText, canCompare ? right.attackSpeed - left.attackSpeed : 0f));
        rows.Add(new CStatRow(CStatText.PenetrationLabel, hasCurrent ? CStatText.Penetration(left) : NoValueText, hasCandidate ? CStatText.Penetration(right) : NoValueText, canCompare ? right.penetration - left.penetration : 0f));
        rows.Add(new CStatRow(CStatText.CritChanceLabel, hasCurrent ? CStatText.CritChance(left) : NoValueText, hasCandidate ? CStatText.CritChance(right) : NoValueText, canCompare ? right.critChance - left.critChance : 0f));
        rows.Add(new CStatRow(CStatText.CritDamageLabel, hasCurrent ? CStatText.CritDamage(left) : NoValueText, hasCandidate ? CStatText.CritDamage(right) : NoValueText, canCompare ? right.critDamage - left.critDamage : 0f));
    }
}
