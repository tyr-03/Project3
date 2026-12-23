using UnityEngine;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[연구실 알파 탭: 알파 스탯 강화]
  왼쪽 : 알파 현재 능력치 6줄, 장착 총기 (총기 변경은 무기고 알파 탭)
  오른쪽: 6각형 벌집. 가운데 칸을 6칸(체력, 체력 재생, 공격력, 공격 속도, 치명타 확률, 치명타 배율)이 둘러싼다.
         칸마다 따로 복제 물질로 강화한다. 칸을 고르면 아래 줄에 그 스탯 설명, 누르면 레벨업
  아래 : 보유·필요 복제 물질, [뒤로] [레벨업]
- 목록·그림 칸은 쓰지 않는다(UsesList = false). 공통 화면이 숨기고, 이 파트가 자기 배치를 가진다.
- 강화 단계마다 늘어나는 값은 팀원 강화 데이터(CStatUpgradeData, CGameDatabase.GetStatUpgrade)에서 읽는다.

- 강화 단계, 비용, 강화 실행, 최종 능력치는 CPlayerUpgradeService에서 읽는다. 강화하면 OnUpgraded를 받아 다시 그린다.
- 화면의 레벨 = 강화 단계 + 1 (동료·총기처럼 Lv. 1부터 시작)
*/
#endregion
/// <summary>
/// 연구실 공통 화면의 알파 탭. 알파 능력치와 6각형 벌집 스탯 강화를 보여 준다.
/// 사용 방법
///  - UICampManage 프리팹 안 AlphaUpgradePart 오브젝트에 있다. 연구실 구역의 parts 첫 칸에 연결한다.
///  - 벌집 칸(CAlphaStatCell)은 _cells에 연결한다. 칸마다 자기 스탯을 인스펙터에서 정한다.
/// </summary>
public class CAlphaUpgradePart : CCampManagePart
{
    #region 상수
    private const string PartTitle = "알파";
    private const string TitleText = "알파 강화";
    private const string AlphaName = "알파";
    private const string SummaryCaption = "현재 능력치   ·   기본 + 강화 + 장착 총기";
    // 알파 강화 화면 문구
    private const string CenterFormat = "<size=55%><color=#BFD1E0>{0}</color></size>\n{1}\n<size=45%><color=#BFD1E0>▼</color></size>\n<size=140%><style=Accent>{2}</style></size>";
    private const string CenterMaxFormat = "<size=55%><color=#BFD1E0>{0}</color></size>\n<size=140%><style=Accent>{1}</style></size>";
    private const string GunNameFormat = "{0}  <size=65%>Lv. {1}</size>";
    private const string PreviewStepFormat = "<b>{0}</b>    <color=#9FB3C3><size=85%>Lv. {1} → Lv. {2}</size></color>";
    private const string PreviewMaxFormat = "<b>{0}</b>    <color=#9FB3C3><size=85%>Lv. {1} (최대)</size></color>";
    private const string EffectFormat = "<color=#9FB3C3><size=85%>강화 효과</size></color>   <style=Accent><b><size=120%>{0}</size></b></style>";
    private const string PlusFormat = "+{0}";
    private const string PercentFormat = "{0}%";
    private const string PercentPointFormat = "{0}%p";
    private const string TimesFormat = "{0}배";
    private const string GunCaption = "장착 총기";
    private const string GunInfoFormat = "{0} · Lv. {1}";
    private const string GunHintText = "무기고 알파 탭에서 변경";
    private const string NoGunText = "장착한 총기 없음";
    private const string HoneycombTitle = "스탯 강화";
    private const string LevelFormat = "Lv. {0}";
    private const string MaxText = "최대";
    private const string OwnedTitleText = "보유 복제 물질";
    private const string NeedTitleText = "필요 복제 물질";
    private const string BackText = "뒤로";
    private const string LevelUpText = "레벨업";
    // 강화 사유 상자 문구
    private const string NoDataTitle = "강화 데이터 없음";
    private const string NoDataHint = "이 능력치는 아직 강화할 수 없습니다.";
    private const string MaxStepTitle = "최대 레벨 달성";
    private const string MaxStepHint = "더 이상 레벨을 올릴 수 없습니다.";
    private const string NotReadyTitle = "지금은 강화할 수 없음";
    private const string NotReadyHint = "강화 정보를 불러오지 못했습니다.";

