using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 전투 시작 시 파티 슬롯마다 주인공 좌우에 발사 지점을 만들고, CWeaponShooter로 자동 공격을 시킨다.
/// 동료 외형(모델)은 만들지 않고, 주인공 좌우에서 총알이 나가는 연출만 한다.
/// 사격 로직은 플레이어 파트의 CWeaponShooter를 그대로 사용 (총알 풀도 CCombatManager 것을 공유)
///
/// 연동 방법
///  - 전투 씬에 붙이고 Combat Manager / Player를 연결
///  - 발사 지점 프리팹: 빈 루트에 CWeaponShooter, 자식 Muzzle을 Muzzle Point에 연결 (렌더러 / 콜라이더 없음)
///    기본은 Companion_FirePoint, 동료별로 총구 이펙트 등을 다르게 하고 싶으면 CCompanionData.battlePrefab 사용
///  - CCombatManager.StartStage()가 호출되면 자동으로 배치 / 사격 시작 (누가 호출하든 상관없음)
///  - 스테이지 클리어 / 실패 시 자동으로 사격 중지
///  - 전투 중 동료 강화 / 총기 교체 시 RefreshStats() 호출
///  - [CP-05] 동료가 장착한 총기(CEquipmentManager.EquipToCompanion)가 있으면 그 총기의 스탯 / 발사 방식 / 연사 배율로 사격
///  - 동료별 대상 우선순위(가까운 / 먼 / 강한 / 약한 적)로 대상을 고름 (CCompanionTargetSelector)
/// </summary>
public class CCompanionCombatSpawner : MonoBehaviour
{
    #region 인스펙터
    [Header("참조")]
    [SerializeField] private CCombatManager _combatManager;
    [SerializeField] private CPlayerController _player;

    [Tooltip("넣으면 전투 시작 / 종료 시 스킬 자동 시전도 같이 시작 / 중지")]
    [SerializeField] private CCompanionAutoCaster _autoCaster;

    [Header("배치")]
    [Tooltip("CCompanionData.battlePrefab이 비어 있을 때 쓰는 기본 발사 지점 프리팹 (외형 없음)")]
    [SerializeField] private GameObject _defaultCompanionPrefab;

    [Tooltip("슬롯별 주인공 기준 발사 위치 (0,1: 안쪽 좌우 / 2,3: 바깥쪽 좌우). 주인공의 자식으로 붙어서 함께 움직임")]
    [SerializeField] private Vector3[] _slotOffsets =
    {
        new Vector3(-0.8f,  0.1f, 1.0f),
        new Vector3( 0.8f,  0.1f, 1.0f),
        new Vector3(-1.4f, -0.1f, 0.8f),
        new Vector3( 1.4f, -0.1f, 0.8f)
    };

    [Header("무기 스탯")]
    [Tooltip("동료 기본 사격 스탯 (주인공의 기본 스탯에 해당). 최종 = 이 값 + 장착 총기 스탯 + 동료 강화 보너스. 총기가 없으면 이 값 + 보너스로 단발 사격")]
    [SerializeField] private CombatStatData _baseWeaponStat = new CombatStatData
    {
        Attack = 15.0f,
        AttackSpeed = 2.0f,
        Penetration = 0,
        CritChance = 0.2f,
        CritDamageMultiplier = 1.5f
    };
    #endregion

    #region 내부 변수
    private class SpawnedCompanion
    {
        public string CompanionId;
        public GameObject Instance;
        public CWeaponShooter Shooter;
    }

    private readonly SpawnedCompanion[] _spawned = new SpawnedCompanion[CPartyData.SlotCount];
    #endregion

    #region 프로퍼티
    public bool IsInBattle { get; private set; }
    #endregion

