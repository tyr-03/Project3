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
    private const string SummaryCaption = "현재 능력치 (기본 + 강화 + 장착 총기)";
    private const string GunCaption = "장착 총기";
    private const string GunInfoFormat = "{0} · Lv. {1}";
    private const string GunHintText = "무기고 알파 탭에서 변경";
    private const string NoGunText = "장착한 총기 없음";
    private const string HoneycombTitle = "스탯 강화";
    private const string LevelFormat = "Lv. {0}";
    private const string PreviewFormat = "{0} · 기본 {1} · 단계당 +{2}";
    private const string OwnedTitleText = "보유 복제 물질";
    private const string NeedTitleText = "필요 복제 물질";
    private const string BackText = "뒤로";
    private const string LevelUpText = "레벨업";
    private const string NoValueText = "-";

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

    [Header("아래")]
    [SerializeField] private TMP_Text _ownedTitle;
    [SerializeField] private TMP_Text _ownedValue;
    [SerializeField] private TMP_Text _needTitle;
    [SerializeField] private TMP_Text _needValue;
    [SerializeField] private TMP_Text _reasonLabel;
    [SerializeField] private Button _backButton;
    [SerializeField] private TMP_Text _backLabel;
    [SerializeField] private Button _levelUpButton;
    [SerializeField] private TMP_Text _levelUpLabel;
    [Tooltip("레벨업 버튼을 누르면 뜨는 창 (올릴 레벨 수 고르기)")]
    [SerializeField] private CLevelUpPopup _levelUpPopup;

    [Header("능력치 글자 색")]
    [SerializeField] private Color _textColor = new Color(0.91f, 0.93f, 0.95f, 1.0f);
    #endregion

    #region 내부 변수
    private CCompanionUpgradeStyle _style;
    private CAlphaStatCell _selectedCell;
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
            || _honeycombTitle == null || _cells == null || _cells.Length == 0 || _previewLabel == null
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
        _style = Screen.GetComponentInChildren<CCompanionUpgradeStyle>(true);
        if (_style != null)
        {
            _style.PreparePanel(_alphaNameLabel.transform.parent);
            _style.PreparePanel(_honeycombTitle.transform.parent);
            _style.PreparePanel(_gunNameLabel.transform.parent);
            _style.PreparePartButtons(_levelUpButton, _backButton);
            _summaryCaptionLabel.color = _gunCaptionLabel.color = _previewLabel.color = _style.Accent;
            _alphaNameLabel.fontStyle = _gunNameLabel.fontStyle = _honeycombTitle.fontStyle = FontStyles.Bold;
            _levelUpLabel.color = _textColor;
        }
    }

    protected override void OnEnter()
    {
        _style?.Apply(Screen.ListPanel, Screen.ZoneName);
        CPlayerUpgradeService.OnUpgraded += HandleUpgraded;
    }

    protected override void OnExit()
    {
        CPlayerUpgradeService.OnUpgraded -= HandleUpgraded;
        _levelUpPopup.Close();
        _style?.Restore();
    }

    private void OnDestroy()
    {
        CPlayerUpgradeService.OnUpgraded -= HandleUpgraded;

        if (_costTable != null)
        {
            Destroy(_costTable);
        }
    }

    private void LateUpdate()
    {
        _style?.RefreshFocus();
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
        DrawSummary();
        DrawGun();

        for (int i = 0; i < _cells.Length; i++)
        {
            DrawCell(_cells[i]);
        }

        DrawSelected();
    }

    #region 그리기
    // 알파 최종 능력치 (기본 + 강화 + 장착 총기)
    private void DrawSummary()
    {
        StatBlock stat = CPlayerUpgradeService.GetFinalStat();

        for (int i = 0; i < _summaryStats.Length; i++)
        {
            string value = FormatValue(GetStatValue(stat, _summaryStats[i]));
            CStatRow row = new CStatRow(GetStatName(_summaryStats[i]), value, string.Empty);
            _summaryRows[i].Setup(row, _textColor, _textColor);
        }
    }

    private void DrawGun()
    {
        CEquipmentManager equipment = CEquipmentManager.Instance;

        if (equipment == null || !equipment.HasEquippedGun)
        {
            _gunNameLabel.text = NoGunText;
            return;
        }

        GunListItem gun = equipment.GetGun(equipment.EquippedGunId);
        _gunNameLabel.text = gun.Data != null ? string.Format(GunInfoFormat, gun.Data.displayName, gun.Level) : NoGunText;
    }

    // 칸: 이름, 레벨, 값 (기본 + 강화)
    private void DrawCell(CAlphaStatCell cell)
    {
        CStatUpgradeData data = GetData(cell.Stat);
        string levelText = string.Format(LevelFormat, GetLevel(cell.Stat));
        string valueText = data != null ? FormatValue(data.GetValue(CPlayerUpgradeService.GetStep(cell.Stat))) : NoValueText;

        cell.Draw(GetStatName(cell.Stat), levelText, valueText);
    }

    // 고른 칸의 설명 줄과 아래 비용·버튼
    private void DrawSelected()
    {
        if (_style != null)
        {
            foreach (CAlphaStatCell cell in _cells)
            {
                cell.DrawSelection(cell == _selectedCell, _style.Accent);
            }
        }

        CStatUpgradeData data = GetData(_selectedCell.Stat);
        string statName = GetStatName(_selectedCell.Stat);

        _previewLabel.text = data != null ? string.Format(PreviewFormat, statName, FormatValue(data.baseValue), FormatValue(data.valuePerStep)) : statName;

        CCurrencyManager currency = CCurrencyManager.Instance;
        _ownedValue.text = currency != null ? currency.GetMaterial().ToString("N0") : NoValueText;

        PlayerUpgradeResult result = CPlayerUpgradeService.CheckUpgrade(_selectedCell.Stat);
        bool hasNext = result == PlayerUpgradeResult.Success || result == PlayerUpgradeResult.NotEnoughMaterial;

        _needValue.text = hasNext ? CPlayerUpgradeService.GetCost(_selectedCell.Stat).ToString("N0") : NoValueText;
        _reasonLabel.text = CPlayerUpgradeService.ResultText(result);
        _levelUpButton.interactable = result == PlayerUpgradeResult.Success;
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
            _reasonLabel.text = CPlayerUpgradeService.ResultText(result);
        }
    }

    private void HandleUpgraded(StatType stat)
    {
        Refresh();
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