    private const string HpName = "체력";
    private const string HpRegenName = "체력 재생";
    private const string AttackSpeedName = "공격 속도";
    #endregion

    #region 인스펙터
    [Header("왼쪽 (능력치, 장착 총기)")]
    [SerializeField] private TMP_Text _alphaNameLabel;
    [SerializeField] private TMP_Text _summaryCaptionLabel;
    [Tooltip("능력치 줄 6개 (체력, 체력 재생, 공격력, 공격 속도, 치명타 확률, 치명타 배율 순)")]
    [SerializeField] private CStatRowView[] _summaryRows;
    [SerializeField] private TMP_Text _gunCaptionLabel;
    [SerializeField] private TMP_Text _gunNameLabel;
    [SerializeField] private TMP_Text _gunHintLabel;

    [Header("오른쪽 (벌집)")]
    [SerializeField] private TMP_Text _honeycombTitle;
    [SerializeField] private CAlphaStatCell[] _cells;
    [SerializeField] private TMP_Text _previewLabel;
    [Tooltip("가운데 칸 글자 (고른 스탯의 지금 값 → 다음 값)")]
    [SerializeField] private TMP_Text _centerLabel;

    [Header("아래")]
    [SerializeField] private TMP_Text _ownedTitle;
    [SerializeField] private TMP_Text _ownedValue;
    [SerializeField] private TMP_Text _needTitle;
    [SerializeField] private TMP_Text _needValue;
    [SerializeField] private TMP_Text _reasonLabel;
    [SerializeField] private CUpgradeReasonBox _reasonBox;      // 있으면 사유를 상자로 (없어도 됨)
    [SerializeField] private Button _backButton;
    [SerializeField] private TMP_Text _backLabel;
    [SerializeField] private Button _levelUpButton;
    [SerializeField] private TMP_Text _levelUpLabel;
    [Tooltip("레벨업 버튼을 누르면 뜨는 창 (올릴 레벨 수 고르기)")]
    [SerializeField] private CLevelUpPopup _levelUpPopup;

    [Header("스탯 아이콘·강조 (없어도 됨)")]
    [Tooltip("스탯 아이콘 (StatType 순서: 체력, 체력 재생, 공격력, 공격 속도, 관통력, 치명타 확률, 치명타 배율). 강화 데이터 icon이 있으면 그걸 씀")]
    [SerializeField] private Sprite[] _statIcons;
    [Tooltip("왼쪽 능력치 줄 아이콘 (_summaryRows와 같은 순서)")]
    [SerializeField] private Image[] _summaryIcons;
    [Tooltip("왼쪽 능력치 줄 강조 (고른 스탯 줄만 켬)")]
    [SerializeField] private GameObject[] _summaryHighlights;
    [SerializeField] private TMP_Text _previewEffect;
    [SerializeField] private TMP_Text _gunGradeLabel;
    [SerializeField] private Image _gunArtBack;
    [SerializeField] private Image _gunArt;

    [Header("능력치 글자 색")]
    [SerializeField] private Color _textColor = new Color(0.91f, 0.93f, 0.95f, 1.0f);
    [Tooltip("왼쪽 능력치 제목·고르지 않은 아이콘 색")]
    [SerializeField] private Color _captionColor = new Color(0.75f, 0.82f, 0.88f, 1f);
    #endregion

    #region 내부 변수
    private CAlphaStatCell _selectedCell;
    private CCurrencyManager _currency;             // 알림을 켜 둔 재화 매니저 (끌 때 같은 대상에서 끄기 위해)
    private CUpgradeTableData _costTable;            // 레벨업 창에 넘길 비용 표 (고른 스탯의 비용으로 채움)
    private StatType[] _summaryStats =
    {
        StatType.Hp, StatType.HpRegen, StatType.Attack, StatType.AttackSpeed, StatType.CritChance, StatType.CritDamage
    };
    #endregion

