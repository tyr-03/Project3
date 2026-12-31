using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 연구실, 무기고 공통 화면의 편성 탭 (동료 편성, 총기 편성, 스킬 변경, 대상 설정)
/// 사용 방법
///  - UICampManage 프리팹의 FormationPart(UIFormationPart 프리팹)에 있다. 공통 화면(CCampManageScreen)의 구역별 parts에 연결한다.
///  - _slots에 슬롯 4칸을 순서대로, _dragCard에 꺼 둔 카드(UIItemCard) 하나를 연결한다.
/// </summary>
public partial class CFormationPart : CCampManagePart
{
    /// <summary>
    /// 편성 화면에서 지금 하는 일
    /// </summary>
    private enum EFormationMode
    {
        Normal,     // 넣고 빼기
        Skill,      // 스킬 변경
        Target      // 대상 설정
    }

    #region 상수
    private const string PartTitle = "편성";
    private const string AutoCompanionText = "자동 편성";
    private const string AutoGunText = "자동 장착";
    private const string ClearCompanionText = "전체 비우기";
    private const string ClearGunText = "전체 해제";
    private const string AutoCompanionTitle = "동료 자동 편성";
    private const string AutoCompanionQuestionFormat = "레벨이 높은 동료 {0}명을 편성할까요?";
    private const string AutoGunTitle = "총기 자동 장착";
    private const string AutoGunQuestion = "편성된 동료에게 레벨이 높은 총기를 장착할까요?";
    private const string ClearCompanionTitle = "편성 전체 비우기";
    private const string ClearCompanionQuestion = "편성된 동료를 모두 해제할까요?";
    private const string ClearCompanionConfirmText = "비우기";
    private const string ClearGunTitle = "총기 전체 해제";
    private const string ClearGunQuestion = "동료가 장착한 총기를 모두 해제할까요?\n편성하지 않은 동료도 포함됩니다.";
    private const string ApplyText = "적용";
    private const string CancelText = "취소";
    private const int ColumnCount = 3;                  // 목록 한 줄의 카드 수
    private const int NoSlot = -1;                      // 슬롯이 없음
    private const float IgnoreClickSeconds = 0.3f;      // 바로 들어간 뒤 두 번째 클릭을 무시하는 시간
    #endregion

    #region 인스펙터
    [SerializeField] private CFormationSlot[] _slots;
    [Tooltip("슬롯을 끄는 동안 보여 줄 카드의 원본. 꺼 둔다")]
    [SerializeField] private CUpgradeCard _dragCard;

    [Header("아래 버튼")]
    [Tooltip("동료 편성: 스킬 변경 열기")]
    [SerializeField] private Button _skillButton;
    [Tooltip("동료 편성: 대상 설정 켜고 끄기")]
    [SerializeField] private Button _targetButton;
    [SerializeField] private CUICellView _targetCell;
    [Tooltip("총기 편성: 능력치 비교")]
    [SerializeField] private Button _compareButton;
    [SerializeField] private Button _autoButton;
    [SerializeField] private TMP_Text _autoLabel;
    [SerializeField] private Button _clearButton;
    [SerializeField] private TMP_Text _clearLabel;

    [Header("스킬 변경")]
    [SerializeField] private CUIArtData _art;
    [SerializeField] private CSkillChangeView _skillView;
    [Tooltip("켜진 스킬 변경 버튼. 누르면 나간다")]
    [SerializeField] private Button _skillExitButton;
    [SerializeField] private Button _skillInfoButton;
    [Tooltip("_skillInfoButton에 붙은 것. 마우스인지 구분한다")]
    [SerializeField] private CPressListener _skillInfoPress;
    [SerializeField] private CSkillInfoPopup _skillInfoPopup;
    #endregion

    #region 내부 변수
    private EFormationMode _mode = EFormationMode.Normal;   // 지금 하는 일 (한 번에 하나만)
    // 구독해 둔 매니저 (해제할 때 같은 대상에서 빼기 위해)
    private CPartyManager _subscribedParty;
    private CEquipmentManager _subscribedEquipment;
    #endregion

    #region 프로퍼티
    public override string PartName => PartTitle;
    public override bool UsesDetail => false;
    private bool IsGunMode => Screen.IsGunMode;
    private bool IsSkillMode => _mode == EFormationMode.Skill;
    private bool IsTargetMode => _mode == EFormationMode.Target;
    #endregion

    #region 이벤트 함수
    // 커서가 목록과 슬롯 사이를 오가면 밝고 어두운 슬롯이 바뀐다
    private void Update()
    {
        bool isInList = IsCursorInList();

        if (isInList != _isCursorInList)
        {
            _isCursorInList = isInList;
            DrawSlotStates();
        }
    }
    #endregion

