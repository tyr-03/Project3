using System;
using UnityEngine;

public enum ESkillSlotCastResult
{
    Success,
    NotReady,   // CSkillSystem / CPartyManager 가 씬에 없음
    InvalidSlot,
    Empty,      // 빈 슬롯 또는 스킬이 없는 동료
    OnCooldown,
    Passive,    // 상시 효과 동료 (오퍼레이터). 시전하지 않음
    Failed      // 그 외 (시전 불가 상태 등)
}

/// <summary>
/// 스킬 슬롯 1칸의 표시용 정보. 빈 슬롯이면 Companion / Skill이 null
/// </summary>
public struct SkillSlotInfo
{
    public int Index;
    public CCompanionData Companion;
    public CSkillData Skill;
    public int Star;
    public int Level;

    public bool IsEmpty => Companion == null || Skill == null;

    /// <summary>
    /// 상시 효과 동료 (오퍼레이터). 쿨타임 없이 "상시"로 표시
    /// </summary>
    public bool IsPassive => !IsEmpty && Skill.isPassive;
}

/// <summary>
/// [SK-01, SK-02] 전투 하단 스킬 슬롯 4칸과 파티 편성 / 쿨다운을 연결하는 컨트롤러 (UI 없음)
/// 스킬 슬롯 UI는 이 컨트롤러만 보면 된다.
/// 연동 방법
///  - 슬롯 표시: GetSlot(index) → 아이콘(Companion.icon), 이름(Skill.displayName) 등. 편성이 바뀌면 OnSlotsChanged
///  - 쿨다운 게이지: 매 프레임 GetCooldownRatio(index) (1 = 방금 시전, 0 = 준비 완료), 남은 초는 GetCooldownRemaining(index)
///  - 버튼 클릭: RequestCast(index) → 결과(ESkillSlotCastResult)로 실패 연출 가능
///  - 연출용 이벤트: OnSlotCast(시전, 자동 시전 포함), OnSlotReady(쿨다운 종료), OnCastFailed(수동 시전 실패)
///  - 숫자키 1~4: 정식 HUD(CSkillSlotBar)가 CCombatInputHandler.OnSkill로 받아 RequestCast(0~3) 호출
///    이 컨트롤러의 레거시 숫자키 처리(_useHotkeys)는 기본 꺼짐. HUD 없는 테스트 씬에서만 인스펙터로 켜서 사용
/// </summary>
public class CSkillSlotController : MonoBehaviour
{
    #region 싱글톤
    public static CSkillSlotController Instance { get; private set; }
    #endregion

    #region 인스펙터
    [Tooltip("[테스트용] 숫자키 1~4로 슬롯 1~4 스킬 시전. 정식 HUD(CSkillSlotBar)가 있으면 꺼 둔다 (중복 시전 방지)")]
    [SerializeField] private bool _useHotkeys = false;
    #endregion

    #region 내부 변수
    private static readonly KeyCode[] SlotHotkeys = { KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4 };

    private readonly SkillSlotInfo[] _slots = new SkillSlotInfo[CPartyData.SlotCount];
    private readonly bool[] _wasCoolingDown = new bool[CPartyData.SlotCount];

    private CSkillSystem _boundSkillSystem;
    private CPartyManager _boundParty;
    #endregion

    #region 이벤트
    /// <summary>
    /// 편성 / 성급 / 레벨이 바뀌어 슬롯 표시를 다시 그려야 할 때
    /// </summary>
    public event Action OnSlotsChanged;

    /// <summary>
    /// (슬롯 번호, 스킬) 슬롯 스킬이 시전됨 (버튼 / 자동 시전 모두)
    /// </summary>
    public event Action<int, CSkillData> OnSlotCast;

    /// <summary>
    /// (슬롯 번호) 쿨다운이 끝나 다시 시전 가능해짐
    /// </summary>
    public event Action<int> OnSlotReady;

    /// <summary>
    /// (슬롯 번호, 실패 사유) RequestCast 실패
    /// </summary>
    public event Action<int, ESkillSlotCastResult> OnCastFailed;
    #endregion

    #region 프로퍼티
    public int SlotCount => CPartyData.SlotCount;