    #region 이벤트
    /// <summary>
    /// (동료 id, 발사 지점) 동료가 총을 쏠 때마다 호출 (발사음 등 연출용)
    /// </summary>
    public event System.Action<string, Transform> OnCompanionFired;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        if (_combatManager == null || _player == null)
        {
            Debug.LogError($"{gameObject.name}: Combat Manager / Player가 연결되지 않았습니다.");
            enabled = false;
        }
    }

    private void OnEnable()
    {
        if (_combatManager == null)
        {
            return;
        }

        _combatManager.OnProgressChanged += HandleProgressChanged;
        _combatManager.OnStageCleared += HandleStageEnded;
        _combatManager.OnStageFailed += HandleStageEnded;
    }

    private void OnDisable()
    {
        // 전투 도중 씬을 떠나면 클리어 / 실패 이벤트가 오지 않으므로 여기서 전투를 끝내 파티 편성 잠금을 푼다
        // (풀지 않으면 캠프로 돌아와도 편성 / 스킬 선택이 Locked로 막히고 자동 저장도 일어나지 않음)
        if (IsInBattle)
        {
            EndBattle();

            // 씬 언로드 순서에 따라 자동 시전기(_autoCaster)가 먼저 파괴됐을 수 있으므로 잠금은 직접 한 번 더 푼다
            if (CPartyManager.Instance != null)
            {
                CPartyManager.Instance.SetLocked(false);
            }
        }

        if (_combatManager == null)
        {
            return;
        }

        _combatManager.OnProgressChanged -= HandleProgressChanged;
        _combatManager.OnStageCleared -= HandleStageEnded;
        _combatManager.OnStageFailed -= HandleStageEnded;
    }

    private void OnDestroy()
    {
        ClearAll();
    }
    #endregion

    #region 커스텀 (public)
    /// <summary>
    /// 파티 편성대로 동료를 배치하고 사격 시작. StartStage() 후 자동으로 불리므로 보통 직접 호출할 필요 없음
    /// </summary>
    public void BeginBattle()
    {
        if (CPartyManager.Instance == null)
        {
            Debug.LogWarning("[CompanionCombatSpawner] CPartyManager가 없어 동료를 배치하지 않습니다.");
            return;
        }

        var party = CPartyManager.Instance.GetPartyData();

        for (int slot = 0; slot < CPartyData.SlotCount; slot++)
        {
            CCompanionData data = slot < party.Count ? party[slot] : null;
            SpawnedCompanion spawned = EnsureSpawned(slot, data);

            if (spawned == null)
            {
                continue;
            }

            spawned.Shooter.Initalize(_combatManager, _combatManager.ProjectilePool, CalculateWeaponStat(spawned.CompanionId));
            ApplyFirePattern(spawned);
            ApplyTargetSelector(spawned);
        }

        // 동료 스킬도 전투 매니저의 공용 파이프라인으로 데미지를 넣도록 연결 (스킬 버프가 탄환 데미지에도 적용됨)
        if (CSkillSystem.Instance != null)
        {
            CSkillSystem.Instance.SetPipeline(_combatManager.DamagePipeline);
            CSkillSystem.Instance.SetCombatManager(_combatManager);  // 클릭으로 지정한 적을 스킬도 먼저 노림
        }

        if (_autoCaster != null)
        {
            _autoCaster.BeginBattle();
        }

        IsInBattle = true;
    }

    /// <summary>
    /// 사격 중지 (동료는 그 자리에 남겨 둠)
    /// </summary>
    public void EndBattle()
    {
        for (int i = 0; i < _spawned.Length; i++)
        {
            if (_spawned[i] != null && _spawned[i].Shooter != null)
            {
                _spawned[i].Shooter.SetCanFire(false);
            }
        }

        if (_autoCaster != null)
        {
            _autoCaster.EndBattle();
        }

        IsInBattle = false;
    }

    /// <summary>
    /// 동료 강화 / 총기 교체 후 스탯을 즉시 반영
    /// </summary>
    public void RefreshStats()
    {
        for (int i = 0; i < _spawned.Length; i++)
        {
            var spawned = _spawned[i];

            if (spawned != null)
            {
                spawned.Shooter.UpdateShooterStat(CalculateWeaponStat(spawned.CompanionId));
                ApplyFirePattern(spawned);
            }
        }
    }
    #endregion

    #region 커스텀 (private)
    private void HandleProgressChanged(float progress)
    {
        // CCombatManager에 전투 시작 이벤트가 없어서, StartStage()가 마지막에 보내는 진행도 0 알림으로 시작을 감지
        // (적 처치로는 진행도가 0이 되지 않음)
        if (progress <= 0f && _combatManager.State == ECombatState.Battle)
        {
            BeginBattle();
        }
    }

    private void HandleStageEnded(CStageDataSO stage, int earnedGold)
    {
        EndBattle();
    }

    /// <summary>
    /// 슬롯에 맞는 동료 오브젝트를 준비. 같은 동료면 재사용, 바뀌었으면 새로 생성, 빈 슬롯이면 제거
    /// </summary>
    private SpawnedCompanion EnsureSpawned(int slot, CCompanionData data)
    {
        var current = _spawned[slot];

        if (current != null && data != null && current.CompanionId == data.Id && current.Instance != null)
        {
            return current;
        }

        Despawn(slot);

        if (data == null)
        {
            return null;
        }

        GameObject prefab = data.battlePrefab != null ? data.battlePrefab : _defaultCompanionPrefab;

        if (prefab == null)
        {
            Debug.LogWarning($"[CompanionCombatSpawner] {data.Id}: 전투 프리팹이 없습니다. (battlePrefab / Default Companion Prefab)");
            return null;
        }

        Transform parent = _player.Transform;
        Vector3 offset = slot < _slotOffsets.Length ? _slotOffsets[slot] : Vector3.zero;

        GameObject instance = Instantiate(prefab, parent);
        instance.name = $"Companion_{slot}_{data.Id}";
        instance.transform.localPosition = offset;
        instance.transform.localRotation = Quaternion.identity;

        var shooter = instance.GetComponent<CWeaponShooter>();

        if (shooter == null)
        {
            Debug.LogWarning($"[CompanionCombatSpawner] {prefab.name}: 루트에 CWeaponShooter가 없습니다.");
            Destroy(instance);
            return null;
        }

        _spawned[slot] = new SpawnedCompanion
        {
            CompanionId = data.Id,
            Instance = instance,
            Shooter = shooter
        };

        // 슈터는 이 오브젝트와 함께 제거되므로 따로 구독을 해제하지 않음
        string companionId = data.Id;
        shooter.OnFired += () => OnCompanionFired?.Invoke(companionId, instance.transform);

        return _spawned[slot];
    }

    private void Despawn(int slot)
    {
        var spawned = _spawned[slot];

        if (spawned != null && spawned.Instance != null)
        {
            Destroy(spawned.Instance);
        }

        _spawned[slot] = null;
    }

    private void ClearAll()
    {
        for (int i = 0; i < _spawned.Length; i++)
        {
            Despawn(i);
        }
    }

    /// <summary>
    /// 동료의 대상 우선순위(CPartyManager.GetTargetPriority)로 적을 고르게 한다.
    /// 쏠 때마다 우선순위를 다시 읽으므로 전투 중에 바꿔도 바로 반영된다.
    /// </summary>
    private void ApplyTargetSelector(SpawnedCompanion spawned)
    {
        string companionId = spawned.CompanionId;

        spawned.Shooter.SetTargetSelector((origin, maxRange) =>
        {
            ETargetPriority priority = CPartyManager.Instance != null ? CPartyManager.Instance.GetTargetPriority(companionId) : ETargetPriority.Close;
            return CCompanionTargetSelector.Select(_combatManager, origin, maxRange, priority);
        });
    }

    /// <summary>
    /// [CP-05] 장착 총기의 발사 방식 / 연사 배율을 동료 슈터에 반영 (총기 없으면 단발 1배)
    /// 주인공(CCombatEquipmentBinder)과 같은 규칙: 총기 SO의 attackSpeed = 연사 배율
    /// </summary>
    private void ApplyFirePattern(SpawnedCompanion spawned)
    {
        var manager = CEquipmentManager.Instance;
        var gun = manager != null ? manager.GetCompanionGunData(spawned.CompanionId) : null;

        if (gun == null)
        {
            spawned.Shooter.SetWeapon(FirePattern.Single, 1f);
            return;
        }

        float multiplier = manager.GetCompanionGunStat(spawned.CompanionId).attackSpeed;
        spawned.Shooter.SetWeapon(gun.firePattern, multiplier > 0f ? multiplier : 1f, gun.projectileSpeed, gun.gunType);
    }

    /// <summary>
    /// 동료 사격 스탯 = 기본 스탯(_baseWeaponStat) + 장착 총기 스탯 + 동료 보너스 (CCompanionData.baseStat, 레벨 / 성급 반영)
    ///  - [CP-05] 장착 총기: 주인공과 같이 공속을 뺀 나머지를 더함 (공속은 ApplyFirePattern에서 연사 배율로 사용)
    ///  - 공격력 / 관통 / 치명 확률: 그대로 더함 (공격력만 레벨 / 성급으로 성장)
    ///  - 공격 속도: % 보너스 (0.2 = 연사의 1.2배)
    ///  - 치명 피해: 기본 배율에 더하는 추가 배율 (0.3 = 1.5배 → 1.8배)
    /// </summary>
    private CombatStatData CalculateWeaponStat(string companionId)
    {
        CombatStatData stat = _baseWeaponStat;

        var manager = CEquipmentManager.Instance;

        if (manager != null && manager.GetCompanionGunId(companionId) != null)
        {
            CombatStatData gunStat = CEquipmentManager.ToCombatStat(manager.GetCompanionGunStat(companionId));
            gunStat.AttackSpeed = 0f;
            gunStat.MaxHp = 0f;
            gunStat.HpRegen = 0f;
            gunStat.Defense = 0f;
            stat += gunStat;
        }

        OwnedCompanion owned = CPartyManager.Instance != null ? CPartyManager.Instance.Inventory.Get(companionId) : null;

        if (owned != null)
        {
            StatBlock bonus = CStatCalculator.GetCompanionStat(owned);

            stat.Attack += bonus.attack;
            stat.AttackSpeed *= 1.0f + bonus.attackSpeed;
            stat.Penetration += Mathf.RoundToInt(bonus.penetration);
            stat.CritChance += bonus.critChance;
            stat.CritDamageMultiplier += bonus.critDamage;
            stat.ArmorPenetration += bonus.defensePennetration;
        }

        stat.AttackSpeed = Mathf.Max(0.1f, stat.AttackSpeed);
        stat.CritChance = Mathf.Clamp01(stat.CritChance);
        stat.CritDamageMultiplier = Mathf.Max(1.0f, stat.CritDamageMultiplier);

        return stat;
    }
    #endregion
}
