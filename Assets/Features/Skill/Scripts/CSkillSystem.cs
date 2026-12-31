using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// [SK-01] 파티 슬롯 순서대로 동료 스킬을 시전하고, 성급까지 해금된 효과를 모두 실행
/// 연동 방법
///  - 전투 매니저: 공용 데미지 파이프라인이 있으면 SetPipeline(pipeline)으로 넘겨줌. (없으면 자체 파이프라인 사용)
///  - 주인공: player 슬롯에 연결. IHealable 구현 + CSkillStatusReceiver를 피격 처리에 연결
///  - 적: IDamageable(+ 선택적으로 IStatusEffectTarget) 구현, enemyLayer에 포함된 콜라이더 보유
///  - 스킬 버튼 UI: CSkillSlotController를 통해 연동 (TryCastSlot / GetCooldownRemaining / GetCooldownRatio를 직접 써도 됨)
/// </summary>
public class CSkillSystem : MonoBehaviour
{
    #region 싱글톤
    public static CSkillSystem Instance { get; private set; }
    #endregion

    #region 인스펙터
    [Header("대상")]
    [SerializeField] private GameObject _player;
    [SerializeField] private LayerMask _enemyLayer;
    [Tooltip("적 스폰 위치. 밀치기로 적이 이보다 뒤(벽 너머)로 밀려나지 않게 막음. 비워 두면 씬에서 EnemySpawnPoint 오브젝트를 찾아 사용하고, 없으면 제한하지 않음")]
    [SerializeField] private Transform _enemySpawnPoint;

    [Header("데이터에 값이 0일 때 쓰는 기본값")]
    [SerializeField] private float _defaultDuration = 3f;
    [SerializeField] private float _defaultRange = 5f;
    [SerializeField] private float _defaultForce = 8f;
    [SerializeField, Range(0f, 0.9f)] private float _defaultSlowRatio = 0.4f;

    [Header("에스퍼 밀치기")]
    [Tooltip("밀려나는 데 걸리는 시간 (초). 처음에 빠르고 끝에서 느려짐. 0이면 한 번에 이동")]
    [SerializeField, Min(0f)] private float _knockbackDuration = 0.5f;

    [Header("스킬 피해 치명타 (주인공 스탯 연동 전 임시값)")]
    [Range(0f, 1f)] public float critChance = 0f;
    public float critDamageMultiplier = 1.5f;

    [Header("딜러 스킬")]
    [Tooltip("화살 이펙트 생성 후 피해가 들어가기까지의 시간 (화살이 떨어지는 연출에 맞춤)")]
    [SerializeField] private float _arrowImpactDelay = 0.5f;
    [Tooltip("화염구(운석) 이펙트 생성 후 폭발 피해가 들어가기까지의 시간")]
    [SerializeField] private float _fireballImpactDelay = 0.2f;
    [SerializeField] private float _fireballExplosionRadius = 2.5f;
    [Tooltip("바람 장판의 피해 반경 (장판 중심 = 노린 적의 위치). 스킬 사거리(CSkillData.range)는 적을 찾는 거리로만 사용")]
    [SerializeField] private float _windFieldRadius = 5f;
    [SerializeField] private float _windFieldTickInterval = 0.5f;
    [SerializeField] private int _defaultLightningChains = 3;
    [SerializeField] private float _lightningChainRange = 4f;

    [Header("연출")]
    [Tooltip("이펙트를 자동으로 지우기까지의 시간 (초). 프리팹은 각 스킬 SO의 성급 효과 vfx 슬롯에서 지정")]
    [SerializeField] private float _vfxLifetime = 5f;
    [Tooltip("이펙트 HDR 밝기 상한. 머티리얼 색이 이 값보다 밝으면 이 값으로 낮춤 (어두운 스테이지에서 눈부심 완화). 0이면 원본 밝기 그대로")]
    [SerializeField, Min(0f)] private float _vfxMaxIntensity = 1.5f;
    [Tooltip("바닥을 찾는 레이캐스트에서 제외할 레이어 (적 / 주인공은 자동 제외)")]
    [SerializeField] private LayerMask _vfxGroundIgnoreLayers;
    [Tooltip("동시에 재생할 스킬 이펙트 최대 개수. 넘치면 가장 오래된 이펙트부터 방출을 멈춰 자연스럽게 사라지게 함 (동료 여러 명이 연달아 시전할 때 화면 정리)")]
    [SerializeField, Min(1)] private int _maxActiveVfx = 6;
    [Tooltip("에스퍼 밀치기 / 중력 / 스턴 이펙트를 띄울 최대 적 수 (가장 가까운 적부터). 효과 자체는 범위 안 모든 적에게 적용")]
    [FormerlySerializedAs("_maxStunVfxCount")]
    [SerializeField, Min(0)] private int _maxEnemyVfxCount = 3;
    #endregion

    #region 내부 변수
    private const string EnemySpawnPointName = "EnemySpawnPoint";

    private readonly Collider[] _overlapBuffer = new Collider[64];
    private readonly HashSet<IDamageable> _dedupe = new HashSet<IDamageable>();
    private readonly float[] _readyTimes = new float[CPartyData.SlotCount];
    private readonly float[] _cooldownDurations = new float[CPartyData.SlotCount]; // 마지막 시전 시 적용된 쿨다운 (게이지 비율 계산용)

