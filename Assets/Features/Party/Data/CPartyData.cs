using System;
using System.Collections.Generic;

/// <summary>
/// [PT-02, PT-03] 파티 편성 데이터 (저장 대상)
/// 슬롯 3칸에 동료 ID를 보관한다. 한 동료는 한 슬롯에만 들어갈 수 있다.
/// </summary>
[Serializable]
public class CPartyData
{
    #region 상수
    public const int SlotCount = 4;
    #endregion

    #region 필드
    public string[] slotIds = new string[SlotCount];
    #endregion

    #region 이벤트
    /// <summary>
    /// 편성이 바뀔 때마다 호출. UI 갱신과 저장 요청(PT-04)에 사용
    /// </summary>
    public event Action OnChanged;
    #endregion

    #region 커스텀 (public) - 조회
    public bool IsValidSlot(int index) => index >= 0 && index < SlotCount;

    public string GetSlot(int index) => IsValidSlot(index) ? slotIds[index] : null;

    public int FindSlot(string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return -1;
        }

        for (int i = 0; i < SlotCount; i++)
        {
            if (slotIds[i] == id)
            {
                return i;
            }
        }

        return -1;
    }

    public bool IsInParty(string id) => FindSlot(id) >= 0;

    public HashSet<string> GetPartyIds()
    {
        var set = new HashSet<string>();

        foreach (var id in slotIds)
        {
            if (!string.IsNullOrEmpty(id))
            {
                set.Add(id);
            }
        }

        return set;
    }
    #endregion

    #region 커스텀 (public) - 변경
    /// <summary>
    /// 합류 / 교체. 대상 슬롯이 비어 있으면 합류, 차 있으면 기존 동료는 해제된다.
    /// 이미 다른 슬롯에 있는 동료를 넣으면 두 슬롯의 동료가 서로 바뀐다.
    /// </summary>
    public bool Equip(int slotIndex, string id)
    {
        if (!IsValidSlot(slotIndex) || string.IsNullOrEmpty(id))
        {
            return false;
        }

        int from = FindSlot(id);

        if (from == slotIndex)
        {
            return true;   // 이미 그 슬롯에 있음 (변경 없음)
        }

        if (from >= 0)
        {
            // 다른 슬롯에 있던 동료: 두 슬롯 교환
            slotIds[from] = slotIds[slotIndex];
            slotIds[slotIndex] = id;
        }
        else
        {
            slotIds[slotIndex] = id;
        }

        OnChanged?.Invoke();
        return true;
    }

    public bool Unequip(int slotIndex)
    {
        if (!IsValidSlot(slotIndex) || string.IsNullOrEmpty(slotIds[slotIndex]))
        {
            return false;
        }

        slotIds[slotIndex] = null;
        OnChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// 순서 변경: 두 슬롯의 내용을 서로 바꾼다. (전투 하단 스킬 슬롯 순서도 이 순서를 따른다)
    /// </summary>
    public bool MoveSlot(int a, int b)
    {
        if (!IsValidSlot(a) || !IsValidSlot(b) || a == b)
        {
            return false;
        }

        (slotIds[a], slotIds[b]) = (slotIds[b], slotIds[a]);
        OnChanged?.Invoke();
        return true;
    }

    /// <summary>
    /// 불러오기 등으로 편성이 외부에서 바뀌었을 때 UI 갱신을 알린다. (PT-04)
    /// </summary>
    public void NotifyChanged()
    {
        OnChanged?.Invoke();
    }

    /// <summary>
    /// 불러오기 직후 호출: 슬롯 수를 맞추고, 보유하지 않은 동료 ID는 비운다. (PT-04)
    /// </summary>
    public void Sanitize(CCompanionInventory inventory)
    {
        if (slotIds == null || slotIds.Length != SlotCount)
        {
            var fixedSlots = new string[SlotCount];

            if (slotIds != null)
            {
                Array.Copy(slotIds, fixedSlots, Math.Min(slotIds.Length, SlotCount));
            }

            slotIds = fixedSlots;
        }

        for (int i = 0; i < SlotCount; i++)
        {
            if (!string.IsNullOrEmpty(slotIds[i]) && !inventory.Has(slotIds[i]))
            {
                slotIds[i] = null;
            }
        }
    }
    #endregion
}