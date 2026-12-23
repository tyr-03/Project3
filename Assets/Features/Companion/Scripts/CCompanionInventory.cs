using System;
using System.Collections.Generic;

public enum CompanionSortType
{
    Default, 
    Level, 
    Grade
}

public enum CompanionAddResult
{
    New,
    Duplicate,
    Invalid
}

/// <summary>
/// [PT-01] 보유 동료 목록 (저장 대상)
/// UI와 무관한 데이터/정렬/필터 로직만 담당
/// </summary>
[Serializable]
public class CCompanionInventory
{
    #region 필드
    public List<OwnedCompanion> owned = new List<OwnedCompanion>();
    #endregion

    #region 내부 변수
    // 튜토리얼 존 전용 동료. Get / Has로만 조회되고 owned(보유 목록, 저장)에는 들어가지 않음
    private OwnedCompanion _tutorialCompanion;
    #endregion

    #region 이벤트
    /// <summary>
    /// 보유 목록이 바뀔 때 호출 (동료 획득 등). UI 갱신과 저장 요청에 사용
    /// </summary>
    public event Action OnChanged;
    #endregion

    #region 커스텀 (public)
    public bool Has(string id) => Get(id) != null;

    public OwnedCompanion Get(string id)
    {
        if (_tutorialCompanion != null && _tutorialCompanion.companionId == id)
        {
            return _tutorialCompanion;
        }

        foreach (var o in owned)
        {
            if (o.companionId == id)
            {
                return o;
            }
        }

        return null;
    }

    /// <summary>
    /// 튜토리얼 존 전용 동료 설정 (null이면 해제). CPartyManager.BeginTutorial / EndTutorial이 호출
    /// </summary>
    public void SetTutorialCompanion(OwnedCompanion companion)
    {
        _tutorialCompanion = companion;
    }

    /// <summary>
    /// 동료 획득 처리. 이미 보유 중이면 Duplicate를 반환
    /// 중복시 강화 조각 변환은 가챠/재화 파트에서 이 결과를 보고 처리
    /// </summary>
    /// <param name="data"></param>
    /// <returns></returns>
    public CompanionAddResult Add(CCompanionData data)
    {
        if (data == null || string.IsNullOrEmpty(data.Id))
        {
            return CompanionAddResult.Invalid;
        }

        if (Has(data.Id))
        {
            return CompanionAddResult.Duplicate;
        }

        owned.Add(new OwnedCompanion(data));
        OnChanged?.Invoke();

        return CompanionAddResult.New;
    }

    /// <summary>
    /// 불러오기 등으로 보유 목록이 외부에서 바뀌었을 때 UI 갱신을 알린다. (PT-04)
    /// </summary>
    public void NotifyChanged()
    {
        OnChanged?.Invoke();
    }

    public List<OwnedCompanion> GetList(CompanionSortType sort, CompanionType? filterType = null, HashSet<string> partyIds = null)
    {
        var db = CGameDatabase.Instance;
        var list = new List<OwnedCompanion>();

        foreach (var o in owned)
        {
            var data = db.GetCompanion(o.companionId);

            // 데이터가 사라진 동료는 제외
            if (data == null)
            {
                continue;
            }

            if (filterType.HasValue && data.type != filterType.Value)
            {
                continue;
            }

            list.Add(o);
        }

        list.Sort((a, b) => Compare(a, b, sort, db, partyIds));

        return list;
    }
    #endregion

    #region 커스텀 (private)
    private static int Compare(OwnedCompanion a, OwnedCompanion b, CompanionSortType sort, CGameDatabase db, HashSet<string> partyIds)
    {
        int result = 0;
        int gradeA = (int)db.GetCompanion(a.companionId).grade;
        int gradeB = (int)db.GetCompanion(b.companionId).grade;

        switch (sort)
        {
            case CompanionSortType.Level:
                result = b.Level.CompareTo(a.Level);
                if (result == 0)
                {
                    result = gradeB.CompareTo(gradeA);
                }
                break;

            case CompanionSortType.Grade:
                result = gradeB.CompareTo(gradeA);
                if (result == 0)
                {
                    result = b.Level.CompareTo(a.Level);
                }
                break;

            default:
                bool inA = partyIds != null && partyIds.Contains(a.companionId);
                bool inB = partyIds != null && partyIds.Contains(b.companionId);
                result = inB.CompareTo(inA);   // 편성된 동료가 먼저

                if (result == 0)
                {
                    result = gradeB.CompareTo(gradeA);
                }

                if (result == 0)
                {
                    result = b.Level.CompareTo(a.Level);
                }
                break;
        }

        // 값이 모두 같으면 ID 순으로 고정하여 목록이 흔들리지 않게 함.
        return result != 0 ? result : string.CompareOrdinal(a.companionId, b.companionId);
    }

    #endregion

}
