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

    /// <summary>
    /// 튜토리얼 존(0층)에서 전용 동료만 편성된 상태인지. 이 동안 편성은 바꿀 수 없고, 유저의 원래 편성은 따로 보관 / 저장된다.
    /// </summary>
    public bool IsTutorial => _userSlotIds != null;
    #endregion

    #region 내부 변수
    private string[] _userSlotIds;  // 튜토리얼 존 동안 보관하는 유저의 원래 편성 (평소에는 null)

    private readonly Dictionary<string, ETargetPriority> _targetPriorities = new Dictionary<string, ETargetPriority>();
    #endregion

    #region 이벤트
    /// <summary>
    /// 보유 목록이나 편성이 바뀌어 저장이 필요할 때 호출 (PT-04)
    /// 저장 파트에서 구독해 CreateSaveData()로 받은 값을 저장하면 된다.
    /// </summary>
    public event Action OnSaveRequested;

    /// <summary>
    /// 동료의 대상 우선순위가 바뀔 때 (동료 ID, 새 값). 캠프 대상 설정 팝업 / 전투 동료 사격에서 사용
    /// </summary>
    public event Action<string, ETargetPriority> OnTargetPriorityChanged;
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
        if (IsLocked || IsTutorial)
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
        if (IsLocked || IsTutorial)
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
        if (IsLocked || IsTutorial)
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

    #region 커스텀 (public) - 튜토리얼 존
    /// <summary>
    /// 튜토리얼 존 시작: 파티를 전용 동료 1명으로 바꾼다. 유저의 편성은 보관했다가 EndTutorial에서 되돌리며, 저장 데이터에는 영향이 없다.
    /// </summary>
    public void BeginTutorial(CCompanionData companion)
    {
        if (IsTutorial || companion == null)
        {
            return;
        }

        _userSlotIds = Party.slotIds;
        Party.slotIds = new string[CPartyData.SlotCount];
        Party.slotIds[0] = companion.Id;
        Inventory.SetTutorialCompanion(new OwnedCompanion(companion));

        NotifyPartyWithoutSave();
    }

    /// <summary>
    /// 튜토리얼 존 종료: 유저의 원래 편성으로 되돌린다. notify가 false면 변경 알림을 보내지 않는다. (씬을 떠날 때)
    /// </summary>
    public void EndTutorial(bool notify = true)
    {
        if (!IsTutorial)
        {
            return;
        }

        Party.slotIds = _userSlotIds;
        _userSlotIds = null;
        Inventory.SetTutorialCompanion(null);

        if (notify)
        {
            NotifyPartyWithoutSave();
        }
    }
    #endregion

    #region 커스텀 (public) - 대상 우선순위
    /// <summary>
    /// 동료가 먼저 노릴 적 (동료 ID 기준이라 슬롯을 옮겨도 따라간다). 정하지 않았으면 가까운 적
    /// 저장: CreateSaveData / ApplyData의 targetPriorities에 포함된다.
    /// </summary>
    public ETargetPriority GetTargetPriority(string companionId)
    {
        if (string.IsNullOrEmpty(companionId))
        {
            return ETargetPriority.Close;
        }

        ETargetPriority priority;
        return _targetPriorities.TryGetValue(companionId, out priority) ? priority : ETargetPriority.Close;
    }

    /// <summary>
    /// 동료의 대상 우선순위를 바꾼다. 전투 중에도 바꿀 수 있다. (편성 잠금과 무관)
    /// </summary>
    public bool SetTargetPriority(string companionId, ETargetPriority priority)
    {
        if (!Inventory.Has(companionId))
        {
            return false;
        }

        if (GetTargetPriority(companionId) == priority)
        {
            return true;
        }

        _targetPriorities[companionId] = priority;
        OnTargetPriorityChanged?.Invoke(companionId, priority);
        RequestSave();
        return true;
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
            slotIds = (string[])(IsTutorial ? _userSlotIds : Party.slotIds).Clone(),
            targetPriorities = CreateTargetPrioritySaveData()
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

        string[] tutorialSlotIds = IsTutorial ? Party.slotIds : null;
        Party.slotIds = data.slotIds != null ? (string[])data.slotIds.Clone() : new string[CPartyData.SlotCount];
        Party.Sanitize(Inventory);

        // 튜토리얼 존 진행 중에 불러오면 전용 편성은 유지하고, 불러온 편성은 끝난 뒤 되돌릴 값으로 보관
        if (tutorialSlotIds != null)
        {
            _userSlotIds = Party.slotIds;
            Party.slotIds = tutorialSlotIds;
        }

        ApplyTargetPrioritySaveData(data.targetPriorities);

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

    /// <summary>
    /// 편성 변경을 알리되 저장 요청은 보내지 않는다. (튜토리얼 존 전환용)
    /// </summary>
    private void NotifyPartyWithoutSave()
    {
        Party.OnChanged -= RequestSave;
        Party.NotifyChanged();
        Party.OnChanged += RequestSave;
    }

    /// <summary>
    /// 대상 우선순위를 저장용 목록으로 복사한다. (기본값인 가까운 적은 저장하지 않음)
    /// </summary>
    private List<TargetPrioritySaveData> CreateTargetPrioritySaveData()
    {
        List<TargetPrioritySaveData> list = new List<TargetPrioritySaveData>();

        foreach (KeyValuePair<string, ETargetPriority> pair in _targetPriorities)
        {
            // 튜토리얼 존 전용 동료는 보유 목록에 없으므로 저장하지 않음
            if (pair.Value == ETargetPriority.Close || !Inventory.owned.Exists(o => o.companionId == pair.Key))
            {
                continue;
            }

            list.Add(new TargetPrioritySaveData { companionId = pair.Key, priority = pair.Value });
        }

        return list;
    }

    /// <summary>
    /// 불러온 대상 우선순위를 반영한다. 보유하지 않은 동료 항목은 버린다.
    /// </summary>
    private void ApplyTargetPrioritySaveData(List<TargetPrioritySaveData> list)
    {
        _targetPriorities.Clear();

        if (list != null)
        {
            foreach (TargetPrioritySaveData item in list)
            {
                if (item != null && Inventory.Has(item.companionId))
                {
                    _targetPriorities[item.companionId] = item.priority;
                }
            }
        }

        // 이벤트 안에서 값을 바꿔도 안전하도록 복사본으로 알림
        List<KeyValuePair<string, ETargetPriority>> loaded = new List<KeyValuePair<string, ETargetPriority>>(_targetPriorities);

        foreach (KeyValuePair<string, ETargetPriority> pair in loaded)
        {
            OnTargetPriorityChanged?.Invoke(pair.Key, pair.Value);
        }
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
