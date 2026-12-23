using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[강화 파트 흐름]
1. Refresh(): 공통 화면의 목록(CUpgradeListPanel)에서 정렬된 목록을 받아 카드를 채우고, 고른 대상이 목록에 없으면 첫 번째를 고른 뒤 상세와 아래 비용을 그린다.
2. 카드를 패드로 옮기면 Select(id) → 카드 선택 표시와 상세·아래만 다시 그린다. (목록은 그대로)
   카드를 누르면(확인 입력) 선택을 실행 버튼으로 옮긴다. → "방향으로 고르고 확인, 한 번 더 확인으로 강화"
3. 실행 버튼 → (레벨업이면 레벨업 창 CLevelUpPopup에서 몇 레벨 올릴지 고름) → 제공자.TryUpgrade → 성공하면 팀원 서비스가 바뀜을 알리고(OnChanged) 공통 화면이 다시 그린다.

- 위 제목, 구역 이동, 다음 탭은 공통 화면(CCampManageScreen)이 맡고, 그림 칸·이름·목록은 공통 화면에서 빌려 쓴다.
- 이 파트가 가진 것: 레벨업·성급 탭, 강화 미리보기 줄, 아래 비용·사유·뒤로·실행 버튼
- 실행 버튼은 강화할 수 없으면 막고, 사유(레벨 상한, 복제 물질 부족 등)를 보여 준다.
- 미리보기 줄을 누르면 공용 스탯 표 창(CStatTablePopup)이 뜬다. 뒤로가기는 창 → 화면 순서로 닫힌다.

[키보드·패드 단축키 (전투 키를 다시 씀)]
- Slot1 입력 : 레벨업 탭      Slot2 입력 : 성급 강화 탭
- NextFloor 입력 : 강화 미리보기 (스탯 표 창)
- 화면이 맨 위 창일 때만 반응한다.
*/
#endregion
/// <summary>
/// 강화·편성 화면의 강화 파트 (동료·총기 공용). 레벨업·성급 탭, 미리보기 줄, 아래 비용과 실행 버튼
/// 사용 방법
///  - UICampManage 프리팹의 UpgradePart(UIUpgradePart 프리팹)에 있다. 공통 화면(CCampManageScreen)의 구역별 parts에 연결한다.
/// </summary>
public class CUpgradePart : CCampManagePart
{
    #region 상수
    private const string PartTitle = "강화";
    // 아래 줄은 현재 값만 보여 준다. 강화 후 값은 "강화 미리보기" 창(GetPreviewRows)에서 보여 줌
    private const string LevelPreviewFormat = "현재 Lv. {0}";
    private const string LevelCapPreviewFormat = "Lv. {0} (상한)";
    private const string StarPreviewFormat = "현재 {0}성";
    private const string MaxStarPreviewFormat = "{0}성 (최대)";
    private const string PreviewTitle = "강화 미리보기";
    private const string PreviewLeftHeader = "현재";
    private const string PreviewRightHeader = "강화 후";
    private const string OwnedMaterialText = "보유 복제 물질";
    private const string NeedMaterialText = "필요 복제 물질";
    private const string OwnedPiecesFormat = "보유 {0}등급 {1}";
    private const string NeedPiecesFormat = "필요 {0}등급 {1}";
    private const string LevelUpText = "레벨업";
    private const string StarUpText = "성급 강화";

    // 사유 상자 문구
    private const string PiecesShortFormat = "강화 조각 {0}개 부족";
    private const string PiecesShortHint = "같은 등급의 동료 조각이 필요합니다.";
    private const string LevelCapTitle = "레벨 상한 도달";
    private const string LevelCapHint = "성급 강화 후 레벨을 올릴 수 있습니다.";
    private const string MaxStarTitle = "최대 성급 달성";
    private const string MaxStarHint = "더 이상 성급을 올릴 수 없습니다.";
    private const string NoTableTitle = "강화 데이터 없음";
    private const string NoTableHint = "현재 강화할 수 없습니다.";
    #endregion

    #region 인스펙터
    [Header("왼쪽 아래")]
    [SerializeField] private Button _levelUpTab;
    [SerializeField] private Button _starUpTab;
    [SerializeField] private TMP_Text _previewLabel;
    [Tooltip("강화 미리보기 줄 (누르면 전후 스탯 비교 창)")]
    [SerializeField] private Button _previewButton;

