using System;
using System.Collections.Generic;
using UnityEngine;

public enum PartyEditResult
{
    Success,
    Locked,     // 전투 중 변경 불가
    NotOwned,   // 보유하지 않은 동료
    InvalidSlot
}

public enum SkillSelectResult
{
    Success,
    Locked,             // 전투 중 변경 불가
    NotOwned,           // 보유하지 않은 동료
    NoSelectableSkill,  // 스킬이 없거나 상시 효과 동료 (오퍼레이터)
    InvalidStar         // 아직 해금되지 않았거나 패시브인 성급
}

/// <summary>
/// [PT-02, PT-03] 보유 동료 목록과 파티 편성을 들고 있는 매니저
/// 저장/불러오기(PT-04)는 CreateSaveData / ApplyData / OnSaveRequested로 저장 파트와 연동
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

    #region 이벤트
    /// <summary>
    /// 보유 목록이나 편성이 바뀌어 저장이 필요할 때 호출 (PT-04)
    /// 저장 파트에서 구독해 CreateSaveData()로 받은 값을 저장하면 된다.
    /// </summary>
    public event Action OnSaveRequested;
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

        Party.OnChanged += RequestSave;
        Inventory.OnChanged += RequestSave;
    }

    private void OnDestroy()
    {
        if (Instance != this)
        {
            return;
        }

        Party.OnChanged -= RequestSave;
        Inventory.OnChanged -= RequestSave;
        Instance = null;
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
    /// [캠프] 동료의 사용할 스킬 성급(★1~★5)을 고른다. 0을 넘기면 선택 해제 (가장 높은 해금 성급 사용)
    /// 잠긴 성급 / 패시브 성급 / 상시 효과 동료(오퍼레이터)는 고를 수 없다. 변경되면 저장 요청과 스킬 슬롯 갱신이 함께 일어난다.
    /// </summary>
    public SkillSelectResult SelectSkill(string companionId, int star)
    {
        if (IsLocked)
        {
            return SkillSelectResult.Locked;
        }

        OwnedCompanion owned = Inventory.Get(companionId);

        if (owned == null)
        {
            return SkillSelectResult.NotOwned;
        }

        CCompanionData data = CGameDatabase.Instance != null ? CGameDatabase.Instance.GetCompanion(companionId) : null;
        CSkillData skill = data != null ? data.skill : null;

        if (skill == null || skill.isPassive)
        {
            return SkillSelectResult.NoSelectableSkill;
        }

        if (star != 0 && !skill.IsSelectableStar(star, owned.Star))
        {
            return SkillSelectResult.InvalidStar;
        }

        if (owned.selectedSkillStar != star)
        {
            owned.selectedSkillStar = star;
            Inventory.NotifyChanged();
        }

        return SkillSelectResult.Success;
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

    #region 커스텀 (public) - 저장/불러오기 (PT-04)
    /// <summary>
    /// 현재 보유 목록과 편성을 저장용 데이터로 복사해서 반환
    /// </summary>
    public CPartySaveData CreateSaveData()
    {
        return new CPartySaveData
        {
            owned = new List<OwnedCompanion>(Inventory.owned),
            slotIds = (string[])Party.slotIds.Clone()
        };
    }

    /// <summary>
    /// 불러온 데이터를 보유 목록과 편성에 반영하고, Sanitize로 슬롯을 정리한 뒤 UI 갱신을 알린다.
    /// (저장 파트의 ISaveData&lt;T&gt;.ApplyData와 같은 형태)
    /// </summary>
    public void ApplyData(CPartySaveData data)
    {
        if (data == null)
        {
            return;
        }

        var loadedOwned = data.owned != null ? new List<OwnedCompanion>(data.owned) : new List<OwnedCompanion>();
        Inventory.owned.Clear();

        foreach (var o in loadedOwned)
        {
            // 중복이나 ID가 없는 항목은 버린다
            if (o != null && !string.IsNullOrEmpty(o.companionId) && !Inventory.Has(o.companionId))
            {
                Inventory.owned.Add(o);
            }
        }

        Party.slotIds = data.slotIds != null ? (string[])data.slotIds.Clone() : new string[CPartyData.SlotCount];
        Party.Sanitize(Inventory);

        // 불러오기 중에는 저장 요청을 보내지 않는다
        Party.OnChanged -= RequestSave;
        Inventory.OnChanged -= RequestSave;

        Inventory.NotifyChanged();
        Party.NotifyChanged();

        Party.OnChanged += RequestSave;
        Inventory.OnChanged += RequestSave;
    }
    #endregion

    #region 커스텀 (private)
    private void RequestSave()
    {
        OnSaveRequested?.Invoke();
    }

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
