using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[연구실 알파 탭: 알파 능력치 강화]
  왼쪽  : 육각 그래프. 올린 레벨을 최대 레벨에 대한 비율로 그리고, 꼭짓점마다 "지금 / 최대" 레벨을 적는다.
  오른쪽: 벌집. 여섯 칸이 능력치이고, 가운데 칸은 커서가 있는 능력치의 오르는 양과 비용을 보여 주기만 한다.
          칸을 누르면 레벨업 창이 열린다. 지금 강화할 수 없는 칸은 어둡고 눌러도 아무 일이 없다.
- 그래프의 꼭짓점과 벌집의 칸은 같은 방향, 같은 순서다. (위부터 시계 방향)
- 공통 화면의 목록과 왼쪽 상세는 쓰지 않고 자기 배치를 가진다.

[값]
- 레벨은 팀원 강화 서비스(CPlayerUpgradeService)의 단계 그대로다. 0부터 시작한다.
- 능력치는 알파 자신의 값이다. 들고 있는 총기의 능력치는 넣지 않는다.
- 레벨마다의 값과 비용은 팀원 강화 데이터(CStatUpgradeData)에서 읽는다.
*/
#endregion
/// <summary>
/// 연구실 공통 화면의 알파 탭. 육각 그래프와 벌집으로 알파 능력치를 보여 주고 강화한다.
/// 사용 방법
///  - UICampManage 프리팹 안 AlphaUpgradePart 오브젝트에 있다. 연구실 구역의 parts 첫 칸에 연결한다.
///  - _cells와 _axes는 그래프(_graph)의 꼭짓점과 같은 순서로 연결한다. 칸마다 자기 능력치를 인스펙터에서 정한다.
/// </summary>
public class CAlphaUpgradePart : CCampManagePart
{
    [Serializable]
    private struct GraphAxis
    {
        public Image background;
        public TMP_Text levelLabel;
    }

    #region 상수
    private const string PartTitle = "알파";
    private const string PopupTitleFormat = "{0} 강화";
    private const string LevelFormat = "{0}<size=20> / {1}</size>";
    private const string GainFormat = "+{0}";
    private const string MaxText = "MAX";
    #endregion

    #region 인스펙터
    [SerializeField] private CUIArtData _art;

    [Header("왼쪽 (그래프)")]
    [SerializeField] private CStatGraph _graph;
    [SerializeField] private GraphAxis[] _axes;

    [Header("오른쪽 (벌집)")]
    [SerializeField] private CAlphaStatCell[] _cells;
    [Tooltip("화면을 처음 열었을 때 커서가 있는 칸")]
    [SerializeField] private CAlphaStatCell _firstCell;
    [SerializeField] private TMP_Text _gainLabel;
    [SerializeField] private TMP_Text _costLabel;

    [SerializeField] private CLevelUpPopup _levelUpPopup;
    [Tooltip("강화한 직후 값과 레벨을 금색으로 보여 주는 시간 (초)")]
    [SerializeField] private float _upgradedSeconds = 1f;
    #endregion

    #region 내부 변수
    private CAlphaStatCell _selectedCell;
    private CCurrencyManager _currency;     // 알림을 켜 둔 재화 매니저 (끌 때 같은 대상에서 끄기 위해)
    private int _upgradedAxis = -1;         // 레벨을 금색으로 보여 주는 꼭짓점. 없으면 -1
    #endregion

    #region 프로퍼티
    public override string PartName => PartTitle;
    public override bool UsesList => false;
    public override bool UsesDetail => false;
    #endregion

