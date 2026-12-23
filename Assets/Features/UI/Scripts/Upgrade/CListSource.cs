using System;
using System.Collections.Generic;
using UnityEngine;

#region 상세 설명
/*
[보유 목록을 화면에 주는 제공자]
편성·강화·알파 장비 화면은 모두 오른쪽 보유 목록(CUpgradeListPanel)을 쓴다. 목록에 필요한 것(카드 목록, 정렬, 바뀜 알림)만 이 부모에 모았다.
- 목록만 쓰는 화면(편성, 알파 장비)은 이 타입만 알면 된다.
- 강화까지 하는 화면은 이 부모를 상속한 CUpgradeSource를 쓴다. (강화 사유, 강화 실행, 미리보기)
- 매니저가 씬에 늦게 생길 수 있어, 바뀜 알림은 켜질 때가 아니라 화면이 보여 줄 때 StartWatching으로 켠다.
*/
#endregion
/// <summary>
/// 보유 목록(동료·총기 등)을 정렬해서 주고, 바뀌면 알리는 제공자의 부모 클래스
/// 사용 방법
///  - 직접 붙이지 않는다. 강화까지 하는 제공자는 CUpgradeSource를 상속한다.
///  - 화면은 보여 주는 동안 StartWatching / StopWatching으로 바뀜 알림을 켜고 끈다. GetList / Get으로 그린다. 바깥에서 값이 바뀌면 OnChanged로 알린다.
/// </summary>
public abstract class CListSource : MonoBehaviour
{
    #region 이벤트
    // 강화 성공, 보유 목록 변경 등으로 다시 그려야 할 때
    public event Action OnChanged;
    #endregion

    #region 프로퍼티 - 화면 문구
    public abstract string ListTitle { get; }       // 예: 보유 동료
    public abstract string KindSortLabel { get; }   // 종류 정렬 이름 (속성 / 총기 종류)
    public abstract string EmptyText { get; }       // 목록이 비었을 때 안내
    #endregion

    #region 프로퍼티 - 정렬 항목 / 종류 필터
    private EUpgradeSort[] _defaultSortOptions =
    {
        EUpgradeSort.Acquired, EUpgradeSort.Level, EUpgradeSort.Grade, EUpgradeSort.Kind
    };

    /// <summary>
    /// 정렬 펼침 목록에 보일 항목 순서. 제공자마다 바꿀 수 있다. (기본: 획득순 / 레벨 / 등급 / 종류)
    /// </summary>
    public virtual EUpgradeSort[] SortOptions => _defaultSortOptions;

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
    /// 바뀜 알림(OnChanged)을 보내기 시작한다. 화면이 이 제공자를 보여 줄 때 부른다.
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
