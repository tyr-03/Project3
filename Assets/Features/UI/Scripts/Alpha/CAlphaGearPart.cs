using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[무기고 알파 탭: 알파가 들 총기 고르기]
- 왼쪽 위 그림 칸은 알파가 지금 든 총기, 그 아래는 "지금 총기 / 오른쪽 목록에서 고른 총기" 스탯 비교
- 오른쪽 보유 총기 카드를 누르면 바로 장착한다. (편성처럼 누를 때마다 팀원 함수가 저장)
- 동료가 든 총기를 누르면 확인 창으로 묻는다. 옮기면 그 동료는 총 없이(기본 총기로) 싸운다.
- 알파는 언제나 총을 든다. 그래서 빼기 버튼이 없다.
- 그림 칸을 줄이고 아래에 "총기 비교" 표(▲▼), "현재 장착 → 교체 후보" 카드, 자동 장착 / 닫기 버튼을 둔다.
- 장착 규칙(동료 총기 가져오기 등)은 팀원 CEquipmentManager.Equip이 정한다. UI는 부른 뒤 다시 그린다.

[카드 표시]
알파가 든 총기 = "알파" + 테두리, 편성된 동료가 든 총기 = "편성 n", 편성하지 않은 동료가 든 총기 = "동료 장착"
*/
#endregion
/// <summary>
/// 무기고 공통 화면의 알파 탭. 알파가 들 총기를 보유 목록에서 골라 장착한다.
/// 사용 방법
///  - UICampManage 프리팹 안 AlphaGearPart 오브젝트에 있다. 무기고 구역의 parts 첫 칸에 연결한다.
///  - 무기고 구역의 목록 제공자(총기)를 Screen에서 빌려 쓴다.
/// </summary>
public class CAlphaGearPart : CCampManagePart
{
    #region 상수
    private const string PartTitle = "알파";
    private const string TitleText = "알파 장비";
    private const string EquippedCaptionText = "<style=Accent>✓</style> 현재 장착";
    private const string CompareTitleText = "총기 비교";
    private const string CurrentHeaderText = "현재 장착";
    private const string CandidateHeaderText = "교체 후보";
    private const string CloseText = "닫기";
    private const string AutoText = "자동 장착";
    private const string AutoSameText = "가장 좋은 총기를 장착합니다.";
    private const string AlphaBadge = "✓ 알파 장착";
    private const string AlreadyEquippedText = "이미 알파가 들고 있는 총기입니다.";
    private const string EquippedFormat = "{0}을(를) 장착했습니다.";
    private const string TakeTitle = "총기 장착 변경";
    private const string TakeQuestionFormat = "{0}의 <hl>{1}</hl>을(를) 알파에게 옮길까요?";
    private const string TakeDetailFormat = "{0} 장착 총기";
    private const string BasicGunText = "기본 총기";
    private const string TakeConfirmText = "옮기기";
    private const string CancelText = "취소";
    #endregion

    #region 인스펙터
    [SerializeField] private TMP_Text _captionLabel;
    [SerializeField] private TMP_Text _compareTitle;
    [Tooltip("비교 줄 5개 (공격력, 연사 배율, 관통력, 치명타 확률, 치명타 배율 순)")]
    [SerializeField] private CStatRowView[] _compareRows;
    [SerializeField] private TMP_Text _messageLabel;
    [SerializeField] private Button _confirmButton;

    [Header("총기 비교·교체 카드 (없어도 됨)")]
    [Tooltip("비교 표 머리의 \"현재 장착\" / \"교체 후보\"")]
    [SerializeField] private TMP_Text _currentHeader;
    [SerializeField] private TMP_Text _candidateHeader;
    [Tooltip("이름 줄 아래 등급색 줄")]
    [SerializeField] private Image _nameLine;
    [Tooltip("아래 \"현재 장착 → 교체 후보\" 작은 카드")]
    [SerializeField] private CAlphaSwapCard _currentCard;
    [SerializeField] private CAlphaSwapCard _candidateCard;
    [SerializeField] private GameObject _swapArrow;
    [SerializeField] private Button _autoButton;
    [Tooltip("비교 표가 있을 때 그림 칸 높이")]
    [SerializeField] private float _compactPortraitHeight = 342f;

