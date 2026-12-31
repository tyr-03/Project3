using System;
using UnityEngine;

/// <summary>
/// 캠프 연구실, 무기고 공통 화면(CCampManageScreen) 안에서 탭마다 갈아 끼우는 파트의 부모 클래스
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

    // 위쪽 탭 묶음에 보일 이름 ("알파", "편성", "강화")
    public abstract string PartName { get; }

    // Screen의 오른쪽 보유 목록을 쓰는지 (기본: 씀)
    public virtual bool UsesList => true;

    // Screen의 왼쪽 상세(그림, 그래프, 이름)를 쓰는지 (기본: 씀)
    public virtual bool UsesDetail => true;
    #endregion

    /// <summary>
    /// Screen이 Awake에서 한 번 부른다. 꺼진 채로 시작하고, OnSetup에서 버튼 연결 등을 한다.
    /// </summary>
    public void Setup(CCampManageScreen screen)
    {
        Screen = screen;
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
    /// 이 파트 내용(목록 카드, 왼쪽 상세, 아래 줄)을 다시 그린다. Screen이 위쪽 탭을 그린 뒤 부른다.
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
}
