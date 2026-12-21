using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

#region 상세 설명
/*
[파일 나눔]
이 파일은 "화면 흐름"만 맡고, 나머지는 아래 파일이 맡는다.
  CFormationPart     : 화면 흐름 (슬롯 고르기·자리 바꾸기, 카드 넣기, 스킬 편성 모드, 그리기, 단축키, 확인 창 띄우기)
  CFormationReader     : 팀원 데이터 읽기 (슬롯의 동료, 동료의 총기, 이름, 결과 문구). 읽기만 한다
  CFormationBulkEdit : 여러 칸 한 번에 바꾸기 (자동 편성, 전체 비우기)
  CTargetPriorityPopup : 대상 설정 팝업

[편성 파트 흐름]
- 아래 전투 슬롯을 고르고(처음엔 첫 빈 슬롯), 오른쪽 카드를 누르면 팀원 함수를 바로 부른다.
  동료 편성: CPartyManager.Equip(슬롯, 동료)      빼기: CPartyManager.Unequip(슬롯)
  총기 편성: CEquipmentManager.EquipToCompanion(슬롯의 동료, 총기)      빼기: UnequipCompanion(슬롯의 동료)
- "넣으면 어떻게 되는가"(다른 슬롯 동료면 교환, 다른 동료 총기면 그 동료는 해제, 알파 총기 금지)는 팀원 규칙이다.
  UI는 규칙을 따라 짜지 않고, 부른 뒤 팀원 데이터를 다시 읽어서 그린다. 실패하면 팀원 함수가 돌려준 결과를 문구로 바꿔 보여 준다.
- 팀원 데이터가 바뀌면(CPartyData.OnChanged, CEquipmentManager.OnCompanionGunChanged, 보유 목록 변경) 다시 그린다.
- 카드를 패드로 옮기기만 하면(고르기) 왼쪽 상세만 바뀌고, 눌러야 슬롯에 들어간다.
- 위 제목, 구역 이동, 다음 탭은 공통 화면(CCampManageScreen)이 맡고, 그림 칸·이름·목록은 공통 화면에서 빌려 쓴다.
  총기 카드 표시(알파, 장착 중, 편성 n, 동료 장착)는 팀원 데이터를 읽어 이 파트에 맞게 덮어쓴다.

[바로 저장 / 우하단 버튼]
- 넣고 뺄 때마다 팀원 함수가 저장한다. 그래서 취소·적용이 없고, 나갈 때도 묻지 않는다.
- 우하단: [확인] 하나 (닫기, 스킬 편성 중에는 동료 편성으로 돌아가기. 아이콘 = 뒤로가기 키)

[키보드·패드 단축키]
전투 단축키(Gameplay 맵)를 뜻이 맞는 곳에 다시 쓴다. 새 키는 만들지 않는다. 입력은 CCampInputHandler가 알려 준다.
- Slot1~4 입력 : 그 슬롯을 고르고, 선택을 보유 목록으로 옮긴다. → "슬롯 입력으로 슬롯, 방향으로 카드, 확인으로 넣기"
                                 자리 바꾸기로 슬롯을 집은 동안에는 그 슬롯과 바꾼다.
- NextFloor 입력 : 동료 편성 = 스킬 편성으로 들어가기·돌아오기, 총기 편성 = 스탯 비교 (짧게 눌러도 됨)
- Auto·Speed·Target 입력은 공통 화면·목록이 처리한다. (스킬 편성 중에는 두 전환을 막음 = LocksSwitch)
- 화면이 맨 위 창일 때만 반응한다. (스탯 표·확인 창·정렬 목록이 위에 있으면 무시)

[슬롯 조작]
- 슬롯 누르기(클릭, 확인 입력)
  · 다른 슬롯이면: 그 슬롯을 고르고 선택을 보유 목록으로 옮긴다. (고르는 창으로 이동)
  · 이미 고른 슬롯을 한 번 더: 그 슬롯을 "집는다"(자리 바꾸기). 동료가 있는 슬롯만
  · 집은 동안 다른 슬롯을 누름: 두 슬롯을 바꾼다 (CPartyManager.MoveSlot). 총기·스킬은 동료를 따라간다.
  · 집은 슬롯을 다시 누르거나 뒤로가기: 취소
- 마우스: 슬롯을 다른 슬롯에 끌어다 놓으면 바꾸기, 슬롯 줄 밖에 놓으면 빼기 (동료 편성 = 동료, 총기 편성 = 총기)
- 키보드·패드의 빼기는 전체 비우기만.

[스킬 편성]
- 총기 편성과 같은 구조(슬롯 고르기 → 오른쪽 카드로 장착)의 세 번째 모드. 슬롯 1~4 = 편성된 동료, 장착 = 그 동료의 액티브 스킬
- 들어가기: 동료 편성에서 NextFloor 입력 또는 "액티브 스킬" 줄. 돌아오기: NextFloor 입력 또는 뒤로가기
- 자동 편성·비우기 없음(버튼 숨김). 스킬 변경은 바로 확정한다.
- 아래 버튼: "확인"이 동료 편성으로 돌아가기가 된다. (마우스로도 돌아가는 길이 보이게)
- 오른쪽 카드 = 고른 슬롯 동료의 스킬 중 지금 성급까지 해금된 액티브 효과 (CSkillData.GetSelectableUnlocks, 패시브 제외)
  카드를 누르면(확인 입력 · 더블클릭 · 슬롯에 끌어다 놓기) CPartyManager.SelectSkill(동료, 성급)로 바꾼다. 사용 중인 효과는 isMarked + "사용 중"
  상시 효과 동료(오퍼레이터)는 고를 것이 없어 안내 문구만 보인다.

[슬롯 옆 자동 편성·전체 비우기 (단축키 없음)] → 실제 작업은 CFormationBulkEdit
- 여러 칸을 한 번에 바꾸므로 확인 창(기준 안내 + 적용하시겠습니까?)을 거친다.
- 자리를 고정해 두려고 숨기지 않고, 할 것이 없으면 누를 수 없게(interactable)만 한다.

[대상 설정] → 자세한 방식은 CTargetPriorityPopup
- 자동 편성·전체 비우기 아래 "대상 설정" 버튼 → 화면 가운데 팝업에서 슬롯 1~4 동료의 대상을 고른다.
- 편성된 동료가 없으면 누를 수 없고, 스킬 편성에서는 숨긴다.

[나머지 창]
- 스탯 비교(총기 편성): 고른 슬롯 동료의 지금 총기 / 상세의 총기. 값은 팀원 GunListItem.Stat 그대로 → 공용 스탯 표 창

[마우스 조작]
- 카드 한 번 클릭: 상세만 바꾼다. (스탯 비교는 "스탯 비교" 버튼 · NextFloor 입력)
- 카드 더블클릭 또는 슬롯에 끌어다 놓기: 슬롯에 넣기 (놓은 슬롯이 고른 슬롯이 됨)
- 패드·키보드: 고르기 = 상세, 확인 입력 = 넣기, 스탯 비교 = NextFloor 입력 (버튼에 아이콘)
- 액티브 스킬 줄 → 스킬 편성 모드
- 카드의 "편성 중" 테두리(isMarked): 동료 편성 = 편성된 동료, 총기 편성 = 편성된 동료가 든 총기
TODO: [요청 · 캠프 담당] 편성 화면을 여는 구역 정하기 (TestUI는 엘리베이터 줄에 임시 연결)
*/
#endregion
/// <summary>
/// 강화·편성 화면의 편성 파트 (동료 편성 / 총기 편성 / 스킬 편성). 왼쪽 아래 스킬·총기 줄, 아래 전투 슬롯 4칸과 버튼
/// 사용 방법
///  - UICampManage 프리팹의 FormationPart(UIFormationPart 프리팹)에 있다. 공통 화면의 _parts에 연결한다.
///  - _slots에 슬롯 4칸을 순서대로 연결한다. _targetPopup은 같은 프리팹 안의 대상 설정 팝업.
/// </summary>
public class CFormationPart : CCampManagePart
{
    #region 상수
    private const string PartTitle = "편성";
    private const string SlotCountFormat = "{0} / {1}";
    private const string PartyBadgeFormat = "편성 {0}";
    private const string EquippedBadge = "장착 중";
    private const string PlayerBadge = "알파";
    private const string OtherCompanionBadge = "동료 장착";
    private const string NeedCompanionText = "먼저 이 슬롯에 동료를 편성하세요.";
    private const string GunZoneLockedText = "아직 무기고가 열리지 않았습니다.";
    private const string NoValueText = "-";
    private const string CompareTitle = "총기 스탯 비교";
    private const string CompareCurrentHeader = "현재";
    private const string CompareCandidateHeader = "후보";
    private const string ClearCompanionText = "× 전체 비우기";
    private const string ClearGunText = "× 총기 빼기";
    private const string ClearCompanionQuestion = "편성된 동료를 모두 뺄까요?";
    private const string ClearGunQuestion = "모든 동료의 총기를 뺄까요?\n(편성하지 않은 동료 포함)";
    private const string ClearConfirmText = "비우기";
    private const string AutoCompanionText = "자동 편성";
    private const string AutoGunText = "자동 장착";
    private const string AutoCompanionQuestionFormat = "레벨이 높은 순(같으면 등급 순)으로 {0}명을 편성합니다.\n적용하시겠습니까?";
    private const string AutoGunQuestion = "편성된 동료에게 슬롯 순서대로 레벨이 높은 총기를 장착합니다.\n(알파가 든 총기는 제외)\n적용하시겠습니까?";
    private const string ApplyText = "적용";
    private const string CancelText = "취소";
    private const string SkillTitle = "스킬 편성";
    private const string SkillListTitle = "스킬";
    private const string NotReadySkillListText = "고를 수 있는 스킬 목록이 아직 없습니다.";
    private const string PassiveSkillListText = "상시 효과 동료라 고를 스킬이 없습니다. (편성하면 항상 적용)";
    private const string SkillCardPrefix = "skillstar_";        // 스킬 카드 id = 접두사 + 성급
    private const string SkillCardNameFormat = "★{0} {1}";
    private const string SkillSlotTextFormat = "★{0} {1}";
    private const string UsingSkillBadge = "사용 중";
    private const string SkillChangedFormat = "★{0} {1}(으)로 바꿨습니다.";
    private const string SkillLockedText = "전투 중에는 스킬을 바꿀 수 없습니다.";
    private const string SkillInvalidText = "고를 수 없는 스킬입니다.";
    private const string SwapHintText = "슬롯을 한 번 더 누르면 자리를 바꿀 수 있습니다.";
    private const string PickedText = "바꿀 슬롯을 고르세요. (같은 슬롯 · 뒤로가기: 취소)";
    private const int NoSlot = -1;          // 집은 슬롯이 없음
    #endregion