    public bool UseHotkeys
    {
        get => _useHotkeys;
        set => _useHotkeys = value;
    }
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
    }

    private void Start()
    {
        TryBind();
        Refresh();
    }

    private void Update()
    {
        // 씬 로드 순서에 따라 매니저가 늦게 생길 수 있어 바인딩을 계속 확인
        if (!ReferenceEquals(_boundSkillSystem, CSkillSystem.Instance) || !ReferenceEquals(_boundParty, CPartyManager.Instance))
        {
            TryBind();
            Refresh();
        }

        HandleHotkeys();

        var skillSystem = _boundSkillSystem;

        if (skillSystem == null)
        {
            return;
        }

        for (int i = 0; i < _wasCoolingDown.Length; i++)
        {
            bool coolingDown = skillSystem.GetCooldownRemaining(i) > 0f;

            if (_wasCoolingDown[i] && !coolingDown)
            {
                OnSlotReady?.Invoke(i);
            }

            _wasCoolingDown[i] = coolingDown;
        }
    }

    private void OnDestroy()
    {
        Unbind();

        if (Instance == this)
        {
            Instance = null;
        }
    }
    #endregion

    #region 커스텀 (public) - 조회
    public SkillSlotInfo GetSlot(int index)
    {
        if (index < 0 || index >= _slots.Length)
        {
            return new SkillSlotInfo { Index = index };
        }

        return _slots[index];
    }

    public float GetCooldownRemaining(int index)
    {
        return _boundSkillSystem != null ? _boundSkillSystem.GetCooldownRemaining(index) : 0f;
    }

    /// <summary>
    /// 남은 쿨다운 비율 (1 = 방금 시전, 0 = 준비 완료)
    /// </summary>
    public float GetCooldownRatio(int index)
    {
        return _boundSkillSystem != null ? _boundSkillSystem.GetCooldownRatio(index) : 0f;
    }

    public bool IsReady(int index)
    {
        var slot = GetSlot(index);
        return !slot.IsEmpty && !slot.IsPassive && GetCooldownRemaining(index) <= 0f;
    }
    #endregion

    #region 커스텀 (public) - 시전
    /// <summary>
    /// 스킬 버튼에서 호출. 실패하면 OnCastFailed도 함께 호출된다.
    /// </summary>
    public ESkillSlotCastResult RequestCast(int index)
    {
        var result = CheckCast(index);

        if (result == ESkillSlotCastResult.Success && !_boundSkillSystem.TryCastSlot(index))
        {
            result = ESkillSlotCastResult.Failed;
        }

        if (result != ESkillSlotCastResult.Success)
        {
            OnCastFailed?.Invoke(index, result);
        }

        return result;
    }

    /// <summary>
    /// 슬롯 정보를 파티 편성 기준으로 다시 만든다. (편성 변경 시 자동 호출)
    /// </summary>
    public void Refresh()
    {
        var party = _boundParty;
        var db = CGameDatabase.Instance;

        for (int i = 0; i < _slots.Length; i++)
        {
            var info = new SkillSlotInfo { Index = i };
            string id = party != null ? party.Party.GetSlot(i) : null;

            if (!string.IsNullOrEmpty(id) && db != null)
            {
                info.Companion = db.GetCompanion(id);
                info.Skill = info.Companion != null ? info.Companion.skill : null;

                var owned = party.Inventory.Get(id);

                if (owned != null)
                {
                    info.Star = owned.Star;
                    info.Level = owned.Level;
                }
            }

            _slots[i] = info;
        }

        OnSlotsChanged?.Invoke();
    }
    #endregion

    #region 커스텀 (private)
    private void HandleHotkeys()
    {
        if (!_useHotkeys)
        {
            return;
        }

        for (int i = 0; i < SlotHotkeys.Length && i < _slots.Length; i++)
        {
            if (Input.GetKeyDown(SlotHotkeys[i]))
            {
                RequestCast(i);
            }
        }
    }

    private ESkillSlotCastResult CheckCast(int index)
    {
        if (_boundSkillSystem == null || _boundParty == null)
        {
            return ESkillSlotCastResult.NotReady;
        }

        if (index < 0 || index >= _slots.Length)
        {
            return ESkillSlotCastResult.InvalidSlot;
        }

        if (_slots[index].IsEmpty)
        {
            return ESkillSlotCastResult.Empty;
        }

        if (_slots[index].IsPassive)
        {
            return ESkillSlotCastResult.Passive;
        }

        if (_boundSkillSystem.GetCooldownRemaining(index) > 0f)
        {
            return ESkillSlotCastResult.OnCooldown;
        }

        return ESkillSlotCastResult.Success;
    }

    private void TryBind()
    {
        Unbind();

        _boundSkillSystem = CSkillSystem.Instance;
        _boundParty = CPartyManager.Instance;

        if (_boundSkillSystem != null)
        {
            _boundSkillSystem.OnSkillCast += HandleSkillCast;
            _boundSkillSystem.OnCooldownsReset += HandleCooldownsReset;
        }

        if (_boundParty != null)
        {
            _boundParty.Party.OnChanged += Refresh;
            _boundParty.Inventory.OnChanged += Refresh;
        }
    }

    private void Unbind()
    {
        if (_boundSkillSystem != null)
        {
            _boundSkillSystem.OnSkillCast -= HandleSkillCast;
            _boundSkillSystem.OnCooldownsReset -= HandleCooldownsReset;
        }

        if (_boundParty != null)
        {
            _boundParty.Party.OnChanged -= Refresh;
            _boundParty.Inventory.OnChanged -= Refresh;
        }

        _boundSkillSystem = null;
        _boundParty = null;
    }

    private void HandleSkillCast(int slotIndex, CSkillData skill)
    {
        // 슬롯 없이 직접 시전(-1)은 슬롯 UI와 무관
        if (slotIndex < 0)
        {
            return;
        }

        _wasCoolingDown[slotIndex] = true;
        OnSlotCast?.Invoke(slotIndex, skill);
    }

    private void HandleCooldownsReset()
    {
        for (int i = 0; i < _wasCoolingDown.Length; i++)
        {
            if (_wasCoolingDown[i])
            {
                _wasCoolingDown[i] = false;
                OnSlotReady?.Invoke(i);
            }
        }
    }
    #endregion
}
