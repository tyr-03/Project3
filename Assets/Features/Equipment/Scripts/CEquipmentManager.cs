using System;
using System.Collections.Generic;
using UnityEngine;

public enum EquipmentEquipResult
{
    Success,
    Locked,     // 전투 중 변경 불가
    NotOwned,   // 보유하지 않은 장비
    NotGun,     // 데이터가 없거나 총기가 아님
    InUseByPlayer,      // [CP-05] 주인공이 장착 중인 총기는 동료에게 줄 수 없음 (주인공은 항상 총기 1개 필요)
    CompanionNotOwned,  // [CP-05] 보유하지 않은 동료
}

/// <summary>
/// 총기 목록 1칸의 표시용 정보 (UI는 이 값만 보면 된다)
/// </summary>
public struct GunListItem
{
    public OwnedEquipment Owned;
    public CEquipmentData Data;
    public StatBlock Stat;      // 레벨 / 성급이 반영된 최종 스탯
    public bool IsEquipped;
    public string EquippedCompanionId;  // [CP-05] 이 총기를 장착한 동료 ID (없으면 null)

    public bool IsEquippedByCompanion => !string.IsNullOrEmpty(EquippedCompanionId);
    public string Id => Owned != null ? Owned.equipmentId : null;
    public int Level => Owned != null ? Owned.Level : 0;
    public int Star => Owned != null ? Owned.Star : 0;
}

/// <summary>
/// [EQ-01] 보유 총기 목록과 장착 총기를 들고 있는 매니저 (UI 없음)
/// 총기 목록 / 장착 UI는 이 매니저만 보면 된다.
/// 연동 방법
///  - 목록 표시: GetGunList(정렬, 총기 종류 필터) → GunListItem (아이콘 Data.icon, 이름 Data.displayName, 최종 스탯 Stat, 장착 여부 IsEquipped)
///  - 장착 버튼: Equip(id) → 결과(EquipmentEquipResult)로 실패 연출 가능
///  - 갱신 이벤트: Inventory.OnChanged(목록 변경), OnEquippedGunChanged(장착 변경, 전투 파트는 여기서 gunType / firePattern 확인)
///  - 주인공 스탯: BindPlayerStat(CPlayerStat)로 연결하면 장착 / 강화 시 CPlayerStat.SetWeaponStat을 자동 호출
///  - 저장/불러오기: CreateSaveData / ApplyData / OnSaveRequested (CPartyManager와 같은 방식)
///  - 신규 유저: 불러온 데이터가 없거나 보유 총기가 0개면 튜토리얼 권총(CEquipmentData.isTutorial)을 지급하고,
///    장착 총기가 없으면 자동 장착한다. (주인공은 항상 총기 1개 필요)
/// [CP-05] 동료 총기 슬롯 (동료 1명당 총기 1개)
///  - 장착 / 해제: EquipToCompanion(동료 ID, 총기 ID) / UnequipCompanion(동료 ID)
///  - 조회: GetCompanionGunId / GetCompanionGunData / GetCompanionGunStat, 목록에서는 GunListItem.EquippedCompanionId
///  - 총기 1개는 한 명만 장착: 다른 동료가 쓰던 총기는 옮겨오고, 주인공이 쓰는 총기는 InUseByPlayer로 거절
///    주인공이 동료의 총기를 Equip하면 그 동료는 총기 없음이 된다.
///  - 갱신 이벤트: OnCompanionGunChanged(동료 ID, 총기 데이터 또는 null)
/// </summary>
public class CEquipmentManager : MonoBehaviour
{
    #region 싱글톤
    public static CEquipmentManager Instance { get; private set; }
    #endregion

    #region 인스펙터
    [Tooltip("장착 총기 스탯을 반영할 주인공 스탯 (비워두면 BindPlayerStat으로 나중에 연결)")]
    [SerializeField] private CPlayerStat _playerStat;

    [Tooltip("장착 중인 총기가 없을 때 총기를 얻으면 자동으로 장착")]
    [SerializeField] private bool _autoEquipWhenEmpty = true;
    #endregion