    #region 인스펙터
    [Header("위 (총기 편성일 때만 보이는 버튼)")]
    [Tooltip("고른 슬롯 동료의 지금 총기와 상세의 총기 비교 (단축키 NextFloor)")]
    [SerializeField] private Button _compareButton;

    [Header("왼쪽 아래")]
    [SerializeField] private Button _skillRow;          // 누르면 스킬 편성으로
    [SerializeField] private TMP_Text _skillValue;
    [SerializeField] private Button _gunRow;            // 누르면 그 동료의 총기 편성으로
    [SerializeField] private TMP_Text _gunValue;

    [Header("아래")]
    [SerializeField] private TMP_Text _slotCountLabel;
    [SerializeField] private CFormationSlot[] _slots;
    [Tooltip("슬롯 옆 \"자동 편성\" 버튼. 확인 창을 거쳐 레벨이 높은 순으로 채운다 (총기 편성이면 총기)")]
    [SerializeField] private Button _autoButton;
    [SerializeField] private TMP_Text _autoLabel;
    [Tooltip("슬롯 옆 \"전체 비우기\" 버튼. 확인 창을 거쳐 모든 슬롯을 비운다 (총기 편성이면 총기만)")]
    [SerializeField] private Button _clearButton;
    [SerializeField] private TMP_Text _clearLabel;
    [Tooltip("슬롯 옆 \"대상 설정\" 버튼. 대상 설정 팝업을 연다")]
    [SerializeField] private Button _targetButton;
    [SerializeField] private CTargetPriorityPopup _targetPopup;
    [SerializeField] private TMP_Text _messageLabel;
    [Tooltip("닫기 (스킬 편성 중에는 동료 편성으로 돌아가기). 편성은 바꿀 때마다 저장되므로 따로 확정하지 않는다")]
    [SerializeField] private Button _confirmButton;
    #endregion

