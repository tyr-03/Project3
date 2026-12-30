using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// [SK-01] 방치형 자동 시전. 파티 슬롯 순서대로 쿨다운이 끝난 동료 스킬을 자동으로 시전
/// 연동 방법
///  - CSkillSystem과 같은 씬에 두면 동작 (같은 오브젝트에 붙여도 됨)
///  - 전투 매니저: 전투 시작 시 BeginBattle(), 종료 시 EndBattle() 호출 (호출하지 않아도 autoCastOnStart가 켜져 있으면 바로 자동 시전 시작)
///  - 자동 시전 토글 UI: SetAutoCast(bool), IsAutoCasting, OnAutoCastChanged(bool) 구독으로 표시 갱신
///  - 적 감지: 사거리(CSkillData.range)가 있는 스킬은 그 사거리 안에 적이 있을 때만 시전 (헛방으로 쿨다운 낭비 방지)
///    사거리가 0인 스킬(힐 등)은 Enemy Detect Radius 안에 적이 있으면 시전
///  - 회복: 선택한 효과가 Heal이면 주인공 체력이 100% 미만일 때만 시전. 가득 차 있으면 쿨다운을 쓰지 않고 준비 상태로 대기
///    (초과 회복 → 쉴드 전환은 체력이 가득 찼을 때도 쉴드를 주는 효과이므로 그대로 시전)
///    힐러 ★2 디버프 제거도 지울 디버프가 없으면 회복으로 시전되므로 같은 규칙을 적용
///  - 밀치기: 선택한 효과가 Knockback이면 사거리 안에 밀쳐낼 수 있는 적(아머가 없는 적)이 있을 때만 시전
/// </summary>
public class CCompanionAutoCaster : MonoBehaviour
{
    #region 인스펙터
    [Header("자동 시전")]
    [SerializeField] private bool _autoCastOnStart = true;

    [Tooltip("같은 프레임에 여러 스킬이 몰리지 않도록 두는 시전 간 최소 간격 (초)")]
    [SerializeField] private float _castInterval = 0.3f;

    [Header("적 감지")]
    [Tooltip("켜면 주변에 적이 있을 때만 시전 (적이 없을 때 쿨다운 낭비 방지)")]
    [SerializeField] private bool _requireEnemyNearby = true;
    [Tooltip("사거리가 없는 스킬(CSkillData.range = 0, 힐 등)의 시전 조건 거리. 사거리가 있는 스킬은 스킬 사거리를 사용")]
    [SerializeField] private float _enemyDetectRadius = 15f;
    #endregion

    #region 내부 변수
    private readonly List<IDamageable> _enemyBuffer = new List<IDamageable>();
    private float _nextCastTime;
    private int _nextSlot;
    #endregion

    #region 프로퍼티
    public bool IsAutoCasting { get; private set; }
    #endregion

    #region 이벤트
    // 자동 시전 상태가 실제로 바뀌었을 때 호출 (바뀐 뒤 상태). 정식 HUD(CCombatControlBar)의 AUTO 표시 갱신용
    public event Action<bool> OnAutoCastChanged;
    #endregion

    #region 이벤트 함수
    private void Start()
    {
        ApplyAutoCast(_autoCastOnStart);
    }

    private void Update()
    {
        if (!IsAutoCasting || Time.time < _nextCastTime)
        {
            return;
        }

        CSkillSystem skillSystem = CSkillSystem.Instance;

        if (skillSystem == null || CPartyManager.Instance == null || !CanCast(skillSystem))
        {
            return;
        }

        // 직전에 시전한 슬롯 다음부터 한 바퀴 돌며 준비된 스킬 하나만 시전 (슬롯 순서 유지)
        for (int i = 0; i < CPartyData.SlotCount; i++)
        {
            int slot = (_nextSlot + i) % CPartyData.SlotCount;

            // 사거리 안에 적이 없는 스킬은 건너뛰고 다음 슬롯 확인 (쿨다운 유지)
            if (!HasTargetInRange(skillSystem, slot))
            {
                continue;
            }

            // 체력이 가득 차 있으면 회복 스킬은 대기
            if (IsHealUnneeded(skillSystem, slot))
            {
                continue;
            }

            // 밀쳐낼 적이 없으면(모두 아머 보유) 밀치기는 대기
            if (IsKnockbackUnneeded(skillSystem, slot))
            {
                continue;
            }

            if (skillSystem.TryCastSlot(slot))
            {
                _nextSlot = (slot + 1) % CPartyData.SlotCount;
                _nextCastTime = Time.time + _castInterval;
                return;
            }
        }
    }
    #endregion

    #region 커스텀 (public)
    public void SetAutoCast(bool enabled)
    {
        ApplyAutoCast(enabled);
    }

    /// <summary>
    /// 전투 시작: 쿨다운/버프 초기화, 파티 편성 잠금, 자동 시전 시작
    /// </summary>
    public void BeginBattle()
    {
        CSkillSystem.Instance?.ResetForBattle();
        CPartyManager.Instance?.SetLocked(true);

        _nextSlot = 0;
        _nextCastTime = 0f;
        ApplyAutoCast(true);
    }