    private CDamagePipeline _pipeline;
    private CSkillBuffDamageModifier _buffModifier;
    private CCombatManager _combatManager;  // 클릭으로 지정한 적(일점사 대상)을 읽는 용도
    private int _passiveReviveCharges;  // 힐러 ★5 패시브 부활 횟수 (RefreshPassives가 계산)
    private CPlayerStat _playerStat;    // 오퍼레이터 최대 체력 / 공격 속도 증가를 넣는 곳 (없으면 적용하지 않음)
    private float _appliedMaxHpBonus;       // 주인공 스탯에 지금 들어가 있는 비율
    private float _appliedAttackSpeedBonus;
    private StarUnlock _reviveVfx;      // 부활이 실제로 발동할 때 재생할 이펙트 (패시브 / 액티브 부활 효과가 설정)
    private readonly List<GameObject> _activeVfx = new List<GameObject>();
    private readonly RaycastHit[] _groundHits = new RaycastHit[16];
    private MaterialPropertyBlock _vfxBlock;
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int ColorAltId = Shader.PropertyToID("Color_");

    // 시작 / 종료 이벤트를 보내는 시간제 버프 (오퍼레이터 등 상시 효과는 제외). 쉴드 전환은 Shield로 처리
    private static readonly SkillEffectType[] TimedBuffTypes =
    {
        SkillEffectType.Shield,
        SkillEffectType.Invincible,
        SkillEffectType.AttackUp,
        SkillEffectType.SkillPowerUp,
        SkillEffectType.GoldGainUp
    };
    private readonly bool[] _buffActive = new bool[TimedBuffTypes.Length];  // 지난 프레임의 버프 상태 (TimedBuffTypes와 같은 순서)
    #endregion

    #region 이벤트
    /// <summary>
    /// (슬롯 번호, 스킬) 시전 성공 시 호출. 슬롯 없이 직접 시전하면 -1
    /// </summary>
    public event Action<int, CSkillData> OnSkillCast;

    /// <summary>
    /// ResetForBattle로 모든 슬롯 쿨다운이 초기화될 때 호출
    /// </summary>
    public event Action OnCooldownsReset;

    /// <summary>
    /// (세기 배율, 지속 시간) 스킬 효과가 직접 카메라 흔들림을 요청할 때 호출. 지속 시간이 0이면 흔들림 설정 값 사용
    /// </summary>
    public event Action<float, float> OnCameraShakeRequested;

    /// <summary>
    /// 주인공에게 시간제 버프(쉴드 / 무적 / 공격력 증가 등)가 걸렸을 때 호출. 이미 걸린 버프의 시간 연장은 호출하지 않음
    /// </summary>
    public event Action<SkillEffectType> OnBuffStarted;

    /// <summary>
    /// 시간제 버프가 끝났을 때 호출 (시간 종료 / 쉴드 소진 / 전투 초기화)
    /// </summary>
    public event Action<SkillEffectType> OnBuffEnded;

    /// <summary>
    /// (실제 회복량) 스킬로 주인공 체력이 회복됐을 때 호출. 체력이 가득 차 회복된 양이 없으면 호출하지 않음
    /// </summary>
    public event Action<float> OnPlayerHealed;
    #endregion

    #region 프로퍼티
    public CSkillBuffManager Buffs { get; } = new CSkillBuffManager();
    public CDamagePipeline Pipeline => _pipeline;
    public static IReadOnlyList<SkillEffectType> TimedBuffs => TimedBuffTypes;

    /// <summary>
    /// 전투가 시작될 때마다 1씩 늘어나는 번호. 여러 번 나눠 때리는 스킬이 다음 층까지 이어지지 않게 확인하는 용도
    /// </summary>
    public int BattleId { get; private set; }

    public GameObject Player => _player;
    public IHealable PlayerHealable { get; private set; }
    private CPartyManager _boundParty;
    public CSkillStatusReceiver PlayerStatus { get; private set; }

    /// <summary>
    /// 마지막으로 시전한 효과. 고른 성급과 다를 수 있음 (힐러 ★2는 지울 디버프가 없으면 회복)
    /// </summary>
    public StarUnlock LastCastUnlock { get; private set; }

    public float DefaultDuration => _defaultDuration;
    public float DefaultRange => _defaultRange;
    public float DefaultForce => _defaultForce;
    public float DefaultSlowRatio => _defaultSlowRatio;
    public float KnockbackDuration => _knockbackDuration;
    public float ArrowImpactDelay => _arrowImpactDelay;
    public float FireballImpactDelay => _fireballImpactDelay;
    public float VfxLifetime => _vfxLifetime;
    public int MaxEnemyVfxCount => _maxEnemyVfxCount;
    public float FireballExplosionRadius => _fireballExplosionRadius;
    public float WindFieldRadius => _windFieldRadius;
    public float WindFieldTickInterval => _windFieldTickInterval;
    public int DefaultLightningChains => _defaultLightningChains;
    public float LightningChainRange => _lightningChainRange;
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

        _buffModifier = new CSkillBuffDamageModifier(Buffs);

        if (_pipeline == null)
        {
            var pipeline = new CDamagePipeline();
            pipeline.AddModifier(new CCriticalModifier());
            SetPipeline(pipeline);
        }