    #region 내부 변수
    private CCompanionUpgradeStyle _style;
    private int _selectedSlot;
    private int _gunSlotOnEnter = NoSlot;
    private int _pickedSlot = NoSlot;  // 자리 바꾸기로 집은 슬롯 (없으면 NoSlot)
    private bool _isSkillMode;         // 스킬 편성 중인지 (동료 편성 안의 세 번째 모드)
    private readonly List<CStatRow> _statRows = new List<CStatRow>();       // 스탯 비교 창에 넘길 줄 (다시 씀)
    private readonly List<CUpgradeEntry> _skillEntries = new List<CUpgradeEntry>();  // 스킬 편성 카드 (다시 씀)

    // 구독해 둔 매니저 (해제할 때 같은 대상에서 빼기 위해)
    private CPartyManager _subscribedParty;
    private CEquipmentManager _subscribedEquipment;
    #endregion

    #region 프로퍼티
    public override string PartName => PartTitle;
    // 스킬 편성 중에는 구역 이동, 다음 탭을 막음
    public override bool LocksSwitch => _isSkillMode;
    private bool IsGunMode => Screen.IsGunMode;
    private bool IsPicking => _pickedSlot != NoSlot;
    private CListSource Source => Screen.Source;
    #endregion

    #region 파트 기본 (공통 화면이 부름)
    protected override void OnSetup()
    {
        #region NullCheck
        if (_slots == null || _slots.Length != CPartyData.SlotCount || _confirmButton == null
            || _compareButton == null || _skillRow == null || _gunRow == null
            || _skillValue == null || _gunValue == null || _slotCountLabel == null || _messageLabel == null
            || _autoButton == null || _autoLabel == null || _clearButton == null || _clearLabel == null
            || _targetButton == null || _targetPopup == null)
        {
            Debug.LogError("[FormationPart] 인스펙터에 연결되지 않은 참조가 있습니다. (슬롯은 " + CPartyData.SlotCount + "칸)", this);
            enabled = false;
            return;
        }
        #endregion

        _style = Screen.GetComponentInChildren<CCompanionUpgradeStyle>(true);
        if (_style != null)
        {
            _style.PreparePartButtons(_confirmButton, _autoButton, _clearButton,
                _targetButton, _compareButton, _skillRow, _gunRow);
            _slotCountLabel.color = _skillValue.color = _gunValue.color = _style.Accent;
            foreach (CFormationSlot slot in _slots)
            {
                _style.PrepareSlot(slot);
            }
        }

        #region BindEvents
        _gunRow.onClick.AddListener(OpenGunOfDetail);
        _skillRow.onClick.AddListener(EnterSkillMode);
        _compareButton.onClick.AddListener(OpenGunCompare);
        _confirmButton.onClick.AddListener(OnConfirmClicked);
        _autoButton.onClick.AddListener(OnAutoClicked);
        _clearButton.onClick.AddListener(OnClearClicked);
        _targetButton.onClick.AddListener(_targetPopup.Open);

        for (int i = 0; i < _slots.Length; i++)
        {
            _slots[i].Setup(i);
            _slots[i].OnClicked += OnSlotClicked;
            _slots[i].OnCardDropped += OnCardDropped;
            _slots[i].OnSlotDropped += SwapSlots;
            _slots[i].OnDraggedOut += OnSlotDraggedOut;
        }
        #endregion
    }

    private void LateUpdate()
    {
        _style?.RefreshFocus();
    }

    protected override void OnEnter()
    {
        _style?.Apply(Screen.ListPanel, Screen.ZoneName);
        _messageLabel.text = string.Empty;
        // 장착 총기 행에서 바로 넘어온 경우에만 그 동료의 슬롯을 이어받는다.
        _selectedSlot = IsGunMode && _gunSlotOnEnter != NoSlot
            ? _gunSlotOnEnter : Mathf.Max(0, CFormationReader.FindEmptySlot());
        _gunSlotOnEnter = NoSlot;
        _pickedSlot = NoSlot;
        _isSkillMode = false;
        Subscribe();
        SubscribeInput();

        // 카드를 슬롯에 끌어다 놓을 수 있게 (목록은 강화 파트와 같이 쓰므로 나갈 때 끔)
        Screen.ListPanel.AllowDrag = true;
    }

    protected override void OnExit()
    {
        _pickedSlot = NoSlot;
        _isSkillMode = false;
        Screen.ListPanel.SetSkillLayout(false);
        _style?.Restore();
        Screen.ListPanel.AllowDrag = false;
        Unsubscribe();
        UnsubscribeInput();
    }

    public override string GetTitle(bool isGunMode)
    {
        if (_isSkillMode)
        {
            return SkillTitle;
        }

        return (isGunMode ? "총기 " : "동료 ") + PartTitle;
    }

