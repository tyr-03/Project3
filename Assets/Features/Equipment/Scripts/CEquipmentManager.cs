using System;
using System.Collections.Generic;
using UnityEngine;

public enum EquipmentEquipResult
{
    Success,
    Locked,     // 전투 중 변경 불가
    NotOwned,   // 보유하지 않은 장비
    NotGun,     // 데이터가 없거나 총기가 아님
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
    private string _equippedGunId;
    #endregion

    #region 프로퍼티
    public CEquipmentInventory Inventory { get; private set; } = new CEquipmentInventory();

    public string EquippedGunId => _equippedGunId;

    public OwnedEquipment EquippedGun => Inventory.Get(_equippedGunId);

    public CEquipmentData EquippedGunData => GetData(_equippedGunId);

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
        Instance = null;
    }
    #endregion

    #region 커스텀 (public) - 조회
    /// <summary>
    /// 보유 총기 목록 (정렬 / 총기 종류 필터 적용)
    /// </summary>
    public List<GunListItem> GetGunList(EquipmentSortType sort = EquipmentSortType.Default, GunType? gunType = null)
    {
        var result = new List<GunListItem>();

        foreach (var o in Inventory.GetList(sort, EquipCategory.Gun, gunType, _equippedGunId))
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
        var owned = Inventory.Get(id);

        return owned != null ? CreateItem(owned) : default(GunListItem);
    }

    /// <summary>
    /// 장착 총기의 최종 스탯 (레벨 / 성급 반영). 장착 총기가 없으면 0
    /// </summary>
    public StatBlock GetEquippedGunStat()
    {
        var owned = EquippedGun;

        if (owned == null)
        {
            return default(StatBlock);
        }

        return CStatCalculator.GetEquipmentStat(GetData(owned.equipmentId), owned.upgrade);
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

        var data = GetData(equipmentId);

        if (data == null || data.category != EquipCategory.Gun)
        {
            return EquipmentEquipResult.NotGun;
        }

        if (_equippedGunId == equipmentId)
        {
            return EquipmentEquipResult.Success;
        }

        SetEquipped(equipmentId);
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

    #region 커스텀 (public) - 저장/불러오기
    /// <summary>
    /// 현재 보유 목록과 장착 상태를 저장용 데이터로 복사해서 반환
    /// </summary>
    public CEquipmentSaveData CreateSaveData()
    {
        return new CEquipmentSaveData
        {
            owned = new List<OwnedEquipment>(Inventory.owned),
            equippedGunId = _equippedGunId
        };
    }

    /// <summary>
    /// 불러온 데이터를 보유 목록과 장착 상태에 반영한다.
    /// 중복 / 데이터가 없는 항목은 버리고, 보유하지 않은 총기가 장착되어 있으면 해제한다.
    /// </summary>
    public void ApplyData(CEquipmentSaveData data)
    {
        if (data == null)
        {
            return;
        }

        // 불러오기 중에는 저장 요청 / 자동 장착을 하지 않는다
        Inventory.OnChanged -= HandleInventoryChanged;

        Inventory.owned.Clear();

        if (data.owned != null)
        {
            foreach (var o in data.owned)
            {
                if (o != null && !string.IsNullOrEmpty(o.equipmentId) && !Inventory.Has(o.equipmentId))
                {
                    Inventory.owned.Add(o);
                }
            }
        }

        string equipped = data.equippedGunId;
        var equippedData = GetData(equipped);

        if (!Inventory.Has(equipped) || equippedData == null || equippedData.category != EquipCategory.Gun)
        {
            equipped = null;
        }

        Inventory.NotifyChanged();
        SetEquipped(equipped);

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
        var data = GetData(owned.equipmentId);

        return new GunListItem
        {
            Owned = owned,
            Data = data,
            Stat = CStatCalculator.GetEquipmentStat(data, owned.upgrade),
            IsEquipped = owned.equipmentId == _equippedGunId
        };
    }

    private void SetEquipped(string equipmentId)
    {
        _equippedGunId = string.IsNullOrEmpty(equipmentId) ? null : equipmentId;

        OnEquippedGunChanged?.Invoke(EquippedGunData);
        PushStat();
    }

    /// <summary>
    /// 장착 총기 스탯을 주인공에게 반영하고 이벤트로 알린다.
    /// </summary>
    private void PushStat()
    {
        var stat = GetEquippedGunStat();

        if (_playerStat != null)
        {
            // 총기 공속(attackSpeed)은 주인공 공속에 더하지 않고 연사 배율로 쓴다.
            // (CCombatEquipmentBinder가 CWeaponShooter.SetWeapon으로 전달, 최종 연사 = 주인공 공속 x 총기 배율)
            var weaponStat = ToCombatStat(stat);
            weaponStat.AttackSpeed = 0f;

            _playerStat.SetWeaponStat(weaponStat);
        }

        OnEquippedStatChanged?.Invoke(stat);
    }

    private void HandleInventoryChanged()
    {
        if (_autoEquipWhenEmpty && !HasEquippedGun && !IsLocked)
        {
            var list = GetGunList(EquipmentSortType.Default);

            if (list.Count > 0)
            {
                SetEquipped(list[0].Id);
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

        foreach (var e in CGameDatabase.Instance.GetEquipmentsByCategory(EquipCategory.Gun))
        {
            Inventory.Add(e);
        }

        Debug.Log($"[EquipmentManager] 테스트: 보유 총기 {Inventory.owned.Count}개");
    }
    #endregion
}