    #region 내부 변수
    private string _equippedGunId;          // 유저가 장착한 총기 (저장 대상)
    private OwnedEquipment _tutorialGun;    // 튜토리얼 존 전용 총기 (평소에는 null, 저장하지 않음)

    // [CP-05] 동료 ID → 장착 총기 ID
    private readonly Dictionary<string, string> _companionGuns = new Dictionary<string, string>();
    #endregion

    #region 프로퍼티
    public CEquipmentInventory Inventory { get; private set; } = new CEquipmentInventory();

    // 튜토리얼 존(0층)에서는 유저의 장착과 관계없이 전용 총기를 돌려준다
    public string EquippedGunId => _tutorialGun != null ? _tutorialGun.equipmentId : _equippedGunId;

    public OwnedEquipment EquippedGun => _tutorialGun != null ? _tutorialGun : Inventory.Get(_equippedGunId);

    public CEquipmentData EquippedGunData => GetData(EquippedGunId);

    public bool HasEquippedGun => EquippedGun != null;

    /// <summary>
    /// 전투 중에는 true, 전투 매니저가 SetLocked로 설정
    /// </summary>
    public bool IsLocked { get; private set; }
    #endregion

    #region 이벤트
    /// <summary>
    /// 장착 총기가 바뀔 때 호출 (해제되면 null). UI 갱신, 전투 파트의 발사 방식 교체에 사용
    /// </summary>
    public event Action<CEquipmentData> OnEquippedGunChanged;

    /// <summary>
    /// 장착 총기의 최종 스탯이 바뀔 때 호출 (장착 변경, 강화)
    /// </summary>
    public event Action<StatBlock> OnEquippedStatChanged;

    /// <summary>
    /// 보유 목록이나 장착이 바뀌어 저장이 필요할 때 호출
    /// 저장 파트에서 구독해 CreateSaveData()로 받은 값을 저장하면 된다.
    /// </summary>
    public event Action OnSaveRequested;

    /// <summary>
    /// [CP-05] 동료의 장착 총기가 바뀔 때 호출 (동료 ID, 총기 데이터 / 해제되면 null)
    /// </summary>
    public event Action<string, CEquipmentData> OnCompanionGunChanged;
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

        Inventory.OnChanged += HandleInventoryChanged;