    protected override void OnSetup()
    {
        #region NullCheck
        if (_art == null || _graph == null || _axes == null || _cells == null || _axes.Length != _cells.Length
            || _cells.Length == 0 || _firstCell == null || _gainLabel == null || _costLabel == null || _levelUpPopup == null)
        {
            Debug.LogError("[AlphaUpgradePart] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        for (int i = 0; i < _cells.Length; i++)
        {
            _cells[i].OnSelected += HandleCellSelected;
            _cells[i].OnClicked += HandleCellClicked;
        }
        #endregion

        _selectedCell = _firstCell;
    }

    protected override void OnEnter()
    {
        CPlayerUpgradeService.OnUpgraded += HandleUpgraded;
        _currency = CCurrencyManager.Instance;

        if (_currency != null)
        {
            _currency.OnSaveRequested += Refresh;
        }
    }

    protected override void OnExit()
    {
        Unsubscribe();
        CancelInvoke();
        _upgradedAxis = -1;
        _levelUpPopup.Close();
    }

    private void OnDestroy()
    {
        Unsubscribe();
    }

    private void Unsubscribe()
    {
        CPlayerUpgradeService.OnUpgraded -= HandleUpgraded;

        if (_currency != null)
        {
            _currency.OnSaveRequested -= Refresh;
            _currency = null;
        }
    }

    // 마지막으로 고른 칸부터
    public override GameObject GetFirstSelected()
    {
        return _selectedCell.gameObject;
    }

    /// <summary>
    /// 그래프와 벌집을 다시 그린다.
    /// </summary>
    public override void Refresh()
    {
        DrawGraph();

        for (int i = 0; i < _cells.Length; i++)
        {
            DrawCell(_cells[i]);
        }

        DrawSelected();
    }

    #region 그리기
    private void DrawGraph()
    {
        CStatValues steps = new CStatValues();
        CStatValues maxSteps = new CStatValues();

        for (int i = 0; i < _cells.Length; i++)
        {
            StatType stat = _cells[i].Stat;
            CStatUpgradeData data = GetData(stat);
            int step = CPlayerUpgradeService.GetStep(stat);
            int maxStep = data != null ? data.maxStep : 0;
            steps.Set(GetKind(stat), step);
            maxSteps.Set(GetKind(stat), maxStep);
            _axes[i].levelLabel.text = string.Format(LevelFormat, step, maxStep > 0 ? maxStep.ToString() : NoValueText);
        }

        _graph.Draw(steps, null, null, maxSteps);
    }

    private void DrawCell(CAlphaStatCell cell)
    {
        EStatKind kind = GetKind(cell.Stat);
        CStatUpgradeData data = GetData(cell.Stat);
        int step = CPlayerUpgradeService.GetStep(cell.Stat);
        string value = data != null ? CStatText.Format(kind, data.GetValue(step)) : NoValueText;
        cell.Draw(CStatText.GetName(kind), value, _art.GetStatIcon(kind), data != null && data.IsMaxStep(step), CanUpgrade(cell.Stat));
    }

    // 커서가 있는 능력치에 따라 바뀌는 것: 고른 칸, 그래프의 꼭짓점, 가운데 칸
    private void DrawSelected()
    {
        for (int i = 0; i < _cells.Length; i++)
        {
            bool isSelected = _cells[i] == _selectedCell;
            _cells[i].SetSelected(isSelected && CanUpgrade(_cells[i].Stat));
            _axes[i].background.color = CUIColors.Get(isSelected ? EUIColor.Selected : EUIColor.IconCell);
            _axes[i].levelLabel.color = CUIColors.Get(i == _upgradedAxis ? EUIColor.Highlight : EUIColor.Text);
        }

        DrawCenter();
    }

    private void DrawCenter()
    {
        StatType stat = _selectedCell.Stat;
        CStatUpgradeData data = GetData(stat);
        PlayerUpgradeResult result = CPlayerUpgradeService.CheckUpgrade(stat);
        bool hasNext = data != null && !data.IsMaxStep(CPlayerUpgradeService.GetStep(stat));

        if (hasNext)
        {
            _gainLabel.text = string.Format(GainFormat, CStatText.Format(GetKind(stat), data.valuePerStep));
            _costLabel.text = CPlayerUpgradeService.GetCost(stat).ToString("N0");
        }
        else
        {
            _gainLabel.text = data != null ? MaxText : NoValueText;
            _costLabel.text = NoValueText;
        }

        _costLabel.color = CUIColors.Get(result == PlayerUpgradeResult.NotEnoughMaterial ? EUIColor.Decrease : EUIColor.Text);
    }
    #endregion

    #region 강화
    private void HandleCellSelected(CAlphaStatCell cell)
    {
        _selectedCell = cell;
        DrawSelected();
    }

    private void HandleCellClicked(CAlphaStatCell cell)
    {
        _selectedCell = cell;
        DrawSelected();

        if (CanUpgrade(cell.Stat))
        {
            string title = string.Format(PopupTitleFormat, CStatText.GetName(GetKind(cell.Stat)));
            _levelUpPopup.Open(title, CreateEntry(cell.Stat), new EStatKind[] { GetKind(cell.Stat) },
                level => GetStats(cell.Stat, level), count => CPlayerUpgradeService.TryUpgrade(cell.Stat, count));
        }
    }

    // 강화한 능력치의 값과 레벨을 잠깐 금색으로 보여 준다
    private void HandleUpgraded(StatType stat)
    {
        for (int i = 0; i < _cells.Length; i++)
        {
            if (_cells[i].Stat == stat)
            {
                _upgradedAxis = i;
                _cells[i].ShowUpgraded(_upgradedSeconds);
            }
        }

        Refresh();
        CancelInvoke();
        Invoke(nameof(ClearUpgraded), _upgradedSeconds);
    }

    private void ClearUpgraded()
    {
        _upgradedAxis = -1;
        DrawSelected();
    }

    // 레벨업 창이 읽는 값
    private static CUpgradeEntry CreateEntry(StatType stat)
    {
        CStatUpgradeData data = GetData(stat);
        int step = CPlayerUpgradeService.GetStep(stat);
        CUpgradeEntry entry = new CUpgradeEntry();
        entry.level = step;
        entry.levelCap = data.maxStep > 0 ? data.maxStep : int.MaxValue;
        entry.isAtLevelCap = data.IsMaxStep(step);
        entry.ownedMaterial = CCurrencyManager.Instance.GetMaterial();
        entry.statUpgrade = data;
        return entry;
    }

    private static CStatValues GetStats(StatType stat, int step)
    {
        CStatValues values = new CStatValues();
        values.Set(GetKind(stat), GetData(stat).GetValue(step));
        return values;
    }

    private static bool CanUpgrade(StatType stat)
    {
        return CPlayerUpgradeService.CheckUpgrade(stat) == PlayerUpgradeResult.Success;
    }
    #endregion

    private static CStatUpgradeData GetData(StatType stat)
    {
        return CGameDatabase.Instance != null ? CGameDatabase.Instance.GetStatUpgrade(stat) : null;
    }

    // 팀원 능력치 종류 → 화면 능력치 종류
    private static EStatKind GetKind(StatType stat)
    {
        switch (stat)
        {
            case StatType.Hp:
                return EStatKind.Hp;

            case StatType.HpRegen:
                return EStatKind.HpRegen;

            case StatType.Attack:
                return EStatKind.Attack;

            case StatType.AttackSpeed:
                return EStatKind.AttackSpeed;

            case StatType.Penetration:
                return EStatKind.Penetration;

            case StatType.CritChance:
                return EStatKind.CritChance;

            default:
                return EStatKind.CritDamage;
        }
    }
}