    #region 프로퍼티
    public override string PartName => PartTitle;
    public override bool UsesList => false;
    #endregion

    protected override void OnSetup()
    {
        #region NullCheck
        if (_alphaNameLabel == null || _summaryCaptionLabel == null || _summaryRows == null || _summaryRows.Length < _summaryStats.Length
            || _gunCaptionLabel == null || _gunNameLabel == null || _gunHintLabel == null
            || _honeycombTitle == null || _cells == null || _cells.Length == 0 || _previewLabel == null || _centerLabel == null
            || _ownedTitle == null || _ownedValue == null || _needTitle == null || _needValue == null || _reasonLabel == null
            || _backButton == null || _backLabel == null || _levelUpButton == null || _levelUpLabel == null || _levelUpPopup == null)
        {
            Debug.LogError("[AlphaUpgradePart] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        _backButton.onClick.AddListener(Screen.RequestClose);
        _levelUpButton.onClick.AddListener(OnClickLevelUp);

        for (int i = 0; i < _cells.Length; i++)
        {
            _cells[i].OnSelected += HandleCellSelected;
            _cells[i].OnClicked += HandleCellClicked;
        }
        #endregion

        // 바뀌지 않는 글자
        _alphaNameLabel.text = AlphaName;
        _summaryCaptionLabel.text = SummaryCaption;
        _gunCaptionLabel.text = GunCaption;
        _gunHintLabel.text = GunHintText;
        _honeycombTitle.text = HoneycombTitle;
        _ownedTitle.text = OwnedTitleText;
        _needTitle.text = NeedTitleText;
        _backLabel.text = BackText;
        _levelUpLabel.text = LevelUpText;

        _selectedCell = _cells[0];
    }

    protected override void OnEnter()
    {
        CPlayerUpgradeService.OnUpgraded += HandleUpgraded;

        _currency = CCurrencyManager.Instance;

        if (_currency != null)
        {
            _currency.OnSaveRequested += HandleCurrencyChanged;
        }
    }

    protected override void OnExit()
    {
        Unsubscribe();
        _levelUpPopup.Close();
    }

    private void OnDestroy()
    {
        Unsubscribe();

        if (_costTable != null)
        {
            Destroy(_costTable);
        }
    }

    private void Unsubscribe()
    {
        CPlayerUpgradeService.OnUpgraded -= HandleUpgraded;

        if (_currency != null)
        {
            _currency.OnSaveRequested -= HandleCurrencyChanged;
            _currency = null;
        }
    }

    public override string GetTitle(bool isGunMode)
    {
        return TitleText;
    }

    // 마지막으로 고른 칸부터
    public override GameObject GetFirstSelected()
    {
        return _selectedCell.gameObject;
    }

    /// <summary>
    /// 능력치, 장착 총기, 벌집 칸, 비용을 다시 그린다.
    /// </summary>
    public override void Refresh()
    {
        DrawGun();

        for (int i = 0; i < _cells.Length; i++)
        {
            DrawCell(_cells[i]);
        }

        DrawSelected();
    }

    #region 그리기
    // 알파 최종 능력치 (기본 + 강화 + 장착 총기). 고른 스탯 줄은 강조한다
    private void DrawSummary()
    {
        StatBlock finalStat = CPlayerUpgradeService.GetFinalStat();

        for (int i = 0; i < _summaryStats.Length; i++)
        {
            StatType stat = _summaryStats[i];
            CStatUpgradeData data = GetData(stat);
            bool selected = _selectedCell.Stat == stat;
            string value = data != null ? FormatStat(stat, GetStatValue(finalStat, stat)) : NoValueText;
            CStatRow row = new CStatRow(GetStatName(stat), string.Empty, value);
            _summaryRows[i].Setup(row, _textColor, _textColor);

            if (_summaryIcons != null && i < _summaryIcons.Length && _summaryIcons[i] != null)
            {
                _summaryIcons[i].sprite = GetIcon(stat, data);
                _summaryIcons[i].enabled = _summaryIcons[i].sprite != null;
                _summaryIcons[i].color = selected && Style != null ? Style.Accent : _captionColor;
            }

            if (_summaryHighlights != null && i < _summaryHighlights.Length && _summaryHighlights[i] != null)
            {
                _summaryHighlights[i].SetActive(selected);
            }
        }
    }

    private void DrawGun()
    {
        CEquipmentManager equipment = CEquipmentManager.Instance;
        GunListItem gun = equipment != null && equipment.HasEquippedGun ? equipment.GetGun(equipment.EquippedGunId) : new GunListItem();
        bool hasGun = gun.Data != null;

        if (_gunGradeLabel != null)
        {
            _gunGradeLabel.transform.parent.gameObject.SetActive(hasGun);
        }
        if (_gunArtBack != null)
        {
            _gunArtBack.gameObject.SetActive(hasGun && Style != null);
        }

        if (!hasGun)
        {
            _gunNameLabel.text = NoGunText;
            return;
        }

        if (_gunGradeLabel == null || Style == null)
        {
            _gunNameLabel.text = string.Format(GunInfoFormat, gun.Data.displayName, gun.Level);
            return;
        }

        // 등급 배지 + 종류 이름 + Lv, 오른쪽에 등급 바탕과 총기 그림
        CEquipmentData data = gun.Data;
        Color gradeColor = Style.GetGradeColor(data.grade);
        _gunGradeLabel.text = data.grade.ToString();
        _gunGradeLabel.color = gradeColor;
        Outline outline = _gunGradeLabel.transform.parent.GetComponent<Outline>();
        if (outline != null)
        {
            outline.effectColor = gradeColor;
        }

        string gunName = CNameText.RemoveGrade(data.displayName, data.grade);
        _gunNameLabel.text = string.Format(GunNameFormat, gunName, gun.Level);
        _gunArtBack.sprite = Style.GetGradeBackground(data.grade);
        _gunArt.sprite = Style.GetGunThumb(data.gunType, data.isTutorial);
        _gunArt.enabled = _gunArt.sprite != null;
    }

    // 칸: 아이콘, 이름, 레벨, 단계당 증가량 (최대 레벨이면 "최대")
    private void DrawCell(CAlphaStatCell cell)
    {
        CStatUpgradeData data = GetData(cell.Stat);
        string levelText = string.Format(LevelFormat, GetLevel(cell.Stat));
        string valueText = NoValueText;

        if (data != null)
        {
            bool isMax = data.IsMaxStep(CPlayerUpgradeService.GetStep(cell.Stat));
            valueText = isMax ? MaxText : FormatStep(cell.Stat, data.valuePerStep);
        }

        cell.Draw(GetStatName(cell.Stat), levelText, valueText, GetIcon(cell.Stat, data));
    }

    // 고른 칸에 따라 바뀌는 것: 칸 강조, 왼쪽 능력치, 가운데 칸, 설명 줄, 아래 비용·버튼
    private void DrawSelected()
    {
        if (Style != null)
        {
            foreach (CAlphaStatCell cell in _cells)
            {
                cell.DrawSelection(cell == _selectedCell, Style.Accent);
            }
        }

        DrawSummary();
        DrawPreview(GetData(_selectedCell.Stat));

        CCurrencyManager currency = CCurrencyManager.Instance;
        _ownedValue.text = currency != null ? currency.GetMaterial().ToString("N0") : NoValueText;

        // 다음 레벨이 있을 때만 비용을 보여 준다
        PlayerUpgradeResult result = CPlayerUpgradeService.CheckUpgrade(_selectedCell.Stat);
        bool hasNext = result == PlayerUpgradeResult.Success || result == PlayerUpgradeResult.NotEnoughMaterial;
        int cost = CPlayerUpgradeService.GetCost(_selectedCell.Stat);

        _needValue.text = hasNext ? cost.ToString("N0") : NoValueText;
        _levelUpButton.interactable = result == PlayerUpgradeResult.Success;
        DrawReason(result, cost);
    }

    // 가운데 칸(지금 값 → 다음 값)과 아래 설명 줄. 최대 레벨이면 지금 값만 보여 준다
    private void DrawPreview(CStatUpgradeData data)
    {
        StatType stat = _selectedCell.Stat;
        string statName = GetStatName(stat);
        string effect = string.Empty;

        if (data == null)
        {
            _centerLabel.text = statName;
            _previewLabel.text = statName;
        }
        else
        {
            int step = CPlayerUpgradeService.GetStep(stat);
            int level = GetLevel(stat);
            string value = FormatStat(stat, data.GetValue(step));

            if (data.IsMaxStep(step))
            {
                _centerLabel.text = string.Format(CenterMaxFormat, statName, value);
                _previewLabel.text = string.Format(PreviewMaxFormat, statName, level);
            }
            else
            {
                _centerLabel.text = string.Format(CenterFormat, statName, value, FormatStat(stat, data.GetValue(step + 1)));
                _previewLabel.text = string.Format(PreviewStepFormat, statName, level, level + 1);
                effect = string.Format(EffectFormat, FormatStep(stat, data.valuePerStep));
            }
        }

        if (_previewEffect != null)
        {
            _previewEffect.text = effect;
        }
    }

    // 강화할 수 없는 사유. 상자가 있으면 톤에 맞는 두 줄로, 없으면 글로 보여 준다
    private void DrawReason(PlayerUpgradeResult result, int cost)
    {
        if (_reasonBox == null)
        {
            _reasonLabel.text = CPlayerUpgradeService.ResultText(result);
            return;
        }

        _reasonLabel.text = string.Empty;

        _reasonBox.RestoreOwned();

        switch (result)
        {
            case PlayerUpgradeResult.Success:
                _reasonBox.Hide();
                break;

            case PlayerUpgradeResult.NotEnoughMaterial:
                int shortage = Mathf.Max(0, cost - CCurrencyManager.Instance.GetMaterial());
                _reasonBox.Show(CUpgradeReasonBox.ETone.Shortage, string.Format(CUpgradeReasonBox.MaterialShortFormat, shortage.ToString("N0")), CUpgradeReasonBox.MaterialShortHint);
                _reasonBox.TintOwned(_ownedValue);
                break;

            case PlayerUpgradeResult.MaxStep:
                _reasonBox.Show(CUpgradeReasonBox.ETone.Done, MaxStepTitle, MaxStepHint);
                break;

            case PlayerUpgradeResult.NoData:
                _reasonBox.Show(CUpgradeReasonBox.ETone.Blocked, NoDataTitle, NoDataHint);
                break;

            default:
                _reasonBox.Show(CUpgradeReasonBox.ETone.Blocked, NotReadyTitle, NotReadyHint);
                break;
        }
    }

    private Sprite GetIcon(StatType stat, CStatUpgradeData data)
    {
        if (data != null && data.icon != null)
        {
            return data.icon;
        }

        int index = (int)stat;
        return _statIcons != null && index >= 0 && index < _statIcons.Length ? _statIcons[index] : null;
    }

    // 스탯 값 → 화면 글자. 치명타 확률은 0.3 → 30%
    private static string FormatStat(StatType stat, float value)
    {
        switch (stat)
        {
            case StatType.CritChance:
                return string.Format(PercentFormat, FormatValue(value * 100f));

            case StatType.CritDamage:
                return string.Format(TimesFormat, value.ToString("0.0#"));

            case StatType.AttackSpeed:
                return value.ToString("0.00");

            case StatType.HpRegen:
                return value.ToString("0.0#");

            default:
                return FormatValue(value);
        }
    }

    // 단계당 증가량 → 화면 글자. 치명타 확률은 0.01 → +1%p
    private static string FormatStep(StatType stat, float value)
    {
        string text = FormatValue(value);

        switch (stat)
        {
            case StatType.CritChance:
                text = string.Format(PercentPointFormat, FormatValue(value * 100f));
                break;

            case StatType.CritDamage:
                text = string.Format(TimesFormat, text);
                break;
        }

        return string.Format(PlusFormat, text);
    }
    #endregion

    #region 벌집 칸
    private void HandleCellSelected(CAlphaStatCell cell)
    {
        _selectedCell = cell;
        DrawSelected();
    }

    private void HandleCellClicked(CAlphaStatCell cell)
    {
        _selectedCell = cell;
        DrawSelected();
        OnClickLevelUp();
    }

    // 레벨업 창에서 올릴 레벨 수를 고르고 강화 (강화할 수 없으면 사유는 아래 줄에 이미 보임)
    private void OnClickLevelUp()
    {
        // 창을 닫을 때 포커스가 이동해도 확인한 스탯만 강화한다.
        StatType stat = _selectedCell.Stat;

        if (CPlayerUpgradeService.CheckUpgrade(stat) == PlayerUpgradeResult.Success)
        {
            _levelUpPopup.Open(CreateEntry(stat), count => LevelUp(stat, count));
        }
    }

    // 성공하면 OnUpgraded로 다시 그려짐. 실패 사유만 표시
    private void LevelUp(StatType stat, int count)
    {
        PlayerUpgradeResult result = CPlayerUpgradeService.TryUpgrade(stat, count);

        if (result != PlayerUpgradeResult.Success)
        {
            DrawReason(result, CPlayerUpgradeService.GetCost(stat, count));
        }
    }

    private void HandleUpgraded(StatType stat)
    {
        Refresh();
    }

    // 재화가 바뀌면 보유 수치, 버튼, 사유를 다시 그림
    private void HandleCurrencyChanged()
    {
        DrawSelected();
    }

    // 레벨업 창이 읽는 값. 창은 강화 표(레벨 1 비용 = baseLevelUpCost)로 비용을 세므로 스탯 비용을 같은 표로 옮긴다.
    private CUpgradeEntry CreateEntry(StatType stat)
    {
        CStatUpgradeData data = GetData(stat);
        int level = GetLevel(stat);
        int remaining = CPlayerUpgradeService.GetRemainingSteps(stat);

        if (_costTable == null)
        {
            _costTable = ScriptableObject.CreateInstance<CUpgradeTableData>();
        }

        _costTable.baseLevelUpCost = data.baseCost;
        _costTable.levelUpCostGrowth = data.costGrowth;

        return new CUpgradeEntry
        {
            id = data.Id,
            displayName = GetStatName(stat),
            level = level,
            levelCap = remaining == int.MaxValue ? int.MaxValue : level + remaining,
            isAtLevelCap = remaining <= 0,
            levelUpCost = CPlayerUpgradeService.GetCost(stat),
            ownedMaterial = CCurrencyManager.Instance.GetMaterial(),
            upgradeTable = _costTable
        };
    }
    #endregion

    #region 데이터 읽기
    private static CStatUpgradeData GetData(StatType stat)
    {
        return CGameDatabase.Instance != null ? CGameDatabase.Instance.GetStatUpgrade(stat) : null;
    }

    private static int GetLevel(StatType stat)
    {
        return CPlayerUpgradeService.GetStep(stat) + 1;
    }

    private static float GetStatValue(StatBlock stat, StatType type)
    {
        switch (type)
        {
            case StatType.Hp:
                return stat.hp;

            case StatType.HpRegen:
                return stat.hpRegen;

            case StatType.Attack:
                return stat.attack;

            case StatType.AttackSpeed:
                return stat.attackSpeed;

            case StatType.Penetration:
                return stat.penetration;

            case StatType.CritChance:
                return stat.critChance;

            case StatType.CritDamage:
                return stat.critDamage;

            default:
                return 0f;
        }
    }

    private static string FormatValue(float value)
    {
        return value.ToString("0.##");
    }

    private static string GetStatName(StatType stat)
    {
        switch (stat)
        {
            case StatType.Hp:
                return HpName;

            case StatType.HpRegen:
                return HpRegenName;

            case StatType.Attack:
                return CStatText.AttackLabel;

            case StatType.AttackSpeed:
                return AttackSpeedName;

            case StatType.Penetration:
                return CStatText.PenetrationLabel;

            case StatType.CritChance:
                return CStatText.CritChanceLabel;

            case StatType.CritDamage:
                return CStatText.CritDamageLabel;

            default:
                return stat.ToString();
        }
    }
    #endregion
}