        // 동료 상세 정보(CCompanionDetailInfo)에 장착 총기 표시 연결
        CCompanionDetailInfo.EquippedGunProvider = GetCompanionGunData;
    }

    private void Start()
    {
        PushStat();
    }

    private void OnDestroy()
    {
        if (Instance != this)
        {
            return;
        }

        Inventory.OnChanged -= HandleInventoryChanged;
        CCompanionDetailInfo.EquippedGunProvider = null;
        Instance = null;
    }
    #endregion

    #region 커스텀 (public) - 조회
    /// <summary>
    /// 보유 총기 목록 (정렬 / 총기 종류 필터 적용)
    /// </summary>
    public List<GunListItem> GetGunList(EquipmentSortType sort = EquipmentSortType.Default, GunType? gunType = null)
    {
        List<GunListItem> result = new List<GunListItem>();

        foreach (OwnedEquipment o in Inventory.GetList(sort, EquipCategory.Gun, gunType, _equippedGunId))
        {
            result.Add(CreateItem(o));
        }

        return result;
    }

    /// <summary>
    /// 보유 총기 1개의 표시용 정보. 보유하지 않았으면 Owned / Data가 null
    /// </summary>
    public GunListItem GetGun(string id)
    {
        OwnedEquipment owned = Inventory.Get(id);

        return owned != null ? CreateItem(owned) : default(GunListItem);
    }

    /// <summary>
    /// 장착 총기의 최종 스탯 (레벨 / 성급 반영). 장착 총기가 없으면 0
    /// </summary>
    public StatBlock GetEquippedGunStat()
    {
        OwnedEquipment owned = EquippedGun;

        if (owned == null)
        {
            return default(StatBlock);
        }

        return CStatCalculator.GetEquipmentStat(GetData(owned.equipmentId), owned.upgrade);
    }

    /// <summary>
    /// [CP-05] 동료가 장착한 총기 ID (없으면 null)
    /// </summary>
    public string GetCompanionGunId(string companionId)
    {
        if (string.IsNullOrEmpty(companionId))
        {
            return null;
        }

        return _companionGuns.TryGetValue(companionId, out string gunId) ? gunId : null;
    }

    /// <summary>
    /// [CP-05] 동료가 장착한 총기 데이터 (없으면 null)
    /// </summary>
    public CEquipmentData GetCompanionGunData(string companionId)
    {
        return GetData(GetCompanionGunId(companionId));
    }

    /// <summary>
    /// [CP-05] 동료가 장착한 총기의 최종 스탯 (레벨 / 성급 반영). 없으면 0
    /// </summary>
    public StatBlock GetCompanionGunStat(string companionId)
    {
        OwnedEquipment owned = Inventory.Get(GetCompanionGunId(companionId));

        if (owned == null)
        {
            return default(StatBlock);
        }

        return CStatCalculator.GetEquipmentStat(GetData(owned.equipmentId), owned.upgrade);
    }

    /// <summary>
    /// [CP-05] 이 총기를 장착한 동료 ID (없으면 null)
    /// </summary>
    public string GetCompanionUsingGun(string equipmentId)
    {
        if (string.IsNullOrEmpty(equipmentId))
        {
            return null;
        }

        foreach (KeyValuePair<string, string> pair in _companionGuns)
        {
            if (pair.Value == equipmentId)
            {
                return pair.Key;
            }
        }

        return null;
    }
    #endregion

    #region 커스텀 (public) - 변경
    public void SetLocked(bool locked)
    {
        IsLocked = locked;
    }

    /// <summary>
    /// 총기 장착 / 교체. 이미 장착 중이면 아무것도 바꾸지 않고 Success
    /// </summary>
    public EquipmentEquipResult Equip(string equipmentId)
    {
        if (IsLocked)
        {
            return EquipmentEquipResult.Locked;
        }

        if (!Inventory.Has(equipmentId))
        {
            return EquipmentEquipResult.NotOwned;
        }

        CEquipmentData data = GetData(equipmentId);

        if (data == null || data.category != EquipCategory.Gun)
        {
            return EquipmentEquipResult.NotGun;
        }

        if (_equippedGunId == equipmentId)
        {
            return EquipmentEquipResult.Success;
        }

        // 동료가 쓰던 총기면 동료에게서 가져온다 (그 동료는 총기 없음)
        SetCompanionGun(GetCompanionUsingGun(equipmentId), null);

        SetEquipped(equipmentId);
        RequestSave();

        return EquipmentEquipResult.Success;
    }

    /// <summary>
    /// [CP-05] 동료에게 총기 장착 / 교체. 다른 동료가 쓰던 총기면 옮겨온다. 이미 장착 중이면 Success
    /// </summary>
    public EquipmentEquipResult EquipToCompanion(string companionId, string equipmentId)
    {
        if (IsLocked)
        {
            return EquipmentEquipResult.Locked;
        }

        if (!IsCompanionOwned(companionId))
        {
            return EquipmentEquipResult.CompanionNotOwned;
        }

        if (!Inventory.Has(equipmentId))
        {
            return EquipmentEquipResult.NotOwned;
        }

        CEquipmentData data = GetData(equipmentId);

        if (data == null || data.category != EquipCategory.Gun)
        {
            return EquipmentEquipResult.NotGun;
        }

        if (equipmentId == _equippedGunId)
        {
            return EquipmentEquipResult.InUseByPlayer;
        }

        if (GetCompanionGunId(companionId) == equipmentId)
        {
            return EquipmentEquipResult.Success;
        }

        // 다른 동료가 쓰던 총기면 그 동료는 해제
        string prevUser = GetCompanionUsingGun(equipmentId);

        if (prevUser != null)
        {
            SetCompanionGun(prevUser, null);
        }

        SetCompanionGun(companionId, equipmentId);
        RequestSave();

        return EquipmentEquipResult.Success;
    }

    /// <summary>
    /// [CP-05] 동료의 총기 해제. 장착한 총기가 없어도 Success
    /// </summary>
    public EquipmentEquipResult UnequipCompanion(string companionId)
    {
        if (IsLocked)
        {
            return EquipmentEquipResult.Locked;
        }

        if (GetCompanionGunId(companionId) == null)
        {
            return EquipmentEquipResult.Success;
        }

        SetCompanionGun(companionId, null);
        RequestSave();

        return EquipmentEquipResult.Success;
    }

    /// <summary>
    /// 장착 총기를 강화한 뒤 호출하면 스탯을 다시 반영한다. (강화 파트 연동용)
    /// </summary>
    public void NotifyUpgradeChanged(string equipmentId)
    {
        if (!string.IsNullOrEmpty(equipmentId) && equipmentId == _equippedGunId)
        {
            PushStat();
        }

        // 동료가 쓰는 총기면 동료 쪽에도 알림 (전투 스탯 / 상세 패널 갱신)
        string companionId = GetCompanionUsingGun(equipmentId);

        if (companionId != null)
        {
            OnCompanionGunChanged?.Invoke(companionId, GetData(equipmentId));
        }

        Inventory.NotifyChanged();
    }

    /// <summary>
    /// 장착 총기 스탯을 반영할 주인공을 연결 (전투 씬에서 주인공 생성 후 호출)
    /// </summary>
    public void BindPlayerStat(CPlayerStat playerStat)
    {
        _playerStat = playerStat;
        PushStat();
    }
    #endregion

    #region 커스텀 (public) - 튜토리얼 존
    /// <summary>
    /// 튜토리얼 존 시작: 주인공이 전용 총기(레벨 1)를 쓰게 한다. 유저의 장착 / 보유 / 강화 상태와 저장 데이터는 바뀌지 않는다.
    /// </summary>
    public void BeginTutorial(CEquipmentData gun)
    {
        if (_tutorialGun != null || gun == null)
        {
            return;
        }

        _tutorialGun = new OwnedEquipment(gun);
        NotifyEquippedChanged();
    }

    /// <summary>
    /// 튜토리얼 존 종료: 유저가 장착한 총기로 되돌린다. notify가 false면 변경 알림을 보내지 않는다. (씬을 떠날 때)
    /// </summary>
    public void EndTutorial(bool notify = true)
    {
        if (_tutorialGun == null)
        {
            return;
        }

        _tutorialGun = null;

        if (notify)
        {
            NotifyEquippedChanged();
        }
    }
    #endregion

    #region 커스텀 (public) - 저장/불러오기
    /// <summary>
    /// 현재 보유 목록과 장착 상태를 저장용 데이터로 복사해서 반환
    /// </summary>
    public CEquipmentSaveData CreateSaveData()
    {
        CEquipmentSaveData data = new CEquipmentSaveData
        {
            owned = new List<OwnedEquipment>(Inventory.owned),
            equippedGunId = _equippedGunId
        };

        foreach (KeyValuePair<string, string> pair in _companionGuns)
        {
            data.companionGuns.Add(new CompanionGunSlot { companionId = pair.Key, equipmentId = pair.Value });
        }

        return data;
    }

    /// <summary>
    /// 불러온 데이터를 보유 목록과 장착 상태에 반영한다.
    /// 중복 / 데이터가 없는 항목은 버리고, 보유하지 않은 총기가 장착되어 있으면 해제한다.
    /// 보유 총기가 없으면 튜토리얼 권총을 지급하고, 장착 총기가 없으면 자동 장착한다. (신규 유저)
    /// </summary>
    public void ApplyData(CEquipmentSaveData data)
    {
        if (data == null)
        {
            // 세이브 파일이 없음(신규 유저): 현재 상태는 그대로 두고 총기가 없을 때만 튜토리얼 권총 지급 / 장착
            EnsureStarterGun();
            return;
        }

        // 불러오기 중에는 저장 요청 / 자동 장착을 하지 않는다
        Inventory.OnChanged -= HandleInventoryChanged;

        Inventory.owned.Clear();

        if (data.owned != null)
        {
            foreach (OwnedEquipment o in data.owned)
            {
                if (o != null && !string.IsNullOrEmpty(o.equipmentId) && !Inventory.Has(o.equipmentId))
                {
                    Inventory.owned.Add(o);
                }
            }
        }

        // 보유 총기가 하나도 없으면(신규 유저 / 초기 데이터) 튜토리얼 권총 지급
        AddTutorialGunIfNoGun();

        string equipped = data.equippedGunId;
        CEquipmentData equippedData = GetData(equipped);

        if (!Inventory.Has(equipped) || equippedData == null || equippedData.category != EquipCategory.Gun)
        {
            equipped = null;
        }

        // 장착 총기가 없으면 자동 장착 (동료 슬롯에 저장된 총기는 피한다)
        if (equipped == null)
        {
            equipped = PickAutoEquipGun(data.companionGuns);
        }

        Inventory.NotifyChanged();
        SetEquipped(equipped);
        ApplyCompanionGuns(data.companionGuns);

        Inventory.OnChanged += HandleInventoryChanged;
    }
    #endregion

    #region 커스텀 (public) - 변환
    /// <summary>
    /// 장비 스탯(StatBlock)을 주인공 스탯 형식(CombatStatData)으로 변환
    /// </summary>
    public static CombatStatData ToCombatStat(StatBlock s)
    {
        return new CombatStatData
        {
            MaxHp = s.hp,
            HpRegen = s.hpRegen,
            Attack = s.attack,
            AttackSpeed = s.attackSpeed,
            Penetration = Mathf.RoundToInt(s.penetration),
            CritChance = s.critChance,
            CritDamageMultiplier = s.critDamage,
            Defense = s.defense,
            ArmorPenetration = s.defensePennetration
        };
    }
    #endregion

    #region 커스텀 (private)
    private static CEquipmentData GetData(string id)
    {
        if (string.IsNullOrEmpty(id) || CGameDatabase.Instance == null)
        {
            return null;
        }

        return CGameDatabase.Instance.GetEquipment(id);
    }

    private GunListItem CreateItem(OwnedEquipment owned)
    {
        CEquipmentData data = GetData(owned.equipmentId);

        return new GunListItem
        {
            Owned = owned,
            Data = data,
            Stat = CStatCalculator.GetEquipmentStat(data, owned.upgrade),
            IsEquipped = owned.equipmentId == _equippedGunId,
            EquippedCompanionId = GetCompanionUsingGun(owned.equipmentId)
        };
    }

    /// <summary>
    /// [CP-05] 동료 총기 슬롯 변경 (gunId가 null이면 해제). 저장 요청은 호출한 쪽에서
    /// </summary>
    private void SetCompanionGun(string companionId, string gunId)
    {
        if (string.IsNullOrEmpty(companionId))
        {
            return;
        }

        if (string.IsNullOrEmpty(gunId))
        {
            if (!_companionGuns.Remove(companionId))
            {
                return;
            }
        }
        else
        {
            _companionGuns[companionId] = gunId;
        }

        OnCompanionGunChanged?.Invoke(companionId, GetData(gunId));
    }

    /// <summary>
    /// [CP-05] 불러온 동료 총기 슬롯 반영. 보유하지 않았거나 총기가 아니거나, 주인공 / 다른 동료와 겹치는 총기는 버린다.
    /// </summary>
    private void ApplyCompanionGuns(List<CompanionGunSlot> slots)
    {
        List<string> prevIds = new List<string>(_companionGuns.Keys);
        _companionGuns.Clear();

        if (slots != null)
        {
            HashSet<string> used = new HashSet<string>();

            if (!string.IsNullOrEmpty(_equippedGunId))
            {
                used.Add(_equippedGunId);
            }

            foreach (CompanionGunSlot slot in slots)
            {
                if (slot == null || string.IsNullOrEmpty(slot.companionId) || _companionGuns.ContainsKey(slot.companionId))
                {
                    continue;
                }

                CEquipmentData gun = GetData(slot.equipmentId);

                if (gun == null || gun.category != EquipCategory.Gun || !Inventory.Has(slot.equipmentId) || !used.Add(slot.equipmentId))
                {
                    continue;
                }

                // 동료 데이터가 사라졌으면 버린다 (보유 여부는 파티 불러오기 순서와 무관하게 유지)
                if (CGameDatabase.Instance != null && CGameDatabase.Instance.GetCompanion(slot.companionId) == null)
                {
                    continue;
                }

                _companionGuns[slot.companionId] = slot.equipmentId;
            }
        }

        // 바뀐 동료 모두에게 알림 (해제된 동료 포함)
        foreach (string id in prevIds)
        {
            if (!_companionGuns.ContainsKey(id))
            {
                OnCompanionGunChanged?.Invoke(id, null);
            }
        }

        foreach (KeyValuePair<string, string> pair in _companionGuns)
        {
            OnCompanionGunChanged?.Invoke(pair.Key, GetData(pair.Value));
        }
    }

    /// <summary>
    /// [신규 유저] 세이브 데이터가 없을 때 호출. 보유 총기가 없으면 튜토리얼 권총을 지급하고, 장착 총기가 없으면 장착한다.
    /// 불러오기 단계라서 저장 요청은 보내지 않는다. (다음 저장 시점에 함께 저장, 그 전에 다시 불러와도 같은 결과)
    /// </summary>
    private void EnsureStarterGun()
    {
        Inventory.OnChanged -= HandleInventoryChanged;

        bool added = AddTutorialGunIfNoGun();

        if (added)
        {
            Inventory.NotifyChanged();
        }

        if (!HasEquippedGun)
        {
            string pick = PickAutoEquipGun(null);

            if (pick != null)
            {
                // 동료가 쓰던 총기라면 동료에게서 가져온다
                SetCompanionGun(GetCompanionUsingGun(pick), null);
                SetEquipped(pick);
            }
        }

        Inventory.OnChanged += HandleInventoryChanged;
    }

    /// <summary>
    /// [신규 유저] 보유 총기가 하나도 없으면 튜토리얼 권총을 보유 목록에 추가한다. (이벤트 없이 목록에만 추가)
    /// </summary>
    /// <returns>지급했으면 true</returns>
    private bool AddTutorialGunIfNoGun()
    {
        List<OwnedEquipment> guns = Inventory.GetList(EquipmentSortType.Default, EquipCategory.Gun);

        if (guns.Count > 0 || CGameDatabase.Instance == null)
        {
            return false;
        }

        CEquipmentData tutorial = CGameDatabase.Instance.GetTutorialEquipment();

        if (tutorial == null || tutorial.category != EquipCategory.Gun)
        {
            Debug.LogWarning("[EquipmentManager] 튜토리얼 권총 데이터(isTutorial)가 없어 지급하지 못했습니다.");
            return false;
        }

        Inventory.owned.Add(new OwnedEquipment(tutorial));
        Debug.Log($"[EquipmentManager] 신규 유저: 튜토리얼 권총 지급 ({tutorial.Id})");

        return true;
    }

    /// <summary>
    /// 자동 장착할 총기를 고른다. 튜토리얼 권총 → 동료 슬롯에 없는 총기 → 첫 번째 총기 순. 총기가 없으면 null
    /// </summary>
    /// <param name="companionSlots">불러온 동료 총기 슬롯 (null이면 현재 동료 장착 상태로 판단)</param>
    private string PickAutoEquipGun(List<CompanionGunSlot> companionSlots)
    {
        List<OwnedEquipment> guns = Inventory.GetList(EquipmentSortType.Default, EquipCategory.Gun);

        if (guns.Count == 0)
        {
            return null;
        }

        HashSet<string> companionUsed = new HashSet<string>();

        if (companionSlots != null)
        {
            foreach (CompanionGunSlot slot in companionSlots)
            {
                if (slot != null && !string.IsNullOrEmpty(slot.equipmentId))
                {
                    companionUsed.Add(slot.equipmentId);
                }
            }
        }
        else
        {
            foreach (KeyValuePair<string, string> pair in _companionGuns)
            {
                companionUsed.Add(pair.Value);
            }
        }

        OwnedEquipment firstFree = null;

        foreach (OwnedEquipment gun in guns)
        {
            if (companionUsed.Contains(gun.equipmentId))
            {
                continue;
            }

            CEquipmentData gunData = GetData(gun.equipmentId);

            if (gunData != null && gunData.isTutorial)
            {
                return gun.equipmentId;
            }

            if (firstFree == null)
            {
                firstFree = gun;
            }
        }

        // 모두 동료가 쓰고 있으면 첫 번째 총기 (불러오기에서는 ApplyCompanionGuns가 그 동료 슬롯을 비운다)
        return firstFree != null ? firstFree.equipmentId : guns[0].equipmentId;
    }

    private static bool IsCompanionOwned(string companionId)
    {
        if (string.IsNullOrEmpty(companionId))
        {
            return false;
        }

        // 파티 매니저가 없는 씬(장비 단독 테스트)에서는 DB에 있는 동료면 허용
        if (CPartyManager.Instance != null)
        {
            return CPartyManager.Instance.Inventory.Has(companionId);
        }

        return CGameDatabase.Instance != null && CGameDatabase.Instance.GetCompanion(companionId) != null;
    }

    private void SetEquipped(string equipmentId)
    {
        _equippedGunId = string.IsNullOrEmpty(equipmentId) ? null : equipmentId;
        NotifyEquippedChanged();
    }

    private void NotifyEquippedChanged()
    {
        OnEquippedGunChanged?.Invoke(EquippedGunData);
        PushStat();
    }

    /// <summary>
    /// 장착 총기 스탯을 주인공에게 반영하고 이벤트로 알린다.
    /// </summary>
    private void PushStat()
    {
        StatBlock stat = GetEquippedGunStat();

        if (_playerStat != null)
        {
            // 총기 공속(attackSpeed)은 주인공 공속에 더하지 않고 연사 배율로 쓴다.
            // (CCombatEquipmentBinder가 CWeaponShooter.SetWeapon으로 전달, 최종 연사 = 주인공 공속 x 총기 배율)
            CombatStatData weaponStat = ToCombatStat(stat);
            weaponStat.AttackSpeed = 0f;

            _playerStat.SetWeaponStat(weaponStat);
        }

        OnEquippedStatChanged?.Invoke(stat);
    }

    private void HandleInventoryChanged()
    {
        if (_autoEquipWhenEmpty && !HasEquippedGun && !IsLocked)
        {
            List<GunListItem> list = GetGunList(EquipmentSortType.Default);

            if (list.Count > 0)
            {
                // 동료가 쓰지 않는 총기를 먼저 고른다. 모두 동료가 쓰고 있으면 첫 번째를 가져온다.
                GunListItem pick = list.Find(item => !item.IsEquippedByCompanion);

                if (pick.Owned == null)
                {
                    pick = list[0];
                    SetCompanionGun(pick.EquippedCompanionId, null);
                }

                SetEquipped(pick.Id);
            }
        }

        RequestSave();
    }

    private void RequestSave()
    {
        OnSaveRequested?.Invoke();
    }

    [ContextMenu("Test/Add All Guns")]
    private void TestAddAllGuns()
    {
        if (CGameDatabase.Instance == null)
        {
            Debug.LogWarning("[EquipmentManager] 플레이 모드에서 실행: CGameDatabase 필요");
            return;
        }

        foreach (CEquipmentData e in CGameDatabase.Instance.GetEquipmentsByCategory(EquipCategory.Gun))
        {
            Inventory.Add(e);
        }

        Debug.Log($"[EquipmentManager] 테스트: 보유 총기 {Inventory.owned.Count}개");
    }
    #endregion
}
