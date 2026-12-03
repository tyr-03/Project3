using System.Collections.Generic;
using UnityEngine;

public enum PartyEditResult
{
    Success,
    Locked,     // 전투 중 변경 불가
    NotOwned,   // 보유하지 않은 동료
    InvalidSlot
}

/// <summary>
/// [PT-02, PT-03] 보유 동료 목록과 파티 편성을 들고 있는 매니저
/// 저장/불러오기(PT-04)는 저장 파트와 연동하며, 지금은 메모리에서만 유지
/// </summary>
public class CPartyManager : MonoBehaviour
{
    #region 싱글톤
    public static CPartyManager Instance { get; private set; }
    #endregion

    #region 프로퍼티
    public CCompanionInventory Inventory { get; private set; } = new CCompanionInventory();
    public CPartyData Party { get; private set; } = new CPartyData();

    /// <summary>
    /// 전투 중에는 true, 전투 매니저가 SetLocked로 설정
    /// </summary>
    public bool IsLocked { get; private set; }
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }
    #endregion

    #region 커스텀 (public)
    public void SetLocked(bool locked)
    {
        IsLocked = locked;
    }

    public PartyEditResult Equip(int slotIndex, string companionId)
    {
        if (IsLocked)
        {
            return PartyEditResult.Locked;
        }

        if (!Party.IsValidSlot(slotIndex))
        {
            return PartyEditResult.InvalidSlot;
        }

        if (!Inventory.Has(companionId))
        {
            return PartyEditResult.NotOwned;
        }

        Party.Equip(slotIndex, companionId);
        return PartyEditResult.Success;
    }

    public PartyEditResult Unequip(int slotIndex)
    {
        if (IsLocked)
        {
            return PartyEditResult.Locked;
        }

        if (!Party.IsValidSlot(slotIndex))
        {
            return PartyEditResult.InvalidSlot;
        }

        Party.Unequip(slotIndex);
        return PartyEditResult.Success;
    }

    public PartyEditResult MoveSlot(int a, int b)
    {
        if (IsLocked)
        {
            return PartyEditResult.Locked;
        }

        if (!Party.IsValidSlot(a) || !Party.IsValidSlot(b))
        {
            return PartyEditResult.InvalidSlot;
        }

        Party.MoveSlot(a, b);
        return PartyEditResult.Success;
    }

    /// <summary>
    /// 슬롯 순서대로 동료 데이터를 반환 (빈 슬롯은 null)
    /// 전투 하단 스킬 슬롯 연동 (SK-01)에서 사용
    /// </summary>
    /// <returns></returns>
    public List<CCompanionData> GetPartyData()
    {
        var list = new List<CCompanionData>();

        for (int i = 0; i <CPartyData.SlotCount; i++)
        {
            string id = Party.GetSlot(i);
            list.Add(string.IsNullOrEmpty(id) ? null : CGameDatabase.Instance.GetCompanion(id));
        }

        return list;
    }
    #endregion

    #region 커스텀 (private)
    [ContextMenu("Test/Add All Companions")]
    private void TestAddAllCompanions()
    {
        if (CGameDatabase.Instance == null)
        {
            Debug.LogWarning("[PartyManager] 플레이 모드에서 실행: CGameDatabase 필요");
            return;
        }

        foreach (var c in CGameDatabase.Instance.AllCompanions)
        {
            Inventory.Add(c);
        }

        Debug.Log($"[PartyManager] 테스트: 보유 동료 {Inventory.owned.Count}명");
    }
    #endregion
}