    /// <summary>
    /// 뒤로가기: 자리 바꾸기 중이면 취소, 스킬 편성 중이면 동료 편성으로 돌아간다. 아니면 false (공통 화면이 닫음)
    /// </summary>
    public override bool HandleBack()
    {
        if (IsPicking)
        {
            CancelPick();
            return true;
        }

        if (_isSkillMode)
        {
            ExitSkillMode();
            return true;
        }

        return false;
    }

    // 지금 고른 슬롯부터 패드 조작
    public override GameObject GetFirstSelected()
    {
        return _slots[_selectedSlot].gameObject;
    }

    public override void OnZoneChanged()
    {
        _messageLabel.text = string.Empty;
        _pickedSlot = NoSlot;
    }

    /// <summary>
    /// 편성은 바꿀 때마다 저장되므로 묻지 않고 바로 떠난다.
    /// </summary>
    public override void RequestLeave(Action leave)
    {
        leave();
    }

    /// <summary>
    /// 목록·상세·슬롯을 모두 팀원 데이터에서 다시 읽어 그린다.
    /// </summary>
    public override void Refresh()
    {
        Screen.ListPanel.SetSkillLayout(_isSkillMode);
        // 스탯 비교는 총기 편성에만 있음
        _compareButton.gameObject.SetActive(IsGunMode && !_isSkillMode);

        if (_isSkillMode)
        {
            RefreshSkillMode();
            return;
        }

        List<CUpgradeEntry> list = Screen.ListPanel.GetList();

        for (int i = 0; i < list.Count; i++)
        {
            if (IsGunMode)
            {
                list[i].badge = GetGunBadge(list[i].id);
            }

            // "편성 중" 테두리: 편성된 동료 / 편성된 동료가 든 총기
            list[i].isMarked = IsGunMode ? CFormationReader.IsGunUsedByParty(list[i].id) : CFormationReader.FindPartySlot(list[i].id) >= 0;
        }

        // 상세에 보일 대상이 목록에 없으면: 고른 슬롯의 동료(또는 그 동료의 총기), 그것도 없으면 첫 카드
        if (CCampManageScreen.FindIndex(list, Screen.SelectedId) < 0)
        {
            string preferred = GetSlotTarget(_selectedSlot);
            Screen.SelectedId = CCampManageScreen.FindIndex(list, preferred) >= 0 ? preferred : (list.Count > 0 ? list[0].id : null);
        }

        // 고르기(패드 이동·마우스 한 번 클릭) = 상세, 넣기 = 확인 입력 · 더블클릭 · 끌어다 놓기
        Screen.ListPanel.Draw(list, Screen.SelectedId, ShowDetail, AssignToSlot);
        DrawDetail();
        DrawSlots();
    }
    #endregion

    #region 스킬 편성 모드
    // 상세는 고른 슬롯의 동료, 오른쪽은 해금한 스킬 목록
    private void RefreshSkillMode()
    {
        string companionId = CFormationReader.GetSlotCompanion(_selectedSlot);
        Screen.SelectedId = string.IsNullOrEmpty(companionId) ? null : companionId;

        DrawSkillList();
        DrawDetail();
        DrawSlots();
    }

    // 고른 슬롯 동료의 고를 수 있는 액티브 효과를 카드로 (사용 중인 효과는 테두리 + "사용 중")
    private void DrawSkillList()
    {
        string companionId = CFormationReader.GetSlotCompanion(_selectedSlot);

        if (string.IsNullOrEmpty(companionId))
        {
            Screen.ListPanel.ShowMessage(SkillListTitle, NeedCompanionText);
            return;
        }

        OwnedCompanion owned;
        CCompanionData data;

        if (!TryGetSkillOwner(companionId, out owned, out data))
        {
            Screen.ListPanel.ShowMessage(SkillListTitle, NotReadySkillListText);
            return;
        }

        List<StarUnlock> unlocks = data.skill.GetSelectableUnlocks(owned.Star);

        if (unlocks.Count == 0)
        {
            Screen.ListPanel.ShowMessage(SkillListTitle, PassiveSkillListText);
            return;
        }

        int usingStar = owned.GetSkillStar(data.skill);
        _skillEntries.Clear();

        for (int i = 0; i < unlocks.Count; i++)
        {
            StarUnlock unlock = unlocks[i];
            bool isUsing = unlock.star == usingStar;

            _skillEntries.Add(new CUpgradeEntry
            {
                id = SkillCardPrefix + unlock.star,
                displayName = string.Format(SkillCardNameFormat, unlock.star, GetUnlockName(unlock)),
                kindName = data.skill.displayName,
                companionType = data.type,
                grade = data.grade,
                icon = data.icon,
                level = owned.Level,
                star = unlock.star,
                badge = isUsing ? UsingSkillBadge : string.Empty,
                isMarked = isUsing
            });
        }

        // 제목을 "스킬"로 바꾼 뒤 카드를 그림 (카드가 있으면 안내 문구는 Draw가 숨김)
        Screen.ListPanel.ShowMessage(SkillListTitle, string.Empty);
        Screen.ListPanel.Draw(_skillEntries, SkillCardPrefix + usingStar, Screen.ListPanel.SetSelected, OnSkillCardClicked);
    }

    // 스킬 카드를 눌렀을 때(확인 입력 · 더블클릭): 고른 슬롯 동료의 스킬을 그 성급 효과로 바꿈
    private void OnSkillCardClicked(string cardId)
    {
        string companionId = CFormationReader.GetSlotCompanion(_selectedSlot);
        int star;
        CPartyManager party = CPartyManager.Instance;

        if (party == null || string.IsNullOrEmpty(companionId) || !TryParseSkillCard(cardId, out star))
        {
            ShowResult(NeedCompanionText);
            return;
        }

        SkillSelectResult result = party.SelectSkill(companionId, star);
        ShowResult(SkillResultText(result, companionId, star));
        Screen.ListPanel.SetSelected(cardId);
    }