        SetPlayer(_player);
    }

    private void Start()
    {
        // 파티 편성 / 보유 동료(성급) 변경 시 오퍼레이터 상시 효과 갱신
        _boundParty = CPartyManager.Instance;

        if (_boundParty != null)
        {
            _boundParty.Party.OnChanged += RefreshPassives;
            _boundParty.Inventory.OnChanged += RefreshPassives;
        }

        RefreshPassives();
        FindEnemySpawnPoint();
    }

    private void Update()
    {
        UpdateBuffEvents();
    }

    private void OnDestroy()
    {
        if (_boundParty != null)
        {
            _boundParty.Party.OnChanged -= RefreshPassives;
            _boundParty.Inventory.OnChanged -= RefreshPassives;
            _boundParty = null;
        }

        if (PlayerStatus != null)
        {
            PlayerStatus.OnRevived -= HandlePlayerRevived;
        }

        if (Instance == this)
        {
            Instance = null;
        }
    }
    #endregion

    #region 커스텀 (public) - 연동
    /// <summary>
    /// 전투 매니저의 공용 파이프라인을 사용하도록 교체. 버프 모디파이어가 함께 등록된다.
    /// </summary>
    public void SetPipeline(CDamagePipeline pipeline)
    {
        if (pipeline == null || pipeline == _pipeline)
        {
            return;
        }

        if (_buffModifier == null)
        {
            _buffModifier = new CSkillBuffDamageModifier(Buffs);
        }

        _pipeline = pipeline;
        _pipeline.AddModifier(_buffModifier);
    }

    /// <summary>
    /// 클릭으로 지정한 적을 스킬도 먼저 노리도록 전투 매니저를 연결. 연결하지 않으면 항상 가장 가까운 적
    /// </summary>
    public void SetCombatManager(CCombatManager combatManager)
    {
        _combatManager = combatManager;
    }

    public void SetPlayer(GameObject player)
    {
        if (PlayerStatus != null)
        {
            PlayerStatus.OnRevived -= HandlePlayerRevived;
        }

        _player = player;
        PlayerHealable = null;
        PlayerStatus = null;
        _playerStat = null;
        _appliedMaxHpBonus = 0f;
        _appliedAttackSpeedBonus = 0f;

        if (player == null)
        {
            return;
        }

        PlayerHealable = player.GetComponent<IHealable>();
        PlayerStatus = player.GetComponent<CSkillStatusReceiver>();

        if (PlayerStatus == null)
        {
            PlayerStatus = player.AddComponent<CSkillStatusReceiver>();
        }

        PlayerStatus.SetPassiveRevive(_passiveReviveCharges);
        PlayerStatus.OnRevived += HandlePlayerRevived;

        _playerStat = player.GetComponent<CPlayerStat>();
        ApplyPlayerStatPassives();
    }

    /// <summary>
    /// 전투 시작 시 쿨다운과 버프 초기화
    /// </summary>
    public void ResetForBattle()
    {
        BattleId++;
        Array.Clear(_readyTimes, 0, _readyTimes.Length);
        Array.Clear(_cooldownDurations, 0, _cooldownDurations.Length);
        Buffs.Clear();
        RefreshPassives();

        if (PlayerStatus != null)
        {
            PlayerStatus.ResetForStage();
        }

        OnCooldownsReset?.Invoke();
    }
    #endregion

    #region 커스텀 - 버프 시작 / 종료, 회복 알림
    /// <summary>
    /// 회복 효과가 주인공을 회복시킨 뒤 호출. healed는 실제로 늘어난 체력
    /// </summary>
    public void NotifyPlayerHealed(float healed)
    {
        if (healed > 0f)
        {
            OnPlayerHealed?.Invoke(healed);
        }
    }

    /// <summary>
    /// 시간제 버프가 지금 걸려 있는지 (상시 효과는 포함하지 않음)
    /// </summary>
    public bool IsTimedBuffActive(SkillEffectType type)
    {
        switch (type)
        {
            case SkillEffectType.Shield:
                return PlayerStatus != null && PlayerStatus.Shield > 0f;

            case SkillEffectType.Invincible:
                return PlayerStatus != null && PlayerStatus.IsInvincible;

            default:
                return Buffs.IsActive(type);
        }
    }

    /// <summary>
    /// 버프는 시간이 지나면 저절로 끝나므로, 매 프레임 상태를 비교해서 바뀐 순간에만 이벤트를 보냄
    /// </summary>
    private void UpdateBuffEvents()
    {
        for (int i = 0; i < TimedBuffTypes.Length; i++)
        {
            SkillEffectType type = TimedBuffTypes[i];
            bool isActive = IsTimedBuffActive(type);

            if (isActive == _buffActive[i])
            {
                continue;
            }

            _buffActive[i] = isActive;

            if (isActive)
            {
                OnBuffStarted?.Invoke(type);
            }
            else
            {
                OnBuffEnded?.Invoke(type);
            }
        }
    }
    #endregion

    #region 커스텀 (public) - 시전
    public float GetCooldownRemaining(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= _readyTimes.Length)
        {
            return 0f;
        }

        return Mathf.Max(0f, _readyTimes[slotIndex] - Time.time);
    }

    /// <summary>
    /// 마지막 시전 때 적용된 쿨다운 전체 시간 (시전 전이면 0)
    /// </summary>
    public float GetCooldownDuration(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= _cooldownDurations.Length)
        {
            return 0f;
        }

        return _cooldownDurations[slotIndex];
    }

    /// <summary>
    /// 남은 쿨다운 비율 (1 = 방금 시전, 0 = 준비 완료). 쿨다운 게이지 표시용
    /// </summary>
    public float GetCooldownRatio(int slotIndex)
    {
        float duration = GetCooldownDuration(slotIndex);

        if (duration <= 0f)
        {
            return 0f;
        }

        return Mathf.Clamp01(GetCooldownRemaining(slotIndex) / duration);
    }

    /// <summary>
    /// 파티 슬롯의 동료 스킬을 시전. 빈 슬롯 / 스킬 없음 / 쿨다운 중이면 false
    /// </summary>
    public bool TryCastSlot(int slotIndex)
    {
        var party = CPartyManager.Instance;

        if (party == null || !party.Party.IsValidSlot(slotIndex) || GetCooldownRemaining(slotIndex) > 0f)
        {
            return false;
        }

        string id = party.Party.GetSlot(slotIndex);
        var data = string.IsNullOrEmpty(id) ? null : CGameDatabase.Instance.GetCompanion(id);
        var owned = string.IsNullOrEmpty(id) ? null : party.Inventory.Get(id);

        // 상시 효과(오퍼레이터)는 시전하지 않음
        if (data == null || data.skill == null || owned == null || data.skill.isPassive)
        {
            return false;
        }

        // 캠프에서 고른 성급의 효과 하나만 시전 (패시브는 RefreshPassives가 상시 적용)
        if (!CastSelected(data.skill, owned.Star, owned.selectedSkillStar, owned.Level, data.skillGrowthRate, data.upgradeTable))
        {
            return false;
        }

        // 쿨다운은 동료 등급이 높을수록 짧음
        float cooldown = data.SkillCooldown;
        _readyTimes[slotIndex] = Time.time + cooldown;
        _cooldownDurations[slotIndex] = cooldown;
        OnSkillCast?.Invoke(slotIndex, data.skill);

        return true;
    }

    /// <summary>
    /// 슬롯의 동료가 상시 효과(오퍼레이터)인지
    /// </summary>
    public bool IsPassiveSlot(int slotIndex)
    {
        var party = CPartyManager.Instance;

        if (party == null || !party.Party.IsValidSlot(slotIndex) || CGameDatabase.Instance == null)
        {
            return false;
        }

        string id = party.Party.GetSlot(slotIndex);
        var data = string.IsNullOrEmpty(id) ? null : CGameDatabase.Instance.GetCompanion(id);

        return data != null && data.skill != null && data.skill.isPassive;
    }

    /// <summary>
    /// [SK-06] 파티에 편성된 동료의 패시브 효과를 다시 계산
    ///  - 상시 효과 동료(오퍼레이터): 성급까지 해금된 모든 효과
    ///  - 그 외: isPassive로 표시된 성급 효과 (딜러 ★5 스킬 위력 상승, 힐러 ★5 부활). 캠프 스킬 선택과 무관하게 적용
    /// 같은 효과는 가장 높은 성급 수치 사용. 성장 배율은 적용하지 않음
    /// 편성 / 성급 변경, 전투 시작 시 자동 호출
    /// </summary>
    public void RefreshPassives()
    {
        Buffs.ClearPassives();
        _passiveReviveCharges = 0;

        CPartyManager party = CPartyManager.Instance;
        CGameDatabase db = CGameDatabase.Instance;

        if (party != null && db != null)
        {
            for (int i = 0; i < CPartyData.SlotCount; i++)
            {
                string id = party.Party.GetSlot(i);
                CCompanionData data = string.IsNullOrEmpty(id) ? null : db.GetCompanion(id);
                OwnedCompanion owned = string.IsNullOrEmpty(id) ? null : party.Inventory.Get(id);

                if (data == null || data.skill == null || owned == null)
                {
                    continue;
                }

                foreach (StarUnlock unlock in data.skill.GetPassiveUnlocks(owned.Star))
                {
                    ApplyPassive(data.skill, unlock);
                }
            }
        }

        if (PlayerStatus != null)
        {
            PlayerStatus.SetPassiveRevive(_passiveReviveCharges);
        }

        ApplyPlayerStatPassives();
    }

    /// <summary>
    /// 캠프에서 고른 성급의 액티브 효과 하나만 실행 (쿨다운과 무관). 고를 수 있는 효과가 없으면 false
    /// selectedStar가 0이거나 잠겨 있으면 해금된 것 중 가장 높은 성급을 사용
    /// </summary>
    public bool CastSelected(CSkillData skill, int star, int selectedStar, int level, float growthRate, CUpgradeTableData table)
    {
        if (!TryGetCastUnlock(skill, star, selectedStar, out StarUnlock selected))
        {
            return false;
        }

        LastCastUnlock = selected;

        SkillCastContext context = CreateContext(skill, star, level, growthRate, table);

        // 초과 회복 → 쉴드 전환은 회복이 먼저 있어야 동작하므로 같은 스킬의 회복 효과를 함께 실행
        if (selected.effect == SkillEffectType.ConvertMaxHealToShield && skill.TryGetUnlock(SkillEffectType.Heal, star, out StarUnlock heal))
        {
            // 회복 이펙트와 쉴드 전환 이펙트가 겹치면 너무 번잡해서 쉴드 전환 이펙트만 보이게 함 (복사본이라 에셋은 그대로)
            heal.vfx = null;
            ExecuteUnlock(context, heal);
        }

        ExecuteUnlock(context, selected);
        return true;
    }

    /// <summary>
    /// 지금 시전하면 실제로 실행될 효과. 보통 고른 성급의 효과이고,
    /// 디버프 제거(힐러 ★2)는 지울 디버프가 없으면 같은 스킬의 회복(★1)으로 바뀜
    /// </summary>
    public bool TryGetCastUnlock(CSkillData skill, int star, int selectedStar, out StarUnlock unlock)
    {
        if (skill == null || !skill.TryGetSelectedUnlock(star, selectedStar, out unlock))
        {
            unlock = default;
            return false;
        }

        if (unlock.effect == SkillEffectType.DebuffCleanse && !HasPlayerDebuff() && skill.TryGetUnlock(SkillEffectType.Heal, star, out StarUnlock heal))
        {
            unlock = heal;
        }

        return true;
    }

    private bool HasPlayerDebuff()
    {
        return _player != null && _player.TryGetComponent<IDebuffable>(out IDebuffable debuffable) && debuffable.HasDebuff;
    }

    /// <summary>
    /// 쿨다운과 무관하게 스킬 효과를 즉시 실행 (테스트 / 특수 연출용)
    /// 강화 테이블 없이 호출하면 성급 배율은 1.0 (레벨 배율만 적용)
    /// </summary>
    public void Cast(CSkillData skill, int star, int level, float growthRate)
    {
        Cast(skill, star, level, growthRate, null);
    }

    /// <summary>
    /// 쿨다운과 무관하게 스킬 효과를 즉시 실행. 성장 배율 = 레벨 배율 x 강화 테이블의 성급 배율
    /// </summary>
    public void Cast(CSkillData skill, int star, int level, float growthRate, CUpgradeTableData table)
    {
        if (skill == null)
        {
            return;
        }

        SkillCastContext context = CreateContext(skill, star, level, growthRate, table);

        // GetUnlocksUpTo는 에셋 순서를 따르므로 성급 순으로 정렬 (Heal → ConvertMaxHealToShield 순서 보장)
        var unlocks = skill.GetUnlocksUpTo(star);
        unlocks.Sort((a, b) => a.star.CompareTo(b.star));

        if (unlocks.Count == 0)
        {
            Debug.LogWarning($"[SkillSystem] 스킬 '{skill.Id}'에 ★{star}까지 해금된 효과가 없음.");
            return;
        }

        // 같은 효과가 여러 성급에 등록된 경우 한 번만 실행하고, 가장 높은 성급의 수치를 사용
        var order = new List<SkillEffectType>();
        var latest = new Dictionary<SkillEffectType, StarUnlock>();

        foreach (var unlock in unlocks)
        {
            if (!latest.ContainsKey(unlock.effect))
            {
                order.Add(unlock.effect);
            }

            latest[unlock.effect] = unlock;
        }

        // 스킬 위력 증가는 같은 시전의 피해에도 적용되도록 먼저 실행
        if (order.Remove(SkillEffectType.SkillPowerUp))
        {
            order.Insert(0, SkillEffectType.SkillPowerUp);
        }

        foreach (var type in order)
        {
            var effect = CSkillEffectRegistry.Get(type);

            if (effect == null)
            {
                Debug.LogWarning($"[SkillSystem] 실행 로직이 없는 효과: {type}");
                continue;
            }

            context.Unlock = latest[type];
            effect.Execute(context);
        }
    }
    #endregion

    #region 커스텀 (private) - 시전 / 패시브
    private SkillCastContext CreateContext(CSkillData skill, int star, int level, float growthRate, CUpgradeTableData table)
    {
        return new SkillCastContext
        {
            System = this,
            Skill = skill,
            Star = star,
            Level = level,
            GrowthMultiplier = CStatCalculator.GetSkillMultiplier(growthRate, level, star, table),
            Origin = _player != null ? _player.transform.position : transform.position
        };
    }

    private void ExecuteUnlock(SkillCastContext context, StarUnlock unlock)
    {
        ISkillEffect effect = CSkillEffectRegistry.Get(unlock.effect);

        if (effect == null)
        {
            Debug.LogWarning($"[SkillSystem] 실행 로직이 없는 효과: {unlock.effect}");
            return;
        }

        context.Unlock = unlock;
        effect.Execute(context);
    }

    /// <summary>
    /// 패시브 효과 1개 적용. 버프류는 상시 버프로, 부활은 스테이지마다 다시 채워지는 부활 횟수로 반영
    /// </summary>
    private void ApplyPassive(CSkillData skill, StarUnlock unlock)
    {
        float value = !Mathf.Approximately(unlock.value, 0f) ? unlock.value : skill.value;

        switch (unlock.effect)
        {
            case SkillEffectType.Revive:
                int charges = Mathf.Max(1, Mathf.RoundToInt(unlock.value));
                _passiveReviveCharges = Mathf.Max(_passiveReviveCharges, charges);
                SetReviveVfx(unlock);
                break;

            case SkillEffectType.SkillPowerUp:
            case SkillEffectType.AttackUp:
            case SkillEffectType.GoldGainUp:
            case SkillEffectType.MaxHpUp:
            case SkillEffectType.AttackSpeedUp:
                Buffs.SetPassive(unlock.effect, value);
                break;

            default:
                Debug.LogWarning($"[SkillSystem] 패시브로 적용할 수 없는 효과: {unlock.effect} (스킬 '{skill.Id}' ★{unlock.star})");
                break;
        }
    }

    /// <summary>
    /// 오퍼레이터의 최대 체력 / 공격 속도 증가를 주인공 스탯에 반영. 비율을 더하지 않고 통째로 바꾸므로 여러 번 불러도 쌓이지 않음
    /// 전투 시작 뒤에 적용돼도 가득 찬 체력으로 시작하도록, 늘어난 최대 체력만큼 현재 체력도 채움
    /// </summary>
    private void ApplyPlayerStatPassives()
    {
        if (_playerStat == null)
        {
            return;
        }

        float maxHpBonus = Buffs.GetPassiveBonus(SkillEffectType.MaxHpUp);
        float attackSpeedBonus = Buffs.GetPassiveBonus(SkillEffectType.AttackSpeedUp);

        if (Mathf.Approximately(maxHpBonus, _appliedMaxHpBonus) && Mathf.Approximately(attackSpeedBonus, _appliedAttackSpeedBonus))
        {
            return;
        }

        _appliedMaxHpBonus = maxHpBonus;
        _appliedAttackSpeedBonus = attackSpeedBonus;

        float previousMaxHp = _playerStat.FinalStat.MaxHp;
        StatPercentData percent = new StatPercentData { MaxHpPercent = maxHpBonus, AttackSpeedPercent = attackSpeedBonus };
        _playerStat.SetBuffStat(default(CombatStatData), percent);

        float gainedMaxHp = _playerStat.FinalStat.MaxHp - previousMaxHp;

        if (gainedMaxHp > 0f && PlayerHealable != null)
        {
            PlayerHealable.Heal(gainedMaxHp);
        }
    }
    #endregion

    #region 커스텀 (public) - 연출
    /// <summary>
    /// 이펙트를 position에 생성하고 lifetime 뒤 제거 (0 이하면 기본값). prefab이 없으면 null
    /// </summary>
    public GameObject SpawnVfx(GameObject prefab, Vector3 position, float scale = 1f, float lifetime = 0f)
    {
        if (prefab == null)
        {
            return null;
        }

        TrimActiveVfx();

        GameObject vfx = Instantiate(prefab, SnapToGround(position), prefab.transform.rotation);

        if (scale > 0f && !Mathf.Approximately(scale, 1f))
        {
            vfx.transform.localScale = prefab.transform.localScale * scale;
        }

        LimitBrightness(vfx);

        Destroy(vfx, lifetime > 0f ? lifetime : _vfxLifetime);
        _activeVfx.Add(vfx);
        return vfx;
    }

    /// <summary>
    /// 부활이 실제로 발동할 때 재생할 이펙트 지정 (vfx가 비어 있으면 무시)
    /// </summary>
    public void SetReviveVfx(StarUnlock unlock)
    {
        if (unlock.vfx != null)
        {
            _reviveVfx = unlock;
        }
    }

    /// <summary>
    /// 성급 효과에 지정된 이펙트(vfx / vfxScale)를 position에 생성
    /// </summary>
    public GameObject SpawnVfx(StarUnlock unlock, Vector3 position, float lifetime = 0f)
    {
        return SpawnVfx(unlock.vfx, position, unlock.vfxScale, lifetime);
    }

    /// <summary>
    /// 이미 재생 중인 이펙트를 position 아래 바닥으로 옮김 (대상이 바뀐 화살 / 화염구용). 이미 제거된 이펙트면 무시
    /// </summary>
    public void MoveVfx(GameObject vfx, Vector3 position)
    {
        if (vfx != null)
        {
            vfx.transform.position = SnapToGround(position);
        }
    }

    /// <summary>
    /// 재생 중인 이펙트의 방출을 멈추고 곧 제거. 이미 나온 파티클은 수명대로 사라지며, 이미 제거된 이펙트면 무시
    /// </summary>
    public void StopVfx(GameObject vfx)
    {
        if (vfx == null)
        {
            return;
        }

        foreach (ParticleSystem ps in vfx.GetComponentsInChildren<ParticleSystem>())
        {
            ps.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        }

        Destroy(vfx, 1f);
    }

    /// <summary>
    /// 주인공 발밑 바닥에 이펙트를 생성하고 주인공을 따라다니게 함 (주인공이 없으면 CSkillSystem 위치)
    /// </summary>
    public GameObject SpawnVfxOnPlayer(GameObject prefab, float scale = 1f, float lifetime = 0f)
    {
        if (prefab == null)
        {
            return null;
        }

        Vector3 position = _player != null ? _player.transform.position : transform.position;

        GameObject vfx = SpawnVfx(prefab, position, scale, lifetime);

        if (vfx != null && _player != null)
        {
            vfx.transform.SetParent(_player.transform, true);
        }

        return vfx;
    }

    /// <summary>
    /// 성급 효과에 지정된 이펙트(vfx / vfxScale)를 주인공 발밑에 생성
    /// </summary>
    public GameObject SpawnVfxOnPlayer(StarUnlock unlock, float lifetime = 0f)
    {
        return SpawnVfxOnPlayer(unlock.vfx, unlock.vfxScale, lifetime);
    }

    /// <summary>
    /// 카메라 흔들림 요청 (CSkillCameraShake가 받아서 처리). duration이 0이면 흔들림 설정의 지속 시간 사용
    /// </summary>
    public void RequestCameraShake(float strength, float duration = 0f)
    {
        OnCameraShakeRequested?.Invoke(strength, duration);
    }

    private void HandlePlayerRevived()
    {
        SpawnVfxOnPlayer(_reviveVfx);
    }

    /// <summary>
    /// 동시에 재생 중인 이펙트가 _maxActiveVfx개 이상이면 가장 오래된 것부터 방출을 멈추고 곧 제거
    /// (이미 나온 파티클은 수명대로 사라지므로 뚝 끊기지 않음)
    /// </summary>
    private void TrimActiveVfx()
    {
        _activeVfx.RemoveAll(v => v == null);

        while (_activeVfx.Count >= _maxActiveVfx)
        {
            GameObject oldest = _activeVfx[0];
            _activeVfx.RemoveAt(0);
            StopVfx(oldest);
        }
    }

    /// <summary>
    /// position 바로 아래의 바닥 위치. 적 / 주인공 / 트리거는 무시하고, 바닥을 못 찾으면 position 그대로
    /// (주인공 피벗이 몸 가운데에 있어 그대로 쓰면 이펙트가 공중에 뜸)
    /// </summary>
    private Vector3 SnapToGround(Vector3 position)
    {
        const float RayUp = 1.5f;
        const float RayLength = 8f;
        int mask = ~(_enemyLayer.value | _vfxGroundIgnoreLayers.value);
        int count = Physics.RaycastNonAlloc(position + Vector3.up * RayUp, Vector3.down, _groundHits, RayLength, mask, QueryTriggerInteraction.Ignore);

        float bestDistance = float.MaxValue;
        Vector3 best = position;

        for (int i = 0; i < count; i++)
        {
            RaycastHit hit = _groundHits[i];

            if (hit.distance >= bestDistance || (_player != null && hit.transform.IsChildOf(_player.transform)) || hit.collider.GetComponentInParent<IDamageable>() != null)
            {
                continue;
            }

            bestDistance = hit.distance;
            best = hit.point + Vector3.up * 0.02f;
        }

        return best;
    }

    /// <summary>
    /// 이펙트 머티리얼의 HDR 색(_Color / Color_)이 _vfxMaxIntensity보다 밝으면 그 값으로 낮춤
    /// 공유 머티리얼은 건드리지 않고 렌더러별 MaterialPropertyBlock으로 덮어씀
    /// </summary>
    private void LimitBrightness(GameObject vfx)
    {
        if (_vfxMaxIntensity <= 0f)
        {
            return;
        }

        if (_vfxBlock == null)
        {
            _vfxBlock = new MaterialPropertyBlock();
        }

        foreach (ParticleSystemRenderer r in vfx.GetComponentsInChildren<ParticleSystemRenderer>(true))
        {
            Material mat = r.sharedMaterial;

            if (mat == null)
            {
                continue;
            }

            bool changed = false;
            r.GetPropertyBlock(_vfxBlock);
            changed |= ClampColor(mat, ColorId);
            changed |= ClampColor(mat, ColorAltId);

            if (changed)
            {
                r.SetPropertyBlock(_vfxBlock);
            }
        }
    }

    private bool ClampColor(Material mat, int propertyId)
    {
        if (!mat.HasProperty(propertyId))
        {
            return false;
        }

        Color color = mat.GetColor(propertyId);
        float max = Mathf.Max(color.r, Mathf.Max(color.g, color.b));

        if (max <= _vfxMaxIntensity)
        {
            return false;
        }

        float k = _vfxMaxIntensity / max;
        _vfxBlock.SetColor(propertyId, new Color(color.r * k, color.g * k, color.b * k, color.a));
        return true;
    }
    #endregion

    #region 커스텀 (public) - 효과에서 쓰는 도우미
    /// <summary>
    /// 파괴된 오브젝트(유니티 null)까지 걸러낸 생존 확인
    /// </summary>
    public static bool IsValid(IDamageable target)
    {
        if (target == null || (target is UnityEngine.Object obj && obj == null))
        {
            return false;
        }

        return target.IsAlive;
    }

    /// <summary>
    /// 범위 안의 살아 있는 적을 찾는다. (중복 콜라이더 제거)
    /// </summary>
    public void FindEnemies(Vector3 center, float radius, List<IDamageable> results)
    {
        results.Clear();
        _dedupe.Clear();

        int count = Physics.OverlapSphereNonAlloc(center, radius, _overlapBuffer, _enemyLayer, QueryTriggerInteraction.Collide);

        for (int i = 0; i < count; i++)
        {
            var target = _overlapBuffer[i].GetComponentInParent<IDamageable>();

            if (IsValid(target) && _dedupe.Add(target))
            {
                results.Add(target);
            }
        }
    }

    /// <summary>
    /// 스킬이 노릴 적. 클릭으로 지정한 적(CCombatManager.PriorityTarget)이 범위 안에 있으면 그 적, 없으면 가장 가까운 적
    /// </summary>
    public IDamageable FindSkillTarget(Vector3 center, float radius)
    {
        if (_combatManager != null && _combatManager.HasPriorityTarget)
        {
            // 가장 가까운 적을 찾을 때와 같은 범위 판정(콜라이더 기준)을 쓴다
            List<IDamageable> list = new List<IDamageable>();
            FindEnemies(center, radius, list);

            IDamageable priorityTarget = _combatManager.PriorityTarget;

            if (list.Contains(priorityTarget))
            {
                return priorityTarget;
            }
        }

        return FindNearestEnemy(center, radius);
    }

    /// <summary>
    /// 기준점에서 가장 가까운 적 (exclude에 포함된 적 제외)
    /// </summary>
    public IDamageable FindNearestEnemy(Vector3 center, float radius, ICollection<IDamageable> exclude = null)
    {
        var list = new List<IDamageable>();
        FindEnemies(center, radius, list);

        IDamageable nearest = null;
        float best = float.MaxValue;

        foreach (var e in list)
        {
            if (exclude != null && exclude.Contains(e))
            {
                continue;
            }

            float d = (e.Transform.position - center).sqrMagnitude;

            if (d < best)
            {
                best = d;
                nearest = e;
            }
        }

        return nearest;
    }

    /// <summary>
    /// 공용 데미지 파이프라인으로 스킬 피해를 적용
    /// </summary>
    public void DealDamage(IDamageable target, float amount, EDamageSourceType sourceType)
    {
        if (!IsValid(target) || amount <= 0f)
        {
            return;
        }

        var context = new DamageContext
        {
            Attacker = _player != null ? _player : gameObject,
            Target = target,
            SourceType = sourceType,
            Tags = EDamageTag.CanCrit,
            BaseDamage = amount,
            DamageMultiplier = 1f,
            CritChance = critChance,
            CritDamageMultiplier = critDamageMultiplier,
            HitPoint = target.Transform.position
        };

        _pipeline.Execute(ref context);
    }

    /// <summary>
    /// 넉백 / 끌어당김. _knockbackDuration 동안 미끄러지듯 이동하고, 적 스폰 위치보다 뒤로는 밀려나지 않는다. IStatusEffectTarget이 없으면 Rigidbody에 힘을 가한다.
    /// </summary>
    public void Push(IDamageable target, Vector3 direction, float force)
    {
        if (!IsValid(target))
        {
            return;
        }

        direction.y = 0f;

        if (direction.sqrMagnitude < 0.0001f)
        {
            return;
        }

        direction.Normalize();

        var status = target.Transform.GetComponentInParent<IStatusEffectTarget>();

        if (status != null)
        {
            StartCoroutine(PushOverTime(target, status, direction, force));
            return;
        }

        var rb = target.Transform.GetComponentInParent<Rigidbody>();

        if (rb != null && !rb.isKinematic)
        {
            rb.AddForce(direction * force, ForceMode.Impulse);
        }
    }

    /// <summary>
    /// 밀어내는 거리를 프레임마다 나눠 적용 (처음에 빠르고 끝에서 느려짐). 적이 죽거나 다음 전투가 시작되면 중단
    /// </summary>
    private IEnumerator PushOverTime(IDamageable target, IStatusEffectTarget status, Vector3 direction, float distance)
    {
        int battleId = BattleId;
        float elapsed = 0f;
        float movedRatio = 0f;

        while (movedRatio < 1f && BattleId == battleId && IsValid(target))
        {
            elapsed += Time.deltaTime;

            float t = _knockbackDuration > 0f ? Mathf.Clamp01(elapsed / _knockbackDuration) : 1f;
            float ratio = 1f - (1f - t) * (1f - t);
            float step = LimitPushDistance(target.Transform.position, direction, distance * (ratio - movedRatio));
            movedRatio = ratio;

            if (step > 0f)
            {
                status.ApplyKnockback(direction, step);
            }

            yield return null;
        }
    }

    /// <summary>
    /// 밀치기 방향. 옆벽 너머로 나가지 않도록 주인공 → 적 스폰 위치 방향으로 곧게 밀고, 스폰 위치를 모르면 주인공 반대쪽
    /// </summary>
    public Vector3 GetKnockbackDirection(Vector3 targetPosition)
    {
        Vector3 origin = _player != null ? _player.transform.position : transform.position;

        return _enemySpawnPoint != null ? _enemySpawnPoint.position - origin : targetPosition - origin;
    }

    private void FindEnemySpawnPoint()
    {
        if (_enemySpawnPoint != null)
        {
            return;
        }

        GameObject spawnPoint = GameObject.Find(EnemySpawnPointName);

        if (spawnPoint != null)
        {
            _enemySpawnPoint = spawnPoint.transform;
        }
    }

    /// <summary>
    /// 밀려난 뒤 적 스폰 위치를 넘지 않도록 거리를 줄임 (주인공 → 스폰 위치 방향 기준)
    /// 이미 스폰 위치보다 뒤에 있는 적은 0 (당겨 오지 않음)
    /// </summary>
    private float LimitPushDistance(Vector3 position, Vector3 direction, float distance)
    {
        if (_enemySpawnPoint == null || _player == null)
        {
            return distance;
        }

        Vector3 axis = _enemySpawnPoint.position - _player.transform.position;
        axis.y = 0f;
        axis.Normalize();

        float axisRatio = Vector3.Dot(direction, axis);

        if (axisRatio <= 0.0001f)
        {
            return distance;
        }

        float remaining = Vector3.Dot(_enemySpawnPoint.position - position, axis);

        return Mathf.Clamp(remaining / axisRatio, 0f, distance);
    }

    public void Stun(IDamageable target, float duration)
    {
        if (!IsValid(target))
        {
            return;
        }

        var status = target.Transform.GetComponentInParent<IStatusEffectTarget>();

        if (status != null && status.IsAlive)
        {
            status.ApplyStun(duration);
        }
    }

    /// <summary>
    /// 대상의 이동속도를 duration 동안 ratio만큼 감소 (ISlowable을 구현한 적만)
    /// </summary>
    public void Slow(IDamageable target, float ratio, float duration)
    {
        if (!IsValid(target) || ratio <= 0f || duration <= 0f)
        {
            return;
        }

        var slowable = target.Transform.GetComponentInParent<ISlowable>();

        if (slowable != null)
        {
            slowable.ApplySlow(ratio, duration);
        }
    }
    #endregion
}