    [Header("아래")]
    [SerializeField] private TMP_Text _ownedTitle;
    [SerializeField] private TMP_Text _ownedValue;
    [SerializeField] private TMP_Text _needTitle;
    [SerializeField] private TMP_Text _needValue;
    [SerializeField] private TMP_Text _reasonLabel;
    [Tooltip("사유를 색·아이콘·두 줄로 보여 주는 상자. 있으면 사유 글 대신 씀")]
    [SerializeField] private CUpgradeReasonBox _reasonBox;
    [SerializeField] private Button _backButton;
    [SerializeField] private Button _actionButton;
    [SerializeField] private TMP_Text _actionLabel;
    [Tooltip("레벨업 버튼을 누르면 뜨는 창 (올릴 레벨 수 고르기)")]
    [SerializeField] private CLevelUpPopup _levelUpPopup;

    [Header("탭 버튼 색 (선택 / 기본)")]
    [SerializeField] private Color _selectedColor = new Color(0.18f, 0.44f, 0.60f, 1.0f);
    [SerializeField] private Color _normalColor = new Color(0.17f, 0.21f, 0.26f, 1.0f);
    #endregion

    #region 내부 변수
    private EUpgradeMode _mode = EUpgradeMode.LevelUp;
    private readonly List<CStatRow> _previewRows = new List<CStatRow>();
    #endregion

    #region 프로퍼티
    public override string PartName => PartTitle;
    private CUpgradeSource Source => Screen.Source;
    #endregion