    private static bool TryParseSkillCard(string cardId, out int star)
    {
        star = 0;
        return !string.IsNullOrEmpty(cardId) && cardId.StartsWith(SkillCardPrefix)
            && int.TryParse(cardId.Substring(SkillCardPrefix.Length), out star);
    }

    // 보유 동료와 스킬 데이터 (없으면 false)
    private static bool TryGetSkillOwner(string companionId, out OwnedCompanion owned, out CCompanionData data)
    {
        CPartyManager party = CPartyManager.Instance;
        CGameDatabase db = CGameDatabase.Instance;

        owned = party != null ? party.Inventory.Get(companionId) : null;
        data = db != null ? db.GetCompanion(companionId) : null;

        return owned != null && data != null && data.skill != null;
    }

    private static string GetUnlockName(StarUnlock unlock)
    {
        return CSkillValuePreview.GetEffectName(unlock.effect);
    }

    // 슬롯 아래 줄: 지금 사용 중인 효과 (★3 스턴). 고를 것이 없으면 스킬 이름
    private static string GetUsingSkillText(string companionId)
    {
        OwnedCompanion owned;
        CCompanionData data;

        if (!TryGetSkillOwner(companionId, out owned, out data))
        {
            return CFormationReader.GetSkillName(companionId);
        }

        StarUnlock unlock;

        if (!data.skill.TryGetSelectedUnlock(owned.Star, owned.selectedSkillStar, out unlock))
        {
            return CFormationReader.GetSkillName(companionId);
        }

        return string.Format(SkillSlotTextFormat, unlock.star, GetUnlockName(unlock));
    }

    private static string SkillResultText(SkillSelectResult result, string companionId, int star)
    {
        switch (result)
        {
            case SkillSelectResult.Success:
                OwnedCompanion owned;
                CCompanionData data;
                StarUnlock unlock;

                if (TryGetSkillOwner(companionId, out owned, out data) && data.skill.TryGetSelectedUnlock(owned.Star, star, out unlock))
                {
                    return string.Format(SkillChangedFormat, unlock.star, GetUnlockName(unlock));
                }

                return string.Empty;

            case SkillSelectResult.Locked:
                return SkillLockedText;

            case SkillSelectResult.NotOwned:
                return CFormationReader.PartyResultText(PartyEditResult.NotOwned);

            case SkillSelectResult.NoSelectableSkill:
                return PassiveSkillListText;

            default:
                return SkillInvalidText;
        }
    }

    // 동료 편성에서 NextFloor 입력, "액티브 스킬" 줄: 상세 동료가 편성돼 있으면 그 슬롯을 골라 스킬 편성으로
    private void EnterSkillMode()
    {
        if (IsGunMode || _isSkillMode)
        {
            return;
        }

        int slot = CFormationReader.FindPartySlot(Screen.SelectedId);

        if (slot >= 0)
        {
            _selectedSlot = slot;
        }

        _isSkillMode = true;
        _pickedSlot = NoSlot;
        _messageLabel.text = string.Empty;
        Screen.Refresh();
        SelectSlotObject(_selectedSlot);
    }

    // 스킬 편성에서 NextFloor 입력, 뒤로가기: 동료 편성으로 돌아가 "액티브 스킬" 줄을 고름
    private void ExitSkillMode()
    {
        _isSkillMode = false;
        _pickedSlot = NoSlot;
        _messageLabel.text = string.Empty;
        Screen.Refresh();

        if (EventSystem.current != null)
        {
            GameObject target = _skillRow.gameObject.activeInHierarchy ? _skillRow.gameObject : _slots[_selectedSlot].gameObject;
            EventSystem.current.SetSelectedGameObject(target);
        }
    }
    #endregion

    #region 팀원 데이터 구독
    private void Subscribe()
    {
        _subscribedParty = CPartyManager.Instance;
        _subscribedEquipment = CEquipmentManager.Instance;

        if (_subscribedParty != null)
        {
            _subscribedParty.Party.OnChanged -= Screen.Refresh;
            _subscribedParty.Party.OnChanged += Screen.Refresh;
        }

        if (_subscribedEquipment != null)
        {
            _subscribedEquipment.OnCompanionGunChanged -= HandleCompanionGunChanged;
            _subscribedEquipment.OnCompanionGunChanged += HandleCompanionGunChanged;
        }
    }

    private void Unsubscribe()
    {
        if (_subscribedParty != null)
        {
            _subscribedParty.Party.OnChanged -= Screen.Refresh;
            _subscribedParty = null;
        }

        if (_subscribedEquipment != null)
        {
            _subscribedEquipment.OnCompanionGunChanged -= HandleCompanionGunChanged;
            _subscribedEquipment = null;
        }
    }

    private void HandleCompanionGunChanged(string companionId, CEquipmentData gun)
    {
        Screen.Refresh();
    }
    #endregion

    #region 슬롯 조작 (고르기, 자리 바꾸기, 빼기)
    // 슬롯이 가리키는 대상: 동료 편성이면 동료, 총기 편성이면 그 동료의 총기
    private string GetSlotTarget(int slot)
    {
        string companionId = CFormationReader.GetSlotCompanion(slot);
        return IsGunMode ? CFormationReader.GetCompanionGun(companionId) : companionId;
    }

