using System;
using System.Collections.Generic;
using UnityEngine;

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

    [Header("데이터에 값이 0일 때 쓰는 기본값")]
    [SerializeField] private float _defaultDuration = 3f;
    [SerializeField] private float _defaultRange = 5f;
    [SerializeField] private float _defaultForce = 8f;
    [SerializeField, Range(0f, 0.9f)] private float _defaultSlowRatio = 0.4f;

    [Header("스킬 피해 치명타 (주인공 스탯 연동 전 임시값)")]
    [Range(0f, 1f)] public float critChance = 0f;
    public float critDamageMultiplier = 1.5f;

    [Header("딜러 스킬")]
    [SerializeField] private float _fireballSpeed = 15f;
    [SerializeField] private float _fireballExplosionRadius = 2.5f;
    [SerializeField] private float _windFieldTickInterval = 0.5f;
    [SerializeField] private int _defaultLightningChains = 3;
    [SerializeField] private float _lightningChainRange = 4f;

    [Header("연출 (선택)")]
    public GameObject fireballVfx;
    public GameObject windFieldVfx;
    #endregion

    #region 내부 변수
    private readonly Collider[] _overlapBuffer = new Collider[64];
    private readonly HashSet<IDamageable> _dedupe = new HashSet<IDamageable>();
    private readonly float[] _readyTimes = new float[CPartyData.SlotCount];
    private readonly float[] _cooldownDurations = new float[CPartyData.SlotCount]; // 마지막 시전 시 적용된 쿨다운 (게이지 비율 계산용)

    private CDamagePipeline _pipeline;
    private CSkillBuffDamageModifier _buffModifier;
    private int _passiveReviveCharges;  // 힐러 ★5 패시브 부활 횟수 (RefreshPassives가 계산)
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
    #endregion

    #region 프로퍼티
    public CSkillBuffManager Buffs { get; } = new CSkillBuffManager();
    public CDamagePipeline Pipeline => _pipeline;

    public GameObject Player => _player;
    public IHealable PlayerHealable { get; private set; }
    private CPartyManager _boundParty;
    public CSkillStatusReceiver PlayerStatus { get; private set; }

    public float DefaultDuration => _defaultDuration;
    public float DefaultRange => _defaultRange;
    public float DefaultForce => _defaultForce;
    public float DefaultSlowRatio => _defaultSlowRatio;
    public float FireballSpeed => _fireballSpeed;
    public float FireballExplosionRadius => _fireballExplosionRadius;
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
    }

    private void OnDestroy()
    {
        if (_boundParty != null)
        {
            _boundParty.Party.OnChanged -= RefreshPassives;
            _boundParty.Inventory.OnChanged -= RefreshPassives;
            _boundParty = null;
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

    public void SetPlayer(GameObject player)
    {
        _player = player;
        PlayerHealable = null;
        PlayerStatus = null;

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
    }

    /// <summary>
    /// 전투 시작 시 쿨다운과 버프 초기화
    /// </summary>
    public void ResetForBattle()
    {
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

        _readyTimes[slotIndex] = Time.time + data.skill.cooldown;
        _cooldownDurations[slotIndex] = data.skill.cooldown;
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
    }

    /// <summary>
    /// 캠프에서 고른 성급의 액티브 효과 하나만 실행 (쿨다운과 무관). 고를 수 있는 효과가 없으면 false
    /// selectedStar가 0이거나 잠겨 있으면 해금된 것 중 가장 높은 성급을 사용
    /// </summary>
    public bool CastSelected(CSkillData skill, int star, int selectedStar, int level, float growthRate, CUpgradeTableData table)
    {
        if (skill == null || !skill.TryGetSelectedUnlock(star, selectedStar, out StarUnlock selected))
        {
            return false;
        }

        SkillCastContext context = CreateContext(skill, star, level, growthRate, table);

        // 초과 회복 → 쉴드 전환은 회복이 먼저 있어야 동작하므로 같은 스킬의 회복 효과를 함께 실행
        if (selected.effect == SkillEffectType.ConvertMaxHealToShield && skill.TryGetUnlock(SkillEffectType.Heal, star, out StarUnlock heal))
        {
            ExecuteUnlock(context, heal);
        }

        ExecuteUnlock(context, selected);
        return true;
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
                break;

            case SkillEffectType.SkillPowerUp:
            case SkillEffectType.AttackUp:
            case SkillEffectType.GoldGainUp:
            case SkillEffectType.DropRateUp:
                Buffs.SetPassive(unlock.effect, value);
                break;

            default:
                Debug.LogWarning($"[SkillSystem] 패시브로 적용할 수 없는 효과: {unlock.effect} (스킬 '{skill.Id}' ★{unlock.star})");
                break;
        }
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
    /// 넉백 / 끌어당김. IStatusEffectTarget이 없으면 Rigidbody에 힘을 가한다.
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
            if (status.IsAlive)
            {
                status.ApplyKnockback(direction, force);
            }
            return;
        }

        var rb = target.Transform.GetComponentInParent<Rigidbody>();

        if (rb != null && !rb.isKinematic)
        {
            rb.AddForce(direction * force, ForceMode.Impulse);
        }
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
