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
    private const string EquippedCaptionText = "알파 장착 총기";
    private const string CompareTitleFormat = "고른 총기와 비교 ({0})";
    private const string CompareSameText = "지금 장착 중인 총기입니다.";
    private const string AlphaBadge = "알파";
    private const string PartyBadgeFormat = "편성 {0}";
    private const string OtherCompanionBadge = "동료 장착";
    private const string AlreadyEquippedText = "이미 알파가 들고 있는 총기입니다.";
    private const string EquippedFormat = "{0}을(를) 장착했습니다.";
    private const string TakeQuestionFormat = "{0}이(가) 들고 있는 총기입니다.\n알파에게 옮길까요?\n({0}은(는) 기본 총기로 싸웁니다)";
    private const string TakeConfirmText = "옮기기";
    private const string CancelText = "취소";
    private const string NoValueText = "-";
    #endregion

    #region 인스펙터
    [SerializeField] private TMP_Text _captionLabel;
    [SerializeField] private TMP_Text _compareTitle;
    [Tooltip("비교 줄 5개 (공격력, 연사 배율, 관통력, 치명타 확률, 치명타 배율 순)")]
    [SerializeField] private CStatRowView[] _compareRows;
    [SerializeField] private TMP_Text _messageLabel;
    [SerializeField] private Button _confirmButton;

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

    private CCompanionUpgradeStyle _style;

    private void LateUpdate()
    {
        _style?.RefreshFocus();
    }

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
        #endregion

        _captionLabel.text = EquippedCaptionText;
        _style = Screen.GetComponentInChildren<CCompanionUpgradeStyle>(true);
        if (_style != null)
        {
            _style.PreparePartButtons(_confirmButton);
            _style.PreparePanel(_compareTitle.transform.parent);
            _captionLabel.rectTransform.anchoredPosition = new Vector2(404f, -140f);
            _captionLabel.alignment = TextAlignmentOptions.Right;
            _captionLabel.color = _compareTitle.color = _changedColor = _style.Accent;
            _compareTitle.fontStyle = _captionLabel.fontStyle = FontStyles.Bold;
        }
    }

    protected override void OnEnter()
    {
        _style?.Apply(Screen.ListPanel, Screen.ZoneName);
        _messageLabel.text = string.Empty;
        Subscribe();
    }

    protected override void OnExit()
    {
        _style?.Restore();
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
        _style?.DrawIdentity(equipped);
        DrawCompare();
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

        bool hasCurrent = current.Data != null;
        bool hasCandidate = candidate.Data != null;

        _compareTitle.text = hasCandidate ? string.Format(CompareTitleFormat, candidate.Data.displayName) : string.Empty;

        _rows.Clear();
        _rows.Add(new CStatRow(CStatText.AttackLabel, hasCurrent ? CStatText.Attack(current.Stat) : NoValueText, hasCandidate ? CStatText.Attack(candidate.Stat) : NoValueText));
        _rows.Add(new CStatRow(CStatText.FireRateLabel, hasCurrent ? CStatText.FireRate(current.Stat) : NoValueText, hasCandidate ? CStatText.FireRate(candidate.Stat) : NoValueText));
        _rows.Add(new CStatRow(CStatText.PenetrationLabel, hasCurrent ? CStatText.Penetration(current.Stat) : NoValueText, hasCandidate ? CStatText.Penetration(candidate.Stat) : NoValueText));
        _rows.Add(new CStatRow(CStatText.CritChanceLabel, hasCurrent ? CStatText.CritChance(current.Stat) : NoValueText, hasCandidate ? CStatText.CritChance(candidate.Stat) : NoValueText));
        _rows.Add(new CStatRow(CStatText.CritDamageLabel, hasCurrent ? CStatText.CritDamage(current.Stat) : NoValueText, hasCandidate ? CStatText.CritDamage(candidate.Stat) : NoValueText));

        for (int i = 0; i < _compareRows.Length; i++)
        {
            bool hasRow = i < _rows.Count;
            _compareRows[i].gameObject.SetActive(hasRow);

            if (hasRow)
            {
                _compareRows[i].Setup(_rows[i], _changedColor, _normalColor);
            }
        }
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
            string question = string.Format(TakeQuestionFormat, CFormationReader.GetCompanionName(owner));
            Screen.ConfirmDialog.Open(question, TakeConfirmText, CancelText, EquipPending, null);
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

        if (string.IsNullOrEmpty(owner))
        {
            return string.Empty;
        }

        int slot = CFormationReader.FindPartySlot(owner);
        return slot >= 0 ? string.Format(PartyBadgeFormat, slot + 1) : OtherCompanionBadge;
    }
    #endregion

    #region 버튼
    private void OnClickConfirm()
    {
        Screen.Close();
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