    #region 파트 기본 (공통 화면이 부름)
    protected override void OnSetup()
    {
        #region NullCheck
        if (_slots == null || _slots.Length != CPartyData.SlotCount || _dragCard == null || _art == null
            || _skillButton == null || _targetButton == null || _targetCell == null || _compareButton == null
            || _autoButton == null || _autoLabel == null || _clearButton == null || _clearLabel == null
            || _skillView == null || _skillExitButton == null || _skillInfoButton == null || _skillInfoPress == null || _skillInfoPopup == null)
        {
            Debug.LogError("[FormationPart] 인스펙터에 연결되지 않은 참조가 있습니다. (슬롯은 " + CPartyData.SlotCount + "칸)", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        _skillButton.onClick.AddListener(OnClickSkill);
        _targetButton.onClick.AddListener(OnClickTarget);
        _compareButton.onClick.AddListener(OnClickCompare);
        _autoButton.onClick.AddListener(OnClickAuto);
        _clearButton.onClick.AddListener(OnClickClear);
        _skillExitButton.onClick.AddListener(OnClickSkillExit);
        _skillInfoPress.OnPressed += HandleSkillInfoPressed;
        _skillView.OnPicked += HandleSkillPicked;

        for (int i = 0; i < _slots.Length; i++)
        {
            _slots[i].Setup(i, _dragCard);
            _slots[i].OnClicked += HandleSlotClicked;
            _slots[i].OnSwapClicked += HandleSwapClicked;
            _slots[i].OnRemoveClicked += HandleRemoveClicked;
            _slots[i].OnTargetPicked += HandleTargetPicked;
            _slots[i].OnDragEntered += HandleDragEntered;
            _slots[i].OnDragLeft += HandleDragLeft;
            _slots[i].OnCardDropped += HandleCardDropped;
            _slots[i].OnSlotDropped += HandleSlotDropped;
            _slots[i].OnDragStarted += HandleSlotDragStarted;
            _slots[i].OnDragOutChanged += HandleSlotDragOutChanged;
            _slots[i].OnDragEnded += HandleSlotDragEnded;
        }
        #endregion

        _skillView.Hide();
    }

    protected override void OnEnter()
    {
        ClearHeld();
        _mode = EFormationMode.Normal;
        _focusedId = null;
        _selectedSlot = FindOpenSlot();
        _isCursorInList = true;

        Screen.ListPanel.ShowStar = true;
        Screen.ListPanel.AllowDrag = true;
        Screen.ListPanel.SetColumns(ColumnCount);
        Subscribe();
        SubscribeInput();
    }

    protected override void OnExit()
    {
        ClearHeld();
        _mode = EFormationMode.Normal;
        _skillView.Hide();
        _skillInfoPopup.Close();
        Unsubscribe();
        UnsubscribeInput();
    }

    /// <summary>
    /// 뒤로가기를 한 단계씩 되돌린다. 되돌릴 것이 없으면 false (공통 화면이 닫음)
    /// </summary>
    public override bool HandleBack()
    {
        if (_actionSlot != NoSlot)
        {
            GameObject target = IsHoldingCard ? Screen.ListPanel.FindCard(_heldId) : _slots[_actionSlot].Button.gameObject;
            _actionSlot = NoSlot;
            RefreshAndSelect(target);
            return true;
        }

        if (IsHoldingCard || _heldSlot != NoSlot)
        {
            GameObject target = IsHoldingCard ? Screen.ListPanel.FindCard(_heldId) : _slots[_heldSlot].Button.gameObject;
            ClearHeld();
            RefreshAndSelect(target);
            return true;
        }

        if (IsSkillMode)
        {
            ExitSkillMode();
            return true;
        }

        if (IsTargetMode)
        {
            ExitTargetMode();
            return true;
        }

        return false;
    }

    // 목록의 첫 카드부터. 목록이 비었으면 슬롯
    public override GameObject GetFirstSelected()
    {
        GameObject card = Screen.ListPanel.FindCard(_focusedId);
        return card != null ? card : GetSlotObject();
    }

    /// <summary>
    /// 목록, 슬롯, 아래 버튼을 모두 팀원 데이터에서 다시 읽어 그린다.
    /// </summary>
    public override void Refresh()
    {
        DrawList();
        DrawSlots();
        DrawSkillView();
        DrawTargetPickers();
        DrawButtons();
        DrawSlotStates();
        LinkNavigation();
    }
    #endregion

    #region 아래 버튼
    private void OnClickSkill()
    {
        EnterSkillMode();
    }

    private void OnClickTarget()
    {
        if (IsTargetMode)
        {
            ExitTargetMode();
        }
        else
        {
            EnterTargetMode();
        }
    }

    // 능력치 비교: 고른 슬롯의 동료가 든 총기와, 들고 있거나 커서가 마지막에 있던 총기
    private void OnClickCompare()
    {
        string currentId = CFormationReader.GetCompanionGun(CFormationReader.GetSlotCompanion(_selectedSlot));
        Screen.ComparePopup.Open(Screen.Source, currentId, IsHoldingCard ? _heldId : _focusedId);
    }

    private void OnClickAuto()
    {
        ReleaseHeld();
        string question = IsGunMode
            ? AutoGunQuestion
            : string.Format(AutoCompanionQuestionFormat, CFormationBulkEdit.GetAutoFillCount());
        Screen.ConfirmDialog.SetTitle(IsGunMode ? AutoGunTitle : AutoCompanionTitle)
            .Open(question, ApplyText, CancelText, AutoFill, null);
    }

    private void OnClickClear()
    {
        ReleaseHeld();
        string title = IsGunMode ? ClearGunTitle : ClearCompanionTitle;
        string question = IsGunMode ? ClearGunQuestion : ClearCompanionQuestion;
        string confirm = IsGunMode ? ClearGunText : ClearCompanionConfirmText;
        Screen.ConfirmDialog.SetTitle(title)
            .Open(question, confirm, CancelText, ClearAll, null);
    }

    private void AutoFill()
    {
        // 칸마다 오는 알림에 화면을 다시 그리지 않고, 끝난 뒤 한 번만 그림
        Unsubscribe();
        CFormationBulkEdit.AutoFill(IsGunMode);
        Subscribe();
        FinishBulkEdit();
    }

    private void ClearAll()
    {
        Unsubscribe();
        CFormationBulkEdit.ClearAll(IsGunMode);
        Subscribe();
        FinishBulkEdit();
    }

    private void FinishBulkEdit()
    {
        Screen.ListPanel.ResetOrder();
        _selectedSlot = FindOpenSlot();
        Screen.Refresh();
        CUISelection.Select(GetFirstSelected());
    }
    #endregion

    #region 팀원 데이터 구독
    private void Subscribe()
    {
        _subscribedParty = CPartyManager.Instance;
        _subscribedEquipment = CEquipmentManager.Instance;

        if (_subscribedParty != null)
        {
            _subscribedParty.Party.OnChanged += Screen.Refresh;
        }

        if (_subscribedEquipment != null)
        {
            _subscribedEquipment.OnCompanionGunChanged += HandleCompanionGunChanged;
        }

        Screen.ListPanel.OnCardDragStarted += HandleCardDragStarted;
        Screen.ListPanel.OnCardDragEnded += HandleCardDragEnded;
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

        Screen.ListPanel.OnCardDragStarted -= HandleCardDragStarted;
        Screen.ListPanel.OnCardDragEnded -= HandleCardDragEnded;
    }

    private void HandleCompanionGunChanged(string companionId, CEquipmentData gun)
    {
        Screen.Refresh();
    }
    #endregion

    #region 단축키 (CCampInputHandler)
    private void SubscribeInput()
    {
        CCampInputHandler input = CCampInputHandler.Instance;

        if (input != null)
        {
            input.OnSlot += HandleSlotKey;
            input.OnNextFloor += HandleInfoKey;
        }
    }

    private void UnsubscribeInput()
    {
        CCampInputHandler input = CCampInputHandler.Instance;

        if (input != null)
        {
            input.OnSlot -= HandleSlotKey;
            input.OnNextFloor -= HandleInfoKey;
        }
    }

    // Slot1~4 입력
    private void HandleSlotKey(int slot)
    {
        if (Screen.IsTop && slot >= 0 && slot < _slots.Length)
        {
            PressSlot(slot);
        }
    }

    // NextFloor 입력: 스킬 변경, 스킬 상세정보, 능력치 비교
    private void HandleInfoKey()
    {
        if (!Screen.IsTop)
        {
            return;
        }

        if (IsSkillMode)
        {
            OpenSkillInfo(_skillView.FocusedStar);
        }
        else if (IsGunMode && _compareButton.interactable)
        {
            OnClickCompare();
        }
        else if (!IsGunMode && _skillButton.interactable)
        {
            EnterSkillMode();
        }
    }
    #endregion

    #region 선택
    private void RefreshAndSelect(GameObject target)
    {
        Screen.Refresh();
        CUISelection.Select(target);
    }

    // 고른 슬롯, 없으면 첫 슬롯
    private GameObject GetSlotObject()
    {
        return _slots[Mathf.Max(0, _selectedSlot)].Button.gameObject;
    }

    // 커서가 목록 카드에 있는지. 선택이 비어 있으면 마지막 상태를 유지한다.
    private bool IsCursorInList()
    {
        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        return selected != null ? Screen.ListPanel.IsCard(selected) : _isCursorInList;
    }
    #endregion
}