    /// <summary>
    /// 슬롯을 눌렀을 때 (마우스 클릭, 확인 입력). 상세 설명의 [슬롯 조작] 순서대로 정한다.
    /// </summary>
    private void OnSlotClicked(int slot)
    {
        // 1) 집은 동안: 다른 슬롯이면 바꾸고, 같은 슬롯이면 취소
        if (IsPicking)
        {
            if (slot == _pickedSlot)
            {
                CancelPick();
            }
            else
            {
                SwapSlots(_pickedSlot, slot);
            }

            return;
        }

        // 2) 이미 고른 슬롯을 한 번 더: 동료가 있으면 집기
        if (slot == _selectedSlot && !string.IsNullOrEmpty(CFormationReader.GetSlotCompanion(slot)))
        {
            _pickedSlot = slot;
            Screen.Refresh();
            _messageLabel.text = PickedText;
            return;
        }

        // 3) 다른 슬롯: 고르고 고르는 창(보유 목록)으로 이동
        SelectSlot(slot);
        SelectInList();
    }

    private void SelectSlot(int slot)
    {
        _selectedSlot = slot;

        string target = _isSkillMode ? CFormationReader.GetSlotCompanion(slot) : GetSlotTarget(slot);

        if (!string.IsNullOrEmpty(target))
        {
            Screen.SelectedId = target;
        }

        Screen.Refresh();

        // 동료가 있는 슬롯이면 자리 바꾸기 방법을 알려 줌
        _messageLabel.text = string.IsNullOrEmpty(CFormationReader.GetSlotCompanion(slot)) ? string.Empty : SwapHintText;
    }

    // 두 슬롯을 바꿈 (자리 바꾸기, 슬롯을 슬롯에 끌어다 놓기). 총기·스킬은 동료를 따라감
    private void SwapSlots(int from, int to)
    {
        _pickedSlot = NoSlot;
        CPartyManager party = CPartyManager.Instance;

        if (party == null)
        {
            ShowResult(CFormationReader.NotReadyText);
            return;
        }

        PartyEditResult result = party.MoveSlot(from, to);

        // 바꾼 뒤에는 옮겨 간 슬롯을 고름 (키보드·패드 선택도 그 슬롯으로)
        if (result == PartyEditResult.Success)
        {
            _selectedSlot = to;
        }

        ShowResult(CFormationReader.PartyResultText(result));
        SelectSlotObject(_selectedSlot);
    }

    private void CancelPick()
    {
        int slot = _pickedSlot;
        _pickedSlot = NoSlot;
        _messageLabel.text = string.Empty;
        Screen.Refresh();
        SelectSlotObject(slot);
    }

    // 키보드·패드 선택을 그 슬롯으로
    private void SelectSlotObject(int slot)
    {
        if (EventSystem.current != null && slot >= 0 && slot < _slots.Length)
        {
            EventSystem.current.SetSelectedGameObject(_slots[slot].gameObject);
        }
    }

    // 마우스로 슬롯을 슬롯 줄 밖에 놓음: 빼기 (스킬 편성은 빼는 개념이 없음)
    private void OnSlotDraggedOut(int slot)
    {
        _pickedSlot = NoSlot;

        if (!_isSkillMode)
        {
            RemoveFromSlot(slot);
        }
    }

    // 한 칸 빼기: 동료 편성 = 그 슬롯의 동료, 총기 편성 = 그 동료의 총기
    private void RemoveFromSlot(int slot)
    {
        _selectedSlot = slot;
        string companionId = CFormationReader.GetSlotCompanion(slot);

        if (string.IsNullOrEmpty(companionId))
        {
            return;
        }

        CPartyManager party = CPartyManager.Instance;
        CEquipmentManager equipment = CEquipmentManager.Instance;

        if (IsGunMode && equipment != null)
        {
            ShowResult(CFormationReader.EquipmentResultText(equipment.UnequipCompanion(companionId)));
        }
        else if (!IsGunMode && party != null)
        {
            ShowResult(CFormationReader.PartyResultText(party.Unequip(slot)));
        }
        else
        {
            ShowResult(CFormationReader.NotReadyText);
        }
    }
    #endregion

    #region 카드 넣기
    // 카드를 패드로 고르기만 했을 때: 상세만 바꿈
    private void ShowDetail(string id)
    {
        Screen.SelectedId = id;
        Screen.ListPanel.SetSelected(id);
        DrawDetail();
    }

    // 카드를 슬롯에 끌어다 놓음: 그 슬롯을 고르고 넣음 (스킬 편성이면 그 슬롯 동료의 스킬을 바꿈)
    private void OnCardDropped(int slot, string id)
    {
        _selectedSlot = slot;

        if (_isSkillMode)
        {
            OnSkillCardClicked(id);
            return;
        }

        AssignToSlot(id);
    }

    // 카드를 눌렀을 때(확인 입력 · 더블클릭): 고른 슬롯에 넣음
    private void AssignToSlot(string id)
    {
        Screen.SelectedId = id;

        if (IsGunMode)
        {
            AssignGun(id);
        }
        else
        {
            AssignCompanion(id);
        }
    }

    private void AssignCompanion(string companionId)
    {
        CPartyManager party = CPartyManager.Instance;

        if (party == null)
        {
            ShowResult(CFormationReader.NotReadyText);
            return;
        }

        PartyEditResult result = party.Equip(_selectedSlot, companionId);

        // 다음 빈 슬롯으로 넘어가 연달아 넣기 쉽게 (어느 슬롯이 비었는지는 팀원 데이터에서 다시 읽음)
        if (result == PartyEditResult.Success)
        {
            int empty = CFormationReader.FindEmptySlot();

            if (empty >= 0)
            {
                _selectedSlot = empty;
            }
        }

        ShowResult(CFormationReader.PartyResultText(result));
    }

    private void AssignGun(string gunId)
    {
        CEquipmentManager equipment = CEquipmentManager.Instance;
        string companionId = CFormationReader.GetSlotCompanion(_selectedSlot);

        if (equipment == null)
        {
            ShowResult(CFormationReader.NotReadyText);
            return;
        }

        // 어느 동료에게 줄지는 화면이 고른 슬롯으로 정함. 빈 슬롯이면 줄 대상이 없음
        if (string.IsNullOrEmpty(companionId))
        {
            ShowResult(NeedCompanionText);
            return;
        }

        ShowResult(CFormationReader.EquipmentResultText(equipment.EquipToCompanion(companionId, gunId)));
    }