    protected override void OnSetup()
    {
        #region NullCheck
        if (_levelUpTab == null || _starUpTab == null || _previewLabel == null || _previewButton == null
            || _ownedTitle == null || _ownedValue == null || _needTitle == null || _needValue == null
            || _reasonLabel == null || _backButton == null || _actionButton == null || _actionLabel == null
            || _levelUpPopup == null)
        {
            Debug.LogError("[UpgradePart] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        _levelUpTab.onClick.AddListener(OnClickLevelUpTab);
        _starUpTab.onClick.AddListener(OnClickStarUpTab);
        _previewButton.onClick.AddListener(OnClickPreview);
        _backButton.onClick.AddListener(Screen.RequestClose);
        _actionButton.onClick.AddListener(OnClickAction);
        #endregion
    }

    protected override void OnEnter()
    {
        SubscribeInput();
    }

    protected override void OnExit()
    {
        _levelUpPopup.Close();
        UnsubscribeInput();
    }

    public override string GetTitle(bool isGunMode)
    {
        return (isGunMode ? "총기 " : "동료 ") + PartTitle;
    }

    // 고른 카드부터 조작 (목록이 비었으면 레벨업 탭)
    public override GameObject GetFirstSelected()
    {
        GameObject card = Screen.ListPanel.FindCard(Screen.SelectedId);
        return card != null ? card : _levelUpTab.gameObject;
    }

    /// <summary>
    /// 목록·상세·비용을 모두 다시 그린다.
    /// </summary>
    public override void Refresh()
    {
        DrawTabs();

        List<CUpgradeEntry> list = Screen.ListPanel.GetList();

        // 고른 대상이 목록에 없으면(처음, 전환 직후) 첫 번째를 고름
        if (CCampManageScreen.FindIndex(list, Screen.SelectedId) < 0)
        {
            Screen.SelectedId = list.Count > 0 ? list[0].id : null;
        }

        Screen.ListPanel.Draw(list, Screen.SelectedId, Select, OnCardClicked);
        DrawDetail();
    }

    /// <summary>
    /// 대상을 고르고 상세와 아래 비용만 다시 그린다. (카드가 패드로 선택됐을 때)
    /// </summary>
    private void Select(string id)
    {
        Screen.SelectedId = id;
        Screen.ListPanel.SetSelected(id);
        DrawDetail();
    }

    // 카드를 누르면(확인 입력 · 클릭) 고르고 선택을 실행 버튼으로. 막혀 있으면 카드에 그대로 둔다
    private void OnCardClicked(string id)
    {
        Select(id);

        if (_actionButton.interactable && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(_actionButton.gameObject);
        }
    }

    private void DrawTabs()
    {
        if (Style != null)
        {
            Style.DrawTabs(_mode == EUpgradeMode.LevelUp);
            return;
        }

        SetButtonColor(_levelUpTab, _mode == EUpgradeMode.LevelUp);
        SetButtonColor(_starUpTab, _mode == EUpgradeMode.StarUp);
    }

    // 그림 칸·이름(공통 화면), 미리보기 줄, 아래 비용·실행 버튼
    private void DrawDetail()
    {
        CUpgradeEntry entry = Source.Get(Screen.SelectedId);
        Screen.DrawEntry(entry);
        Style?.DrawDetail(entry, _mode == EUpgradeMode.LevelUp);

        if (entry == null)
        {
            DrawEmptyDetail();
            return;
        }

        if (_mode == EUpgradeMode.LevelUp)
        {
            _previewLabel.text = entry.isAtLevelCap
                ? string.Format(LevelCapPreviewFormat, entry.level)
                : string.Format(LevelPreviewFormat, entry.level);
            _ownedTitle.text = OwnedMaterialText;
            _ownedValue.text = FormatCount(entry.ownedMaterial);
            _needTitle.text = NeedMaterialText;
            _needValue.text = entry.isAtLevelCap ? NoValueText : FormatCount(entry.levelUpCost);
            _actionLabel.text = LevelUpText;
        }
        else
        {
            _previewLabel.text = entry.isMaxStar
                ? string.Format(MaxStarPreviewFormat, entry.star)
                : string.Format(StarPreviewFormat, entry.star);
            _ownedTitle.text = string.Format(OwnedPiecesFormat, entry.grade, Source.PieceName);
            _ownedValue.text = FormatCount(entry.ownedPieces);
            _needTitle.text = string.Format(NeedPiecesFormat, entry.grade, Source.PieceName);
            _needValue.text = entry.isMaxStar ? NoValueText : FormatCount(entry.starUpCost);
            _actionLabel.text = StarUpText;
        }

        // 강화할 수 없으면 버튼을 막고 사유 표시
        string reason = Source.GetBlockReason(entry.id, _mode);
        _actionButton.interactable = string.IsNullOrEmpty(reason);
        DrawReason(reason, entry);
        Style?.DrawAction(_mode == EUpgradeMode.LevelUp);
    }

    // 사유 상자가 있으면 사유 문자열에 맞는 색·두 줄 문구로, 없으면 사유 글 그대로
    private void DrawReason(string reason, CUpgradeEntry entry)
    {
        if (_reasonBox == null)
        {
            _reasonLabel.text = reason;
            return;
        }

        _reasonLabel.text = string.Empty;

        _reasonBox.RestoreOwned();

        if (string.IsNullOrEmpty(reason))
        {
            _reasonBox.Hide();
            return;
        }

        CUpgradeReasonBox.ETone tone = CUpgradeReasonBox.ETone.Shortage;
        string title = reason;
        string hint = string.Empty;

        switch (reason)
        {
            case CUpgradeSource.NotEnoughMaterialText:
                title = string.Format(CUpgradeReasonBox.MaterialShortFormat, GetShortage(entry != null ? entry.levelUpCost : 0, entry != null ? entry.ownedMaterial : -1));
                hint = CUpgradeReasonBox.MaterialShortHint;
                break;

            case CUpgradeSource.NotEnoughPiecesText:
                title = string.Format(PiecesShortFormat, GetShortage(entry != null ? entry.starUpCost : 0, entry != null ? entry.ownedPieces : -1));
                hint = PiecesShortHint;
                break;

            case CUpgradeSource.AtLevelCapText:
                tone = CUpgradeReasonBox.ETone.Blocked;
                title = LevelCapTitle;
                hint = LevelCapHint;
                break;

            case CUpgradeSource.MaxStarText:
                tone = CUpgradeReasonBox.ETone.Done;
                title = MaxStarTitle;
                hint = MaxStarHint;
                break;

            case CUpgradeSource.NoTableText:
                tone = CUpgradeReasonBox.ETone.Blocked;
                title = NoTableTitle;
                hint = NoTableHint;
                break;
        }

        _reasonBox.Show(tone, title, hint);

        // 부족하면 보유 수치도 빨강
        if (tone == CUpgradeReasonBox.ETone.Shortage && entry != null)
        {
            _reasonBox.TintOwned(_ownedValue);
        }
    }

    // 모자란 개수 (보유량을 모르면 "-")
    private static string GetShortage(int cost, int owned)
    {
        return owned < 0 ? NoValueText : Mathf.Max(0, cost - owned).ToString("N0");
    }

    private void DrawEmptyDetail()
    {
        if (Style != null)
        {
            _ownedTitle.text = string.Empty;
            _needTitle.text = string.Empty;
        }
        _previewLabel.text = string.Empty;
        _ownedValue.text = NoValueText;
        _needValue.text = NoValueText;
        DrawReason(string.Empty, null);
        _actionLabel.text = _mode == EUpgradeMode.LevelUp ? LevelUpText : StarUpText;
        _actionButton.interactable = false;
        Style?.DrawAction(_mode == EUpgradeMode.LevelUp);
    }

    private void OnClickAction()
    {
        if (string.IsNullOrEmpty(Screen.SelectedId))
        {
            return;
        }

        // 레벨업은 창에서 몇 레벨 올릴지 고름. 성급 강화는 한 단계씩이라 바로
        if (_mode == EUpgradeMode.LevelUp)
        {
            // 창을 닫을 때 포커스가 이동해도 확인한 대상의 강화만 실행한다.
            string targetId = Screen.SelectedId;
            _levelUpPopup.Open(Source.Get(targetId), count => LevelUp(targetId, count));
            return;
        }

        ShowFailReason(Source.TryUpgrade(Screen.SelectedId, _mode));
    }

    // 레벨업 창에서 고른 만큼 한 번에 올림 (동료·총기 모두 팀원 강화 서비스의 TryLevelUp(id, count)). 실패하면 사유 표시
    private void LevelUp(string targetId, int count)
    {
        ShowFailReason(Source.TryLevelUp(targetId, count));
    }

    // 성공하면 서비스 알림으로 이미 다시 그려짐. 실패 사유만 표시
    private void ShowFailReason(string reason)
    {
        if (!string.IsNullOrEmpty(reason))
        {
            DrawReason(reason, Source.Get(Screen.SelectedId));
        }
    }

    // 버튼을 눌렀을 때
    private void OnClickPreview()
    {
        OpenPreview();
    }

    // 고른 대상의 강화 전후 스탯 비교 창
    private void OpenPreview()
    {
        CUpgradeEntry entry = Source.Get(Screen.SelectedId);

        if (entry == null)
        {
            return;
        }

        Source.GetPreviewRows(entry.id, _mode, _previewRows);
        string modeName = _mode == EUpgradeMode.LevelUp ? LevelUpText : StarUpText;
        Screen.StatPopup.Open(PreviewTitle, entry.displayName + " · " + modeName, PreviewLeftHeader, PreviewRightHeader, _previewRows);
    }

    private void OnClickLevelUpTab()
    {
        SetMode(EUpgradeMode.LevelUp);
    }

    private void OnClickStarUpTab()
    {
        SetMode(EUpgradeMode.StarUp);
    }

    private void SetMode(EUpgradeMode mode)
    {
        _mode = mode;
        DrawTabs();
        DrawDetail();
    }

    private void SetButtonColor(Button button, bool isSelected)
    {
        // 공용 버튼은 흰 그림에 색을 곱하는(Color Tint) 방식이라 기본 색(normalColor)을 바꿈
        ColorBlock colors = button.colors;
        colors.normalColor = isSelected ? _selectedColor : _normalColor;
        button.colors = colors;
    }

    // 1,234 처럼 쉼표. 알 수 없으면 "-"
    private static string FormatCount(int value)
    {
        return value < 0 ? NoValueText : value.ToString("N0");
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
        input.OnNextFloor += HandlePreviewKey;
    }

    private void UnsubscribeInput()
    {
        CCampInputHandler input = CCampInputHandler.Instance;

        if (input == null)
        {
            return;
        }

        input.OnSlot -= HandleSlotKey;
        input.OnNextFloor -= HandlePreviewKey;
    }

    // Slot1 입력: 레벨업 탭 / Slot2 입력: 성급 강화 탭 (Slot3·4는 쓰지 않음)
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

    // NextFloor 입력: 강화 미리보기
    private void HandlePreviewKey()
    {
        if (Screen.IsTop)
        {
            OpenPreview();
        }
    }
    #endregion
}
