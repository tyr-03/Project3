using System;
using UnityEngine;

#region 상세 설명
/*
- 편성이 바뀌면(OnSlotsChanged) 칸을 다시 그리고, 쿨타임은 매 프레임 GetCooldownRatio와 GetCooldownRemaining으로 그린다.
- 칸 클릭과 Gameplay 맵의 Slot1~4 입력은 모두 RequestCast(번호)로 보낸다.
- 동료는 1~4명이라 빈 칸이 생길 수 있다. 빈 칸은 흐리게 그리고(CSkillSlotView), 클릭·키 입력은 무시한다.
  파티 편성은 캠프에서 하므로 전투 중 빈 칸을 눌러 편성 화면을 열지는 않는다.
- CSkillSlotController에 레거시 Input 단축키 처리(_useHotkeys)가 따로 있어 Slot1~4 입력과 겹친다.
  _disableLegacyHotkeys를 켜 두면 UseHotkeys를 꺼서 입력을 이 스크립트 한 곳에서만 처리한다.
  스킬 키 입력은 UI(이 스크립트)가 받고 UseHotkeys는 끈다.
- 칸의 스킬 그림은 지금 쓰는 성급의 스킬 그림이다. 고르는 규칙은 편성 화면과 같은 CUIArtData.GetSlotSkillIcon에 있다.
*/
#endregion
/// <summary>
/// 전투 HUD 왼쪽 아래 스킬 칸 4개를 팀원의 CSkillSlotController와 이어 준다. (표시, 클릭·키 입력 → 스킬 사용)
/// 사용 방법
///  - CombatHUD 프리팹에 있고 칸 4개(CSkillSlotView)를 연결한다. 스킬 쪽은 CSkillSlotController.Instance를 스스로 찾는다.
///  - 다른 코드에서 부를 것은 없다. 스킬 사용은 CSkillSlotController.RequestCast로 보낸다.
/// </summary>
public class CSkillSlotBar : MonoBehaviour
{
    #region 인스펙터
    [Tooltip("스킬 칸 1 ~ 4 순서대로 연결")]
    [SerializeField] private CSkillSlotView[] _slotViews;
    [Tooltip("AUTO 상태를 읽어 칸에 넘긴다. (켜지면 테두리에 도는 빛, 꺼지면 준비된 칸 강조)")]
    [SerializeField] private CCombatControlBar _controlBar;
    [SerializeField] private bool _disableLegacyHotkeys = true;

    [SerializeField] private CUIArtData _art;
    #endregion