    // 결과 문구를 띄우고 다시 그림 (팀원 이벤트로도 다시 그려지지만, 실패해서 이벤트가 없을 때도 선택 표시를 맞추기 위해)
    private void ShowResult(string message)
    {
        Screen.Refresh();
        _messageLabel.text = message;
    }
    #endregion

    #region 그리기
    // 그림 칸·이름(공통 화면)과 동료일 때 스킬·장착 총기 줄
    private void DrawDetail()
    {
        CUpgradeEntry entry = Source.Get(Screen.SelectedId);
        Screen.DrawEntry(entry);
        _style?.DrawIdentity(entry);

        bool showRows = entry != null && !IsGunMode;
        _skillRow.gameObject.SetActive(showRows);
        _gunRow.gameObject.SetActive(showRows);

        if (!showRows)
        {
            return;
        }

        _skillValue.text = CFormationReader.GetSkillName(entry.id);
        _gunValue.text = CFormationReader.GetGunName(CFormationReader.GetCompanionGun(entry.id));
    }

    private void DrawSlots()
    {
        for (int i = 0; i < _slots.Length; i++)
        {
            string companionId = CFormationReader.GetSlotCompanion(i);
            bool hasMember = !string.IsNullOrEmpty(companionId);

            // 아래 줄: 총기 편성 = 장착 총기, 스킬 편성 = 액티브 스킬 (동료 편성은 비움, 시안 기준)
            string gunId = null;
            string subText = string.Empty;

            if (hasMember && _isSkillMode)
            {
                subText = GetUsingSkillText(companionId);
            }
            else if (hasMember && IsGunMode)
            {
                gunId = CFormationReader.GetCompanionGun(companionId);
                subText = CFormationReader.GetGunName(gunId);
            }

            string memberName = hasMember ? CFormationReader.GetCompanionName(companionId) : null;
            _slots[i].Draw(memberName, CFormationReader.GetCompanionFace(companionId), subText, i == _selectedSlot, i == _pickedSlot);

            // 동료가 있는 슬롯만 마우스로 끌 수 있음
            _slots[i].CanDrag = hasMember;
            if (_style != null)
            {
                _slots[i].DrawGun(_style.GetSlotGun(gunId));
            }
        }

        _slotCountLabel.text = string.Format(SlotCountFormat, CFormationBulkEdit.CountPartyMembers(), CPartyData.SlotCount);

        // 스킬 편성에는 자동 편성·비우기·대상 설정이 없음 (확인 = 동료 편성으로 돌아가기)
        _autoButton.gameObject.SetActive(!_isSkillMode);
        _clearButton.gameObject.SetActive(!_isSkillMode);
        _targetButton.gameObject.SetActive(!_isSkillMode);
        _targetButton.interactable = CFormationBulkEdit.CountPartyMembers() > 0;

        // 슬롯 옆 버튼: 할 것이 있을 때만 누를 수 있음 (자리는 그대로)
        _clearButton.interactable = CFormationBulkEdit.HasAnythingToClear(IsGunMode);
        _clearLabel.text = IsGunMode ? ClearGunText : ClearCompanionText;
        _autoButton.interactable = CFormationBulkEdit.CanAutoFill(IsGunMode);
        _autoLabel.text = IsGunMode ? AutoGunText : AutoCompanionText;
    }

    // 총기 카드 오른쪽 위 표시 (팀원 데이터 기준, 이 파트에 맞는 문구)
    private string GetGunBadge(string gunId)
    {
        CEquipmentManager equipment = CEquipmentManager.Instance;

        if (equipment == null)
        {
            return string.Empty;
        }

        if (equipment.EquippedGunId == gunId)
        {
            return PlayerBadge;
        }

        string owner = equipment.GetCompanionUsingGun(gunId);

        if (string.IsNullOrEmpty(owner))
        {
            return string.Empty;
        }

        if (owner == CFormationReader.GetSlotCompanion(_selectedSlot))
        {
            return EquippedBadge;
        }

        int ownerSlot = CFormationReader.FindPartySlot(owner);
        return ownerSlot >= 0 ? string.Format(PartyBadgeFormat, ownerSlot + 1) : OtherCompanionBadge;
    }
    #endregion

    #region 버튼
    // 상세의 "장착 총기" 줄: 이 동료가 편성돼 있으면 그 슬롯을 골라 총기 편성으로
    private void OpenGunOfDetail()
    {
        int slot = CFormationReader.FindPartySlot(Screen.SelectedId);

        if (slot < 0)
        {
            _messageLabel.text = NeedCompanionText;
            return;
        }

        _gunSlotOnEnter = slot;
        if (!Screen.MoveToZone(true))
        {
            _gunSlotOnEnter = NoSlot;
            _messageLabel.text = GunZoneLockedText;
        }
    }

    // 슬롯 옆 "전체 비우기": 한 번에 여러 칸이 바뀌므로 확인 창으로 묻는다
    private void OnClearClicked()
    {
        string question = IsGunMode ? ClearGunQuestion : ClearCompanionQuestion;
        Screen.ConfirmDialog.Open(question, ClearConfirmText, CancelText, ClearAll, null);
    }

    // 슬롯 옆 "자동 편성": 기준을 알려 주고 묻는다
    private void OnAutoClicked()
    {
        string question = IsGunMode
            ? AutoGunQuestion
            : string.Format(AutoCompanionQuestionFormat, CFormationBulkEdit.GetAutoFillCount());
        Screen.ConfirmDialog.Open(question, ApplyText, CancelText, AutoFill, null);
    }

