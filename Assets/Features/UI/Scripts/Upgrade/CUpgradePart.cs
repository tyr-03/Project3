using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[강화 파트 흐름]
1. Refresh(): 목록에서 정렬된 카드를 받아 편성한 동료와 알파의 총기를 앞에 놓고 그린다. 고른 대상이 없으면 첫 카드를 고른다.
2. 카드를 누르면 그 대상을 고르고, 강화할 수 있으면 커서를 강화 버튼으로 옮긴다. 커서만 지나가는 카드는 상세를 바꾸지 않는다.
3. 강화 버튼: 레벨업이면 레벨업 창(CLevelUpPopup), 돌파면 확인 창(CStarUpPopup)을 거쳐 제공자를 부른다.
   성공하면 팀원 서비스가 바뀜을 알리고(OnChanged) 공통 화면이 다시 그린다.

[정보 칸의 레벨과 비용]
- 레벨업: 가진 복제 물질로 갈 수 있는 레벨과 그 비용. 부족하면 다음 1레벨과 빨간 비용을 보여 준다.
  성급 때문에 더 올릴 수 없는 레벨이면 "최대", 이미 그 레벨이면 "MAX"를 붙인다.
- 돌파: 늘어나는 최대 레벨과 가진 조각/필요한 조각

[그래프]
지금 값, 강화한 뒤의 값, 지금 성급에서 올릴 수 있는 한계를 겹쳐 그린다. 돌파는 다음 성급의 한계를 강화한 뒤의 값으로 본다.

위쪽 탭과 구역, 왼쪽 그림과 그래프, 목록은 공통 화면(CCampManageScreen)에서 빌려 쓴다.

[키보드, 패드 단축키] 화면이 맨 위 창일 때만 반응한다.
- Slot1 입력: 레벨업 탭, Slot2 입력: 돌파 탭
- NextFloor 입력: 전체 능력치 창
*/
#endregion
/// <summary>
/// 동료와 총기를 강화하는 파트. 레벨업과 돌파 탭, 바뀌는 레벨, 비용과 강화 버튼
/// 사용 방법
///  - UICampManage 프리팹의 UpgradePart(UIUpgradePart 프리팹)에 있다. 공통 화면(CCampManageScreen)의 구역별 parts에 연결한다.
/// </summary>
public class CUpgradePart : CCampManagePart
{
    #region 상수
    private const string PartTitle = "강화";
    private const string LevelTitle = "Lv.";
    private const string LevelUpTitle = "레벨업";
    private const string MaxLevelTitle = "최대 Lv.";
    private const string LimitText = "최대";
    private const string MaxText = "MAX";
    private const string PieceFormat = "{0:N0}/{1:N0}";
    private const int ColumnCount = 4;      // 목록 한 줄의 카드 수
    #endregion

    #region 인스펙터
    [Header("탭")]
    [SerializeField] private Button _levelUpTab;
    [SerializeField] private CUICellView _levelUpCell;
    [SerializeField] private Button _starUpTab;
    [SerializeField] private CUICellView _starUpCell;

    [Header("레벨과 비용")]
    [SerializeField] private CValueChangeView _levelView;
    [Tooltip("레벨 오른쪽의 \"최대\" 또는 \"MAX\"")]
    [SerializeField] private TMP_Text _limitLabel;
    [SerializeField] private Image _costIcon;
    [SerializeField] private Sprite _materialSprite;
    [SerializeField] private Sprite _pieceSprite;
    [SerializeField] private TMP_Text _costLabel;

    [Header("버튼")]
    [Tooltip("전체 능력치. 모델을 되돌리는 버튼과 나란히 상세 안에 있어, 이 파트가 켜진 동안만 켠다")]
    [SerializeField] private Button _statButton;
    [SerializeField] private Button _actionButton;
    [SerializeField] private CUICellView _actionCell;
    [SerializeField] private TMP_Text _actionLabel;

    [Header("창")]
    [SerializeField] private CLevelUpPopup _levelUpPopup;
    [SerializeField] private CStarUpPopup _starUpPopup;
    #endregion

    #region 내부 변수
    private EUpgradeMode _mode = EUpgradeMode.LevelUp;
    #endregion

    #region 프로퍼티
    public override string PartName => PartTitle;
    private CUpgradeSource Source => Screen.Source;
    #endregion