    [Header("비교 오른쪽 값 색 (다름 / 같음)")]
    [SerializeField] private Color _changedColor = new Color(0.31f, 0.70f, 0.91f, 1.0f);
    [SerializeField] private Color _normalColor = new Color(0.91f, 0.93f, 0.95f, 1.0f);
    #endregion

    #region 내부 변수
    private CEquipmentManager _subscribedEquipment;     // 장착 알림을 받고 있는 매니저 (끌 때 같은 대상에서 끄기 위해)
    private string _pendingGunId;                       // 확인 창에서 옮기기를 기다리는 총기
    private readonly List<CStatRow> _rows = new List<CStatRow>();
    #endregion

    #region 프로퍼티
    public override string PartName => PartTitle;
    private CListSource Source => Screen.Source;
    #endregion

    protected override void OnSetup()
    {
        #region NullCheck
        if (_captionLabel == null || _compareTitle == null || _compareRows == null || _compareRows.Length < 5
            || _messageLabel == null || _confirmButton == null)
        {
            Debug.LogError("[AlphaGearPart] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        _confirmButton.onClick.AddListener(OnClickConfirm);
        if (_autoButton != null)
        {
            _autoButton.onClick.AddListener(OnClickAuto);
        }
        #endregion

        _captionLabel.text = EquippedCaptionText;
        SetButtonText(_confirmButton, CloseText);
        SetButtonText(_autoButton, AutoText);
        bool isTable = _currentHeader != null && _candidateHeader != null;
        if (isTable)
        {
            _currentHeader.text = CurrentHeaderText;
            _candidateHeader.text = CandidateHeaderText;
        }

        if (Style != null)
        {
            _changedColor = Style.Accent;
        }
    }

    private static void SetButtonText(Button button, string text)
    {
        TMP_Text label = button != null ? button.GetComponentInChildren<TMP_Text>(true) : null;
        if (label != null)
        {
            label.text = text;
        }
    }

    protected override void OnEnter()
    {
        Style?.SetCompactPortrait(_compactPortraitHeight);
        _messageLabel.text = string.Empty;
        Subscribe();
    }

    protected override void OnExit()
    {
        Style?.SetCompactPortrait(0f);
        _pendingGunId = null;
        Unsubscribe();
    }

    public override string GetTitle(bool isGunMode)
    {
        return TitleText;
    }

    // 고른 카드부터 조작 (목록이 비었으면 확인 버튼)
    public override GameObject GetFirstSelected()
    {
        GameObject card = Screen.ListPanel.FindCard(Screen.SelectedId);
        return card != null ? card : _confirmButton.gameObject;
    }

    public override void OnZoneChanged()
    {
        _messageLabel.text = string.Empty;
    }

    /// <summary>
    /// 목록(표시 덮어쓰기), 왼쪽 위 장착 총기, 비교를 다시 그린다.
    /// </summary>
    public override void Refresh()
    {
        List<CUpgradeEntry> list = Screen.ListPanel.GetList();
        string equippedId = GetEquippedId();

        for (int i = 0; i < list.Count; i++)
        {
            list[i].badge = GetBadge(list[i].id, equippedId);
            list[i].isMarked = list[i].id == equippedId;
        }

        // 고른 카드가 목록에 없으면 알파가 든 총기부터
        if (CCampManageScreen.FindIndex(list, Screen.SelectedId) < 0)
        {
            Screen.SelectedId = CCampManageScreen.FindIndex(list, equippedId) >= 0 ? equippedId : (list.Count > 0 ? list[0].id : null);
        }

        Screen.ListPanel.Draw(list, Screen.SelectedId, ShowCompare, OnCardClicked);
        CUpgradeEntry equipped = string.IsNullOrEmpty(equippedId) ? null : Source.Get(equippedId);
        Screen.DrawEntry(equipped);
        Style?.DrawIdentity(equipped);

        if (_nameLine != null)
        {
            _nameLine.gameObject.SetActive(equipped != null && Style != null);
            if (equipped != null && Style != null)
            {
                _nameLine.color = Style.GetGradeColor(equipped.grade);
            }
        }

        DrawCompare();
    }

    // 아래 "현재 장착 → 교체 후보" 카드. 고른 총기가 지금 총기면 후보 카드와 화살표를 끈다
    private void DrawSwap()
    {
        if (_currentCard == null || _candidateCard == null)
        {
            return;
        }

        string equippedId = GetEquippedId();
        CUpgradeEntry current = string.IsNullOrEmpty(equippedId) ? null : Source.Get(equippedId);
        bool isOther = !string.IsNullOrEmpty(Screen.SelectedId) && Screen.SelectedId != equippedId;
        CUpgradeEntry candidate = isOther ? Source.Get(Screen.SelectedId) : null;

        _currentCard.Draw(current, Style);
        _candidateCard.Draw(candidate, Style);

        if (_swapArrow != null)
        {
            _swapArrow.SetActive(current != null && candidate != null);
        }
    }

    #region 비교
    // 카드를 옮겨 다니면(고르기) 비교만 바뀜
    private void ShowCompare(string gunId)
    {
        Screen.SelectedId = gunId;
        Screen.ListPanel.SetSelected(gunId);
        DrawCompare();
    }

    // 왼쪽 = 알파가 든 총기, 오른쪽 = 고른 총기. 값은 팀원 GunListItem.Stat(레벨·성급 반영)
    private void DrawCompare()
    {
        CEquipmentManager equipment = CEquipmentManager.Instance;
        GunListItem current = new GunListItem();
        GunListItem candidate = new GunListItem();

        if (equipment != null)
        {
            if (equipment.HasEquippedGun)
            {
                current = equipment.GetGun(equipment.EquippedGunId);
            }

            if (!string.IsNullOrEmpty(Screen.SelectedId))
            {
                candidate = equipment.GetGun(Screen.SelectedId);
            }
        }

        bool hasCandidate = candidate.Data != null;

        bool isTable = _currentHeader != null;
        _compareTitle.text = isTable || hasCandidate ? CompareTitleText : string.Empty;

        FillGunCompareRows(_rows, current, candidate);

        for (int i = 0; i < _compareRows.Length; i++)
        {
            bool hasRow = i < _rows.Count;
            _compareRows[i].gameObject.SetActive(hasRow);

            if (hasRow)
            {
                // 좋아짐 ▲초록 / 나빠짐 ▼빨강
                _compareRows[i].Setup(_rows[i], _changedColor, _normalColor, isTable);
            }
        }

        DrawSwap();
    }
    #endregion

    #region 장착
    // 카드를 누르면 바로 장착. 동료가 든 총기면 먼저 묻는다
    private void OnCardClicked(string gunId)
    {
        CEquipmentManager equipment = CEquipmentManager.Instance;
        Screen.SelectedId = gunId;

        if (equipment == null)
        {
            _messageLabel.text = CFormationReader.NotReadyText;
            return;
        }

        if (equipment.EquippedGunId == gunId)
        {
            _messageLabel.text = AlreadyEquippedText;
            DrawCompare();
            return;
        }

        string owner = equipment.GetCompanionUsingGun(gunId);

        if (!string.IsNullOrEmpty(owner))
        {
            _pendingGunId = gunId;
            string ownerName = CFormationReader.GetCompanionName(owner);
            string gunName = CFormationReader.GetGunName(gunId);
            string question = string.Format(TakeQuestionFormat, ownerName, gunName);
            // 옮기면 원래 주인은 기본 총기로 싸운다 (상세 줄: 주인 장착 총기 현재 → 이후)
            Screen.ConfirmDialog
                .SetStyle(TakeTitle, EConfirmTone.Info)
                .SetDetail(string.Format(TakeDetailFormat, ownerName), gunName, BasicGunText)
                .Open(question, TakeConfirmText, CancelText, EquipPending, null);
            return;
        }

        Equip(gunId);
    }

    private void EquipPending()
    {
        string gunId = _pendingGunId;
        _pendingGunId = null;

        if (!string.IsNullOrEmpty(gunId) && Screen.IsOpen)
        {
            Equip(gunId);
        }
    }

    private void Equip(string gunId)
    {
        EquipmentEquipResult result = CEquipmentManager.Instance.Equip(gunId);
        string reason = CFormationReader.EquipmentResultText(result);

        _messageLabel.text = string.IsNullOrEmpty(reason) ? string.Format(EquippedFormat, CFormationReader.GetGunName(gunId)) : reason;
        Screen.Refresh();
    }
    #endregion

    #region 카드 표시
    private static string GetEquippedId()
    {
        CEquipmentManager equipment = CEquipmentManager.Instance;
        return equipment != null && equipment.HasEquippedGun ? equipment.EquippedGunId : null;
    }

    private static string GetBadge(string gunId, string equippedId)
    {
        if (gunId == equippedId)
        {
            return AlphaBadge;
        }

        CEquipmentManager equipment = CEquipmentManager.Instance;
        string owner = equipment != null ? equipment.GetCompanionUsingGun(gunId) : null;
        return CFormationReader.GetGunOwnerBadge(owner);
    }
    #endregion

    #region 버튼
    private void OnClickConfirm()
    {
        Screen.Close();
    }

    // 편성의 총기 자동 장착과 같은 기준: 레벨이 높은 순, 같으면 등급 순 (동료가 든 총기는 가져오지 않음)
    private void OnClickAuto()
    {
        CEquipmentManager equipment = CEquipmentManager.Instance;
        if (equipment == null)
        {
            _messageLabel.text = CFormationReader.NotReadyText;
            return;
        }

        string bestId = null;
        int bestLevel = 0;
        Grade bestGrade = default(Grade);

        foreach (GunListItem item in equipment.GetGunList(EquipmentSortType.Level))
        {
            if (item.Data == null || (!item.IsEquipped && item.IsEquippedByCompanion))
            {
                continue;
            }

            // 첫 칸이 가장 좋은 총기. 지금 든 총기가 레벨·등급이 같으면 그대로 둔다
            if (bestId == null || (item.IsEquipped && item.Level == bestLevel && item.Data.grade == bestGrade))
            {
                bestId = item.Id;
                bestLevel = item.Level;
                bestGrade = item.Data.grade;
            }
        }

        if (bestId == null || bestId == equipment.EquippedGunId)
        {
            _messageLabel.text = AutoSameText;
            return;
        }

        Screen.SelectedId = bestId;
        Equip(bestId);
    }
    #endregion

    #region 장착 알림 (CEquipmentManager)
    private void Subscribe()
    {
        _subscribedEquipment = CEquipmentManager.Instance;

        if (_subscribedEquipment == null)
        {
            return;
        }

        _subscribedEquipment.OnEquippedGunChanged += HandleEquippedGunChanged;
        _subscribedEquipment.OnCompanionGunChanged += HandleCompanionGunChanged;
    }

    private void Unsubscribe()
    {
        if (_subscribedEquipment == null)
        {
            return;
        }

        _subscribedEquipment.OnEquippedGunChanged -= HandleEquippedGunChanged;
        _subscribedEquipment.OnCompanionGunChanged -= HandleCompanionGunChanged;
        _subscribedEquipment = null;
    }

    private void HandleEquippedGunChanged(CEquipmentData data)
    {
        Screen.Refresh();
    }

    private void HandleCompanionGunChanged(string companionId, CEquipmentData data)
    {
        Screen.Refresh();
    }
    #endregion
}