    // 확인 창의 "적용": 자동 편성 (실제 작업은 CFormationBulkEdit)
    private void AutoFill()
    {
        string message = CFormationBulkEdit.AutoFill(IsGunMode);
        _selectedSlot = Mathf.Max(0, CFormationReader.FindEmptySlot());
        ShowResult(message);
    }

    // 확인 창의 "비우기": 전체 비우기 (실제 작업은 CFormationBulkEdit)
    private void ClearAll()
    {
        string message = CFormationBulkEdit.ClearAll(IsGunMode);

        // 다시 채우기 쉽게 첫 빈 슬롯을 고름
        _selectedSlot = Mathf.Max(0, CFormationReader.FindEmptySlot());
        ShowResult(message);

        // 비우기 버튼은 이제 누를 수 없으니 다시 채우기 쉽게 보유 목록의 카드로 선택을 옮김 (확인 창이 되돌린 선택을 덮어씀)
        SelectInList();
    }

    // 확인: 닫기. 스킬 편성 중에는 동료 편성으로 돌아가기 (뒤로가기와 같음)
    // 편성은 팀원 함수를 부를 때마다 저장되므로 여기서 따로 저장하지 않는다
    private void OnConfirmClicked()
    {
        if (_isSkillMode)
        {
            ExitSkillMode();
            return;
        }

        Screen.Close();
    }

    // 스탯 비교: 고른 슬롯 동료가 지금 든 총기(왼쪽)와 상세에 보이는 총기(오른쪽). 값은 팀원 GunListItem.Stat(레벨·성급 반영)
    private void OpenGunCompare()
    {
        CEquipmentManager equipment = CEquipmentManager.Instance;

        if (equipment == null || string.IsNullOrEmpty(Screen.SelectedId))
        {
            return;
        }

        string slotCompanion = CFormationReader.GetSlotCompanion(_selectedSlot);
        string currentId = CFormationReader.GetCompanionGun(slotCompanion);
        GunListItem current = string.IsNullOrEmpty(currentId) ? new GunListItem() : equipment.GetGun(currentId);
        GunListItem candidate = equipment.GetGun(Screen.SelectedId);
        bool hasCurrent = current.Data != null;
        bool hasCandidate = candidate.Data != null;

        _statRows.Clear();
        _statRows.Add(new CStatRow(CStatText.AttackLabel, hasCurrent ? CStatText.Attack(current.Stat) : NoValueText, hasCandidate ? CStatText.Attack(candidate.Stat) : NoValueText));
        _statRows.Add(new CStatRow(CStatText.FireRateLabel, hasCurrent ? CStatText.FireRate(current.Stat) : NoValueText, hasCandidate ? CStatText.FireRate(candidate.Stat) : NoValueText));
        _statRows.Add(new CStatRow(CStatText.PenetrationLabel, hasCurrent ? CStatText.Penetration(current.Stat) : NoValueText, hasCandidate ? CStatText.Penetration(candidate.Stat) : NoValueText));
        _statRows.Add(new CStatRow(CStatText.CritChanceLabel, hasCurrent ? CStatText.CritChance(current.Stat) : NoValueText, hasCandidate ? CStatText.CritChance(candidate.Stat) : NoValueText));
        _statRows.Add(new CStatRow(CStatText.CritDamageLabel, hasCurrent ? CStatText.CritDamage(current.Stat) : NoValueText, hasCandidate ? CStatText.CritDamage(candidate.Stat) : NoValueText));

        string leftHeader = CompareCurrentHeader + (hasCurrent ? " · " + current.Data.displayName : string.Empty);
        string rightHeader = CompareCandidateHeader + (hasCandidate ? " · " + candidate.Data.displayName : string.Empty);
        Screen.StatPopup.Open(CompareTitle, CFormationReader.GetCompanionName(slotCompanion), leftHeader, rightHeader, _statRows);
    }
    #endregion

    #region 단축키 (CCampInputHandler)
    private void SubscribeInput()
    {
        CCampInputHandler input = CCampInputHandler.Instance;

        if (input == null)
        {
            return;
        }

        input.OnSlot += HandleSlotKey;
        input.OnNextFloor += HandleSkillKey;
    }

    private void UnsubscribeInput()
    {
        CCampInputHandler input = CCampInputHandler.Instance;

        if (input == null)
        {
            return;
        }

        input.OnSlot -= HandleSlotKey;
        input.OnNextFloor -= HandleSkillKey;
    }

    // Slot1~4 입력: 그 슬롯을 고르고, 바로 카드를 고를 수 있게 선택을 보유 목록으로 옮김
    private void HandleSlotKey(int slot)
    {
        if (!Screen.IsTop || slot < 0 || slot >= _slots.Length)
        {
            return;
        }

        // 자리 바꾸기로 집은 동안에는 그 슬롯과 바꿈
        if (IsPicking)
        {
            OnSlotClicked(slot);
            return;
        }

        SelectSlot(slot);
        SelectInList();
    }

    // NextFloor 입력: 스킬 편성 중이면 돌아오기, 동료 편성이면 스킬 편성으로, 총기 편성이면 스탯 비교 (강화 파트의 강화 미리보기와 같은 "자세히 보기" 입력)
    private void HandleSkillKey()
    {
        if (!Screen.IsTop)
        {
            return;
        }

        if (_isSkillMode)
        {
            ExitSkillMode();
        }
        else if (IsGunMode)
        {
            OpenGunCompare();
        }
        else
        {
            EnterSkillMode();
        }
    }

    /// <summary>
    /// 보유 목록에서 선택할 카드를 고른다. 상세에 보이는 카드 → 첫 카드 (목록이 비었으면 그대로)
    /// </summary>
    private void SelectInList()
    {
        if (EventSystem.current == null)
        {
            return;
        }

        GameObject target = Screen.ListPanel.FindCard(Screen.SelectedId);

        if (target != null)
        {
            EventSystem.current.SetSelectedGameObject(target);
        }
    }
    #endregion
}