    protected override void OnSetup()
    {
        #region NullCheck
        if (_levelUpTab == null || _levelUpCell == null || _starUpTab == null || _starUpCell == null
            || _levelView == null || _limitLabel == null || _costIcon == null || _costLabel == null
            || _statButton == null || _actionButton == null || _actionCell == null || _actionLabel == null
            || _levelUpPopup == null || _starUpPopup == null)
        {
            Debug.LogError("[UpgradePart] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        _levelUpTab.onClick.AddListener(OnClickLevelUpTab);
        _starUpTab.onClick.AddListener(OnClickStarUpTab);
        _statButton.onClick.AddListener(OnClickStat);
        _actionButton.onClick.AddListener(OnClickAction);
        #endregion
    }

    protected override void OnEnter()
    {
        Screen.ListPanel.ShowStar = false;
        Screen.ListPanel.AllowDrag = false;
        Screen.ListPanel.SetColumns(ColumnCount);
        _statButton.gameObject.SetActive(true);
        SubscribeInput();
    }

    protected override void OnExit()
    {
        _levelUpPopup.Close();
        _starUpPopup.Close();
        _statButton.gameObject.SetActive(false);
        UnsubscribeInput();
    }

    // 고른 카드부터 조작 (목록이 비었으면 레벨업 탭)
    public override GameObject GetFirstSelected()
    {
        GameObject card = Screen.ListPanel.FindCard(Screen.SelectedId);
        return card != null ? card : _levelUpTab.gameObject;
    }

    /// <summary>
    /// 목록과 상세를 모두 다시 그린다.
    /// </summary>
    public override void Refresh()
    {
        List<CUpgradeEntry> list = Screen.ListPanel.GetList();
        CListSource.PutPartyFirst(list);

        // 고른 대상이 목록에 없으면(처음, 전환 직후) 첫 번째를 고름
        if (CCampManageScreen.FindIndex(list, Screen.SelectedId) < 0)
        {
            Screen.SelectedId = list.Count > 0 ? list[0].id : null;
        }

        Screen.ListPanel.LeftTarget = _levelUpTab;
        Screen.ListPanel.Draw(list, Screen.SelectedId, HandleCardClicked, null);
        DrawDetail();
    }

    // 카드를 눌렀을 때: 고르고, 강화할 수 있으면 커서를 강화 버튼으로
    private void HandleCardClicked(string id)
    {
        Screen.SelectedId = id;
        Screen.ListPanel.SetSelected(id);
        DrawDetail();

        if (_actionButton.interactable && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(_actionButton.gameObject);
        }
    }

    private void SetMode(EUpgradeMode mode)
    {
        _mode = mode;
        DrawDetail();
    }

    #region 상세 그리기
    private void DrawDetail()
    {
        CUpgradeEntry entry = Source.Get(Screen.SelectedId);
        bool isStarUp = _mode == EUpgradeMode.StarUp;
        bool canUpgrade = entry != null && Source.CanUpgrade(entry.id, _mode);

        _levelUpCell.SetSelected(!isStarUp);
        _starUpCell.SetSelected(isStarUp);
        _costIcon.sprite = isStarUp ? _pieceSprite : _materialSprite;
        _actionButton.interactable = canUpgrade;
        _actionCell.SetSelected(canUpgrade);
        _actionLabel.color = CUIColors.Get(canUpgrade ? EUIColor.Text : EUIColor.SubText);
        Screen.Detail.Draw(entry, GetNextStar(entry));

        LinkButtons();

        if (entry == null)
        {
            return;
        }

        if (isStarUp)
        {
            DrawStarUp(entry);
        }
        else
        {
            DrawLevelUp(entry);
        }
    }

    // 버튼의 오른쪽은 고른 카드. 강화할 수 없으면 강화 버튼은 건너뛴다
    private void LinkButtons()
    {
        GameObject card = Screen.ListPanel.FindCard(Screen.SelectedId);
        Selectable right = card != null ? card.GetComponent<Selectable>() : null;
        Selectable down = _actionButton.interactable ? _actionButton : null;

        _statButton.navigation = CUINavigation.Make(null, _starUpTab, null, right);
        _levelUpTab.navigation = CUINavigation.Make(_statButton, down, null, _starUpTab);
        _starUpTab.navigation = CUINavigation.Make(_statButton, down, _levelUpTab, right);
        _actionButton.navigation = CUINavigation.Make(_levelUpTab, null, null, right);
    }

    // 돌파 탭에서만 다음 성급을 함께 보여 준다
    private int GetNextStar(CUpgradeEntry entry)
    {
        if (entry == null)
        {
            return 0;
        }

        return _mode == EUpgradeMode.StarUp && !entry.isMaxStar ? entry.star + 1 : entry.star;
    }

    private void DrawLevelUp(CUpgradeEntry entry)
    {
        if (entry.isAtLevelCap || entry.upgradeTable == null)
        {
            _levelView.Draw(LevelTitle, entry.level, entry.level);
            _limitLabel.text = entry.isAtLevelCap ? MaxText : string.Empty;
            DrawCost(NoValueText, false);
            DrawGraph(entry, null);
            return;
        }

        int maxCount = CLevelUpCost.GetMaxCount(entry);
        int count = Mathf.Max(1, maxCount);
        int nextLevel = entry.level + count;
        _levelView.Draw(LevelTitle, entry.level, nextLevel);
        _limitLabel.text = nextLevel >= entry.levelCap ? LimitText : string.Empty;
        DrawCost(CLevelUpCost.GetTotal(entry, count).ToString("N0"), maxCount == 0);
        DrawGraph(entry, Source.GetStats(entry.id, nextLevel, entry.star));
    }

    private void DrawStarUp(CUpgradeEntry entry)
    {
        _limitLabel.text = string.Empty;

        if (entry.isMaxStar || entry.upgradeTable == null)
        {
            _levelView.Draw(MaxLevelTitle, entry.levelCap, entry.levelCap);
            DrawCost(NoValueText, false);
            DrawGraph(entry, null);
            return;
        }

        int nextStar = entry.star + 1;
        int nextCap = entry.upgradeTable.GetLevelCap(nextStar);
        _levelView.Draw(MaxLevelTitle, entry.levelCap, nextCap);
        DrawCost(string.Format(PieceFormat, Mathf.Max(0, entry.ownedPieces), entry.starUpCost), entry.ownedPieces < entry.starUpCost);
        DrawGraph(entry, Source.GetStats(entry.id, nextCap, nextStar));
    }

    private void DrawCost(string text, bool isShort)
    {
        _costLabel.text = text;
        _costLabel.color = CUIColors.Get(isShort ? EUIColor.Decrease : EUIColor.Text);
    }

    private void DrawGraph(CUpgradeEntry entry, CStatValues after)
    {
        CStatValues now = Source.GetStats(entry.id, entry.level, entry.star);
        CStatValues limit = Source.GetStats(entry.id, entry.levelCap, entry.star);
        Screen.Detail.Graph.Draw(now, after, limit, Source.GetMaxStats());
        Screen.Detail.Graph.SetGrowing(Source.GetStats(entry.id, 1, entry.star), limit);
    }
    #endregion

    #region 버튼
    private void OnClickLevelUpTab()
    {
        SetMode(EUpgradeMode.LevelUp);
    }

    private void OnClickStarUpTab()
    {
        SetMode(EUpgradeMode.StarUp);
    }

    // 전체 능력치 창
    private void OnClickStat()
    {
        CUpgradeEntry entry = Source.Get(Screen.SelectedId);

        if (entry != null)
        {
            Screen.StatPopup.Open(Source.StatKinds, Source.GetStats(entry.id, entry.level, entry.star));
        }
    }

    private void OnClickAction()
    {
        CUpgradeEntry entry = Source.Get(Screen.SelectedId);

        if (entry == null)
        {
            return;
        }

        // 창이 열린 사이 고른 카드가 바뀌어도 연 대상을 강화하도록 id를 함께 넘긴다
        if (_mode == EUpgradeMode.LevelUp)
        {
            _levelUpPopup.Open(LevelUpTitle, entry, Source.StatKinds, level => Source.GetStats(entry.id, level, entry.star), count => LevelUp(entry.id, count));
        }
        else
        {
            _starUpPopup.Open(entry, () => StarUp(entry.id));
        }
    }
    #endregion

    private void LevelUp(string id, int count)
    {
        Source.TryLevelUp(id, count);
        LeaveBlockedAction();
    }

    private void StarUp(string id)
    {
        Source.TryStarUp(id);
        LeaveBlockedAction();
    }

    // 강화한 뒤 더 강화할 수 없으면 커서를 고른 카드로 옮긴다
    private void LeaveBlockedAction()
    {
        if (!_actionButton.interactable && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(GetFirstSelected());
        }
    }

    #region 단축키 (CCampInputHandler)
    private void SubscribeInput()
    {
        CCampInputHandler input = CCampInputHandler.Instance;

        if (input == null)
        {
            return;
        }

        input.OnSlot += HandleSlotKey;
        input.OnNextFloor += HandleStatKey;
    }

    private void UnsubscribeInput()
    {
        CCampInputHandler input = CCampInputHandler.Instance;

        if (input == null)
        {
            return;
        }

        input.OnSlot -= HandleSlotKey;
        input.OnNextFloor -= HandleStatKey;
    }

    // Slot1 입력: 레벨업 탭 / Slot2 입력: 돌파 탭
    private void HandleSlotKey(int slot)
    {
        if (!Screen.IsTop)
        {
            return;
        }

        if (slot == 0)
        {
            SetMode(EUpgradeMode.LevelUp);
        }
        else if (slot == 1)
        {
            SetMode(EUpgradeMode.StarUp);
        }
    }

    // NextFloor 입력: 전체 능력치
    private void HandleStatKey()
    {
        if (Screen.IsTop)
        {
            OnClickStat();
        }
    }
    #endregion
}