    /// <summary>
    /// 전투 종료: 자동 시전 중지, 파티 편성 잠금 해제
    /// </summary>
    public void EndBattle()
    {
        ApplyAutoCast(false);
        CPartyManager.Instance?.SetLocked(false);
    }
    #endregion

    #region 커스텀 (private)
    /// <summary>
    /// 자동 시전 상태를 바꾸고, 실제로 바뀐 경우에만 OnAutoCastChanged로 알림
    /// </summary>
    private void ApplyAutoCast(bool enabled)
    {
        if (IsAutoCasting == enabled)
        {
            return;
        }

        IsAutoCasting = enabled;
        OnAutoCastChanged?.Invoke(enabled);
    }

    private bool CanCast(CSkillSystem skillSystem)
    {
        // 주인공이 쓰러졌으면 시전하지 않음
        IHealable player = skillSystem.PlayerHealable;

        if (player != null && !(player is UnityEngine.Object obj && obj == null) && !player.IsAlive)
        {
            return false;
        }

        if (!_requireEnemyNearby)
        {
            return true;
        }

        // 가장 넓은 감지 범위에도 적이 없으면 슬롯을 볼 필요 없음
        return HasEnemyWithin(skillSystem, _enemyDetectRadius);
    }

    /// <summary>
    /// 슬롯 스킬의 시전 거리 안에 적이 있는지. 사거리가 있으면 스킬 사거리, 없으면 _enemyDetectRadius
    /// (스킬 효과의 기준점과 같은 주인공 위치 기준)
    /// </summary>
    private bool HasTargetInRange(CSkillSystem skillSystem, int slot)
    {
        if (!_requireEnemyNearby)
        {
            return true;
        }

        CSkillData skill = GetSlotSkill(slot);

        if (skill == null || skill.range <= 0f)
        {
            return HasEnemyWithin(skillSystem, _enemyDetectRadius);
        }

        return HasEnemyWithin(skillSystem, skill.range);
    }

    private bool HasEnemyWithin(CSkillSystem skillSystem, float radius)
    {
        Vector3 center = skillSystem.Player != null ? skillSystem.Player.transform.position : skillSystem.transform.position;
        skillSystem.FindEnemies(center, radius, _enemyBuffer);

        return _enemyBuffer.Count > 0;
    }

    /// <summary>
    /// 슬롯에서 시전할 효과가 회복인데 주인공 체력이 이미 가득 차 있는지
    /// </summary>
    private static bool IsHealUnneeded(CSkillSystem skillSystem, int slot)
    {
        IHealable player = skillSystem.PlayerHealable;

        if (player == null || player.CurrentHp < player.MaxHp)
        {
            return false;
        }

        return IsCastEffect(skillSystem, slot, SkillEffectType.Heal);
    }

    /// <summary>
    /// 슬롯에서 시전할 효과가 밀치기인데 사거리 안에 밀쳐낼 수 있는 적이 없는지
    /// </summary>
    private bool IsKnockbackUnneeded(CSkillSystem skillSystem, int slot)
    {
        if (!_requireEnemyNearby || !IsCastEffect(skillSystem, slot, SkillEffectType.Knockback))
        {
            return false;
        }

        CSkillData skill = GetSlotSkill(slot);
        float range = skill.range > 0f ? skill.range : skillSystem.DefaultRange;
        Vector3 center = skillSystem.Player != null ? skillSystem.Player.transform.position : skillSystem.transform.position;
        skillSystem.FindEnemies(center, range, _enemyBuffer);

        return !_enemyBuffer.Exists(CKnockbackEffect.CanPush);
    }

    /// <summary>
    /// 슬롯에서 지금 시전하면 실행될 효과가 effect인지
    /// </summary>
    private static bool IsCastEffect(CSkillSystem skillSystem, int slot, SkillEffectType effect)
    {
        CSkillData skill = GetSlotSkill(slot);

        if (skill == null)
        {
            return false;
        }

        CPartyManager party = CPartyManager.Instance;
        OwnedCompanion owned = party.Inventory.Get(party.Party.GetSlot(slot));

        return owned != null
            && skillSystem.TryGetCastUnlock(skill, owned.Star, owned.selectedSkillStar, out StarUnlock unlock)
            && unlock.effect == effect;
    }

    private static CSkillData GetSlotSkill(int slot)
    {
        CPartyManager party = CPartyManager.Instance;

        if (party == null || CGameDatabase.Instance == null || !party.Party.IsValidSlot(slot))
        {
            return null;
        }

        string id = party.Party.GetSlot(slot);
        CCompanionData data = string.IsNullOrEmpty(id) ? null : CGameDatabase.Instance.GetCompanion(id);

        return data != null ? data.skill : null;
    }
    #endregion
}
