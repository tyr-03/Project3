using System;
using System.Collections.Generic;

public enum EquipmentSortType
{
    Default,    // 장착 중 > 등급 > 레벨 > 총기 종류
    Grade,
    Level,
    GunType
}

public enum EquipmentAddResult
{
    New,
    Duplicate,
    Invalid
}

/// <summary>
/// [EQ-01] 보유 장비 목록 (저장 대상)
/// UI와 무관한 데이터/정렬/필터 로직만 담당 (CCompanionInventory와 같은 구조)
/// </summary>
[Serializable]
public class CEquipmentInventory
{
    #region 필드
    public List<OwnedEquipment> owned = new List<OwnedEquipment>();
    #endregion

    #region 이벤트
    /// <summary>
    /// 보유 목록이 바뀔 때 호출 (장비 획득 등). UI 갱신과 저장 요청에 사용
    /// </summary>
    public event Action OnChanged;
    #endregion

    #region 커스텀 (public)
    public bool Has(string id) => Get(id) != null;

    public OwnedEquipment Get(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return null;
        }

        foreach (var o in owned)
        {
            if (o.equipmentId == id)
            {
                return o;
            }
        }

        return null;
    }

    /// <summary>
    /// 장비 획득 처리. 이미 보유 중이면 Duplicate를 반환
    /// 중복시 강화 조각 변환은 가챠/재화 파트에서 이 결과를 보고 처리
    /// </summary>
    public EquipmentAddResult Add(CEquipmentData data)
    {
        if (data == null || string.IsNullOrEmpty(data.Id))
        {
            return EquipmentAddResult.Invalid;
        }

        if (Has(data.Id))
        {
            return EquipmentAddResult.Duplicate;
        }

        owned.Add(new OwnedEquipment(data));
        OnChanged?.Invoke();

        return EquipmentAddResult.New;
    }

    /// <summary>
    /// 불러오기 등으로 보유 목록이 외부에서 바뀌었을 때 UI 갱신을 알린다.
    /// </summary>
    public void NotifyChanged()
    {
        OnChanged?.Invoke();
    }

    /// <summary>
    /// 보유 장비 목록 (정렬 / 필터 적용)
    /// </summary>
    /// <param name="sort">정렬 기준</param>
    /// <param name="category">장비 분류 필터 (현재는 Gun만 존재)</param>
    /// <param name="gunType">총기 종류 필터 (null이면 전체)</param>
    /// <param name="equippedId">장착 중인 장비 ID (Default 정렬에서 맨 앞으로)</param>
    public List<OwnedEquipment> GetList(EquipmentSortType sort, EquipCategory? category = null, GunType? gunType = null, string equippedId = null)
    {
        var db = CGameDatabase.Instance;
        var list = new List<OwnedEquipment>();

        if (db == null)
        {
            return list;
        }

        foreach (var o in owned)
        {
            var data = db.GetEquipment(o.equipmentId);

            // 데이터가 사라진 장비는 제외
            if (data == null)
            {
                continue;
            }

            if (category.HasValue && data.category != category.Value)
            {
                continue;
            }

            if (gunType.HasValue && (data.category != EquipCategory.Gun || data.gunType != gunType.Value))
            {
                continue;
            }

            list.Add(o);
        }

        list.Sort((a, b) => Compare(a, b, sort, db, equippedId));

        return list;
    }
    #endregion

    #region 커스텀 (private)
    private static int Compare(OwnedEquipment a, OwnedEquipment b, EquipmentSortType sort, CGameDatabase db, string equippedId)
    {
        var dataA = db.GetEquipment(a.equipmentId);
        var dataB = db.GetEquipment(b.equipmentId);
        int gradeA = (int)dataA.grade;
        int gradeB = (int)dataB.grade;
        int result = 0;

        switch (sort)
        {
            case EquipmentSortType.Grade:
                result = gradeB.CompareTo(gradeA);
                if (result == 0)
                {
                    result = b.Level.CompareTo(a.Level);
                }
                break;

            case EquipmentSortType.Level:
                result = b.Level.CompareTo(a.Level);
                if (result == 0)
                {
                    result = gradeB.CompareTo(gradeA);
                }
                break;

            case EquipmentSortType.GunType:
                result = ((int)dataA.gunType).CompareTo((int)dataB.gunType);
                if (result == 0)
                {
                    result = gradeB.CompareTo(gradeA);
                }
                break;

            default:
                bool eqA = !string.IsNullOrEmpty(equippedId) && a.equipmentId == equippedId;
                bool eqB = !string.IsNullOrEmpty(equippedId) && b.equipmentId == equippedId;
                result = eqB.CompareTo(eqA);   // 장착 중인 장비가 먼저

                if (result == 0)
                {
                    result = gradeB.CompareTo(gradeA);
                }

                if (result == 0)
                {
                    result = b.Level.CompareTo(a.Level);
                }

                if (result == 0)
                {
                    result = ((int)dataA.gunType).CompareTo((int)dataB.gunType);
                }
                break;
        }

        // 값이 모두 같으면 ID 순으로 고정하여 목록이 흔들리지 않게 함.
        return result != 0 ? result : string.CompareOrdinal(a.equipmentId, b.equipmentId);
    }
    #endregion
}