    #region 내부 변수
    private CSkillSlotController _controller;   // 지금 구독 중인 스킬 슬롯 컨트롤러 (없으면 null)
    private bool _isStarted;                     // Start가 불렸는지 (구독 시점 판단용)
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_slotViews == null || _slotViews.Length == 0 || Array.IndexOf(_slotViews, null) >= 0
            || _controlBar == null || _art == null)
        {
            Debug.LogError("[SkillSlotBar] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        // 자식 버튼이라 한 번만 등록
        for (int i = 0; i < _slotViews.Length; i++)
        {
            // i를 그대로 쓰면 모든 버튼이 반복이 끝난 뒤의 값을 쓰므로 칸마다 복사
            int index = i;
            _slotViews[i].Button.onClick.AddListener(() => RequestCast(index));
        }
    }

    private void Start()
    {
        // 싱글톤들의 Awake가 끝난 뒤 구독
        _isStarted = true;
        Subscribe();
    }

    private void OnEnable()
    {
        if (_isStarted)
        {
            Subscribe();
        }
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void Update()
    {
        // 컨트롤러가 늦게 생기거나 바뀌면 다시 구독
        if (_controller != CSkillSlotController.Instance)
        {
            Unsubscribe();
            Subscribe();
        }

        if (_controller == null)
        {
            return;
        }

        // 쿨타임은 매 프레임 읽어서 그림
        for (int i = 0; i < _slotViews.Length; i++)
        {
            SkillSlotInfo info = _controller.GetSlot(i);
            // 직접 쓰는 스킬: 비어 있지 않고 패시브도 아닌 칸
            bool isActiveSkill = !info.IsEmpty && !info.IsPassive;

            _slotViews[i].SetAuto(_controlBar.IsAuto);

            // 쿨타임이 없는 칸은 건너뜀
            if (!isActiveSkill)
            {
                continue;
            }

            _slotViews[i].SetCooldown(_controller.GetCooldownRatio(i), _controller.GetCooldownRemaining(i));
        }
    }
    #endregion

    /// <summary>
    /// 스킬 입력과 스킬 슬롯 컨트롤러 이벤트를 구독한다.
    /// </summary>
    private void Subscribe()
    {
        var input = CCombatInputHandler.Instance;

        // 중복 방지 -= 후 +=
        if (input != null)
        {
            input.OnSlot -= HandleSkill;
            input.OnSlot += HandleSkill;
        }

        _controller = CSkillSlotController.Instance;

        if (_controller == null)
        {
            return;
        }

        // 슬롯 단축키가 두 곳에서 처리되지 않게 컨트롤러 쪽 단축키 끔
        if (_disableLegacyHotkeys)
        {
            _controller.UseHotkeys = false;
        }

        _controller.OnSlotsChanged += HandleSlotsChanged;
        _controller.OnSlotReady += HandleSlotReady;

        // 구독한 시점의 편성을 바로 그림
        RefreshSlots();
    }

    /// <summary>
    /// Subscribe에서 등록한 것을 모두 해제한다.
    /// </summary>
    private void Unsubscribe()
    {
        var input = CCombatInputHandler.Instance;

        if (input != null)
        {
            input.OnSlot -= HandleSkill;
        }

        if (_controller == null)
        {
            return;
        }

        _controller.OnSlotsChanged -= HandleSlotsChanged;
        _controller.OnSlotReady -= HandleSlotReady;
        _controller = null;
    }

    // OnSlotsChanged 이벤트를 받았을 때
    private void HandleSlotsChanged()
    {
        RefreshSlots();
    }

    /// <summary>
    /// 칸 4개를 지금 편성대로 다시 그린다. (OnSlotsChanged)
    /// </summary>
    private void RefreshSlots()
    {
        for (int i = 0; i < _slotViews.Length; i++)
        {
            SkillSlotInfo info = _controller.GetSlot(i);
            _slotViews[i].SetSlot(info, FindSkillIcon(info));
        }
    }

    /// <summary>
    /// 칸에 보여 줄 스킬 그림을 찾는다. 빈 칸이거나 등록된 그림이 없으면 null.
    /// </summary>
    private Sprite FindSkillIcon(SkillSlotInfo info)
    {
        if (info.IsEmpty)
        {
            return null;
        }

        // 고른 성급은 보유 동료 정보에 있다. 찾지 못하면 0(해금된 것 중 가장 높은 성급)
        OwnedCompanion owned = CPartyManager.Instance != null ? CPartyManager.Instance.Inventory.Get(info.Companion.Id) : null;
        int selectedStar = owned != null ? owned.selectedSkillStar : 0;
        return _art.GetSlotSkillIcon(info.Companion.type, info.Skill, info.Star, selectedStar);
    }

    // OnSlot 이벤트를 받았을 때
    private void HandleSkill(int index)
    {
        RequestCast(index);
    }

    /// <summary>
    /// 스킬 시전을 요청한다. 칸 클릭과 Slot1~4 키가 모두 여기로 온다.
    /// </summary>
    /// <param name="index">슬롯 번호 (0 ~ 3)</param>
    private void RequestCast(int index)
    {
        // 범위를 벗어난 번호는 무시
        if (_controller == null || index < 0 || index >= _slotViews.Length)
        {
            return;
        }

        // 빈 칸은 무시
        if (_controller.GetSlot(index).IsEmpty)
        {
            return;
        }

        ESkillSlotCastResult result = _controller.RequestCast(index);
        Debug.Log($"[SkillSlotBar] 스킬 {index + 1} 시전 요청: {result}");
    }

    private void HandleSlotReady(int index)
    {
        // TODO: [요청 · 사운드 담당 · CSoundManager] 쿨타임이 끝났을 때 효과음
        //       UI 효과음을 이름으로 부를 수 있는 진입점(CSoundManager.Instance에서 UI 사운드 컨트롤러 등)과 클립이 생기면 여기서 부른다.
        //       지금은 SoundManager 프리팹이 씬에 없고, UI 사운드 SO에는 임시 클립 하나만 있다.
    }
}
