using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

#region 상세 설명
/*
[무기고 알파 탭: 알파가 들 총기 고르기]
- 왼쪽은 알파가 지금 든 총기다. 그래프의 면이 지금 총기, 흰 선이 커서가 마지막에 있던 총기의 능력치다.
- 목록에는 알파의 총기를 넣지 않는다. 동료가 든 총기는 어둡게 보인다.
- 알파는 언제나 총을 든다. 그래서 빼기가 없다.

[총기 바꾸기]
- 카드를 누르면 큰 총 위에 교체하기가 나온다. 한 번 더 누르면 바뀐다.
- 카드를 큰 총 위로 끌어다 놓으면 바로 바뀐다.
- 동료가 든 총기는 교체하기 대신 확인 창으로 한 번만 묻는다.
- 뒤로가기는 교체하기를 먼저 닫는다.
- 바꾼 뒤에도 카드 순서를 유지하고, 내려놓은 총기는 새로 든 총기의 자리에 놓는다.
- 장착 규칙은 팀원 CEquipmentManager.Equip이 정한다. UI는 부른 뒤 다시 그린다.

[능력치 비교 창] 교체하기가 나와 있으면 그 총기와, 아니면 커서가 마지막에 있던 총기와 비교한다.
[자동 장착] 레벨이 높은 순, 같으면 등급이 높은 순이다. 동료가 든 총기는 가져오지 않는다. 이미 가장 좋은 총기면 누를 수 없다.
*/
#endregion
/// <summary>
/// 무기고 공통 화면의 알파 탭. 알파가 들 총기를 보유 목록에서 골라 바꾼다.
/// 사용 방법
///  - UICampManage 프리팹 안 AlphaGearPart 오브젝트에 있다. 무기고 구역의 parts 첫 칸에 연결한다.
///  - 무기고 구역의 목록 제공자(총기)를 Screen에서 빌려 쓴다.
/// </summary>
public class CAlphaGearPart : CCampManagePart
{
    #region 상수
    private const string PartTitle = "알파";
    private const string LevelTitle = "Lv.";
    private const string AutoTitle = "총기 자동 장착";
    private const string AutoQuestion = "알파에게 레벨이 높은 총기를 장착할까요?";
    private const string ApplyText = "적용";
    private const string CancelText = "취소";
    private const int ColumnCount = 4;      // 목록 한 줄의 카드 수
    #endregion

    #region 인스펙터
    [SerializeField] private CValueChangeView _levelView;
    [SerializeField] private Button _compareButton;
    [SerializeField] private Button _autoButton;

    [Header("큰 총 위")]
    [SerializeField] private Button _swapButton;
    [SerializeField] private CUICellView _swapCell;
    [Tooltip("3D 모델이 보이는 그림에 붙은 놓는 자리")]
    [SerializeField] private CCardDropArea _dropArea;
    #endregion

    #region 내부 변수
    private CEquipmentManager _subscribedEquipment;     // 장착 알림을 받고 있는 매니저 (끌 때 같은 대상에서 끄기 위해)
    private string _heldId;         // 교체하기를 기다리는 총기
    private string _focusedId;      // 커서가 마지막에 있던 총기
    #endregion

    #region 프로퍼티
    public override string PartName => PartTitle;
    private CUpgradeSource Source => Screen.Source;
    private bool IsHolding => !string.IsNullOrEmpty(_heldId);
    #endregion

    protected override void OnSetup()
    {
        #region NullCheck
        if (_levelView == null || _compareButton == null || _autoButton == null || _swapButton == null
            || _swapCell == null || _dropArea == null)
        {
            Debug.LogError("[AlphaGearPart] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        _compareButton.onClick.AddListener(OnClickCompare);
        _autoButton.onClick.AddListener(OnClickAuto);
        _swapButton.onClick.AddListener(OnClickSwap);
        #endregion
    }

    protected override void OnEnter()
    {
        _heldId = null;
        _focusedId = null;
        Screen.ListPanel.ShowStar = true;
        Screen.ListPanel.AllowDrag = true;
        Screen.ListPanel.SetColumns(ColumnCount);
        Subscribe();
    }

    protected override void OnExit()
    {
        _heldId = null;
        ShowSwap(false, false);
        Unsubscribe();
    }

    // 고른 카드부터 조작 (목록이 비었으면 고를 것이 없어 선택하지 않음)
    public override GameObject GetFirstSelected()
    {
        return Screen.ListPanel.FindCard(_focusedId);
    }

    /// <summary>
    /// 뒤로가기: 교체하기가 나와 있으면 그것부터 닫는다.
    /// </summary>
    public override bool HandleBack()
    {
        if (!IsHolding)
        {
            return false;
        }

        GameObject card = Screen.ListPanel.FindCard(_heldId);
        ReleaseHeld();
        Select(card);
        return true;
    }

    /// <summary>
    /// 목록, 지금 든 총기와 그래프를 다시 그린다.
    /// </summary>
    public override void Refresh()
    {
        List<CUpgradeEntry> list = Screen.ListPanel.GetList();
        list.RemoveAll(entry => entry.isAlphaGun);

        for (int i = 0; i < list.Count; i++)
        {
            list[i].isDimmed = !string.IsNullOrEmpty(GetOwner(list[i].id));
        }

        // 커서가 있던 총기가 목록에 없으면(처음, 바꾼 직후) 첫 카드와 비교
        if (CCampManageScreen.FindIndex(list, _focusedId) < 0)
        {
            _focusedId = list.Count > 0 ? list[0].id : null;
        }

        string bestId = FindBestGun();
        _compareButton.interactable = list.Count > 0;
        _autoButton.interactable = !string.IsNullOrEmpty(bestId) && bestId != GetEquippedId();

        Screen.ListPanel.LeftTarget = GetListLeft();
        Screen.ListPanel.Draw(list, _heldId, HandleCardClicked, HandleCardFocused);
        ShowSwap(IsHolding, false);
        DrawDetail();
        LinkButtons();
    }

    private void DrawDetail()
    {
        CUpgradeEntry equipped = Source.Get(GetEquippedId());
        Screen.Detail.Draw(equipped, equipped != null ? equipped.star : 0);

        if (equipped == null)
        {
            return;
        }

        _levelView.Draw(LevelTitle, equipped.level, equipped.level);
        CStatValues now = Source.GetStats(equipped.id, equipped.level, equipped.star);
        CUpgradeEntry target = Source.Get(GetCompareId());
        CStatValues after = target != null ? Source.GetStats(target.id, target.level, target.star) : null;
        Screen.Detail.Graph.Draw(now, after, null, Source.GetMaxStats());
        Screen.Detail.Graph.LightAll();
    }

    // 비교할 총기. 교체하기를 기다리는 총기가 먼저다
    private string GetCompareId()
    {
        return IsHolding ? _heldId : _focusedId;
    }

    #region 카드
    // 카드에 커서가 왔을 때: 그래프의 흰 선만 바뀜
    private void HandleCardFocused(string gunId)
    {
        _focusedId = gunId;
        DrawDetail();
    }

    // 카드를 눌렀을 때: 동료가 든 총기면 묻고, 아니면 교체하기를 띄운다
    private void HandleCardClicked(string gunId)
    {
        if (!string.IsNullOrEmpty(GetOwner(gunId)))
        {
            ReleaseHeld();
            AskTake(gunId);
            return;
        }

        _heldId = gunId;
        Refresh();
        Select(_swapButton.gameObject);
    }

    private void HandleCardEntered(string gunId)
    {
        ReleaseHeld();
        ShowSwap(true, true);
    }

    private void HandleCardLeft()
    {
        ShowSwap(false, false);
    }

    private void HandleCardDropped(string gunId)
    {
        ShowSwap(false, false);

        if (!string.IsNullOrEmpty(GetOwner(gunId)))
        {
            AskTake(gunId);
            return;
        }

        Equip(gunId);
    }
    #endregion

    #region 교체
    private void ReleaseHeld()
    {
        if (!IsHolding)
        {
            return;
        }

        _heldId = null;
        Screen.ListPanel.SetSelected(null);
        ShowSwap(false, false);
        DrawDetail();
    }

    // 큰 총 위의 교체하기. 끌어온 카드가 위에 있으면 커서가 있는 것처럼 밝게 보인다
    private void ShowSwap(bool isVisible, bool isDragOver)
    {
        _swapButton.gameObject.SetActive(isVisible);
        _swapCell.SetSelected(isDragOver);
        Screen.Detail.SetPictureDimmed(isVisible);
    }

    // 다른 동료가 든 총기를 가져올지 묻는다. 그 동료는 기본 총기로 싸운다
    private void AskTake(string gunId)
    {
        CGunTakeDialog.Ask(Screen.ConfirmDialog, GetOwner(gunId), () => Equip(gunId));
    }

    private void Equip(string gunId)
    {
        CEquipmentManager equipment = CEquipmentManager.Instance;
        string previousId = GetEquippedId();

        if (equipment == null || !Screen.IsOpen)
        {
            return;
        }

        // 내려놓은 총기가 새로 든 총기의 자리에 놓이도록 바꾸기 전에 순서를 붙잡는다
        Screen.ListPanel.KeepOrder(gunId, previousId);
        _heldId = null;
        _focusedId = previousId;
        equipment.Equip(gunId);
        Screen.Refresh();
        Select(GetFirstSelected());
    }
    #endregion

    #region 버튼
    private void OnClickSwap()
    {
        if (IsHolding)
        {
            Equip(_heldId);
        }
    }

    private void OnClickCompare()
    {
        Screen.ComparePopup.Open(Source, GetEquippedId(), GetCompareId());
    }

    private void OnClickAuto()
    {
        ReleaseHeld();
        Screen.ConfirmDialog.SetStyle(AutoTitle, EConfirmTone.Info)
            .Open(AutoQuestion, ApplyText, CancelText, EquipBest, null);
    }

    private void EquipBest()
    {
        string bestId = FindBestGun();

        if (!string.IsNullOrEmpty(bestId))
        {
            Equip(bestId);
        }
    }
    #endregion

    #region 방향 이동
    // 맨 왼쪽 카드에서 왼쪽: 자동 장착, 막혀 있으면 능력치 비교
    private Selectable GetListLeft()
    {
        return _autoButton.interactable ? _autoButton : _compareButton;
    }

    // 버튼의 오른쪽은 보던 카드
    private void LinkButtons()
    {
        GameObject card = Screen.ListPanel.FindCard(_focusedId);
        Selectable right = card != null ? card.GetComponent<Selectable>() : null;
        Selectable auto = _autoButton.interactable ? _autoButton : null;
        Selectable swap = IsHolding ? _swapButton : null;

        _compareButton.navigation = CUINavigation.Make(swap, auto, null, right);
        _autoButton.navigation = CUINavigation.Make(_compareButton, null, null, right);
        _swapButton.navigation = CUINavigation.Make(null, _compareButton, null, right);
    }

    private static void Select(GameObject target)
    {
        CUISelection.Select(target);
    }
    #endregion

    #region 팀원 데이터 읽기
    private static string GetEquippedId()
    {
        CEquipmentManager equipment = CEquipmentManager.Instance;
        return equipment != null && equipment.HasEquippedGun ? equipment.EquippedGunId : null;
    }

    private static string GetOwner(string gunId)
    {
        CEquipmentManager equipment = CEquipmentManager.Instance;
        return equipment != null ? equipment.GetCompanionUsingGun(gunId) : null;
    }

    // 자동 장착이 고를 총기. 지금 든 총기가 가장 좋은 총기와 레벨, 등급이 같으면 그대로 둔다
    private static string FindBestGun()
    {
        CEquipmentManager equipment = CEquipmentManager.Instance;

        if (equipment == null)
        {
            return null;
        }

        string bestId = null;
        int bestLevel = 0;
        Grade bestGrade = Grade.C;

        foreach (GunListItem item in equipment.GetGunList(EquipmentSortType.Level))
        {
            if (item.Data == null || (!item.IsEquipped && item.IsEquippedByCompanion))
            {
                continue;
            }

            // 레벨 순 목록이라 첫 총기가 가장 좋다
            if (bestId == null || (item.IsEquipped && item.Level == bestLevel && item.Data.grade == bestGrade))
            {
                bestId = item.Id;
                bestLevel = item.Level;
                bestGrade = item.Data.grade;
            }
        }

        return bestId;
    }
    #endregion

    #region 구독
    private void Subscribe()
    {
        // 그림 칸은 총기 강화와 같이 쓰므로 이 파트가 켜져 있는 동안만 받는다
        _dropArea.OnCardEntered += HandleCardEntered;
        _dropArea.OnCardLeft += HandleCardLeft;
        _dropArea.OnCardDropped += HandleCardDropped;

        CCampInputHandler input = CCampInputHandler.Instance;

        if (input != null)
        {
            input.OnNextFloor += HandleCompareKey;
        }

        _subscribedEquipment = CEquipmentManager.Instance;

        if (_subscribedEquipment != null)
        {
            _subscribedEquipment.OnEquippedGunChanged += HandleEquippedGunChanged;
            _subscribedEquipment.OnCompanionGunChanged += HandleCompanionGunChanged;
        }
    }

    private void Unsubscribe()
    {
        _dropArea.OnCardEntered -= HandleCardEntered;
        _dropArea.OnCardLeft -= HandleCardLeft;
        _dropArea.OnCardDropped -= HandleCardDropped;

        CCampInputHandler input = CCampInputHandler.Instance;

        if (input != null)
        {
            input.OnNextFloor -= HandleCompareKey;
        }

        if (_subscribedEquipment != null)
        {
            _subscribedEquipment.OnEquippedGunChanged -= HandleEquippedGunChanged;
            _subscribedEquipment.OnCompanionGunChanged -= HandleCompanionGunChanged;
            _subscribedEquipment = null;
        }
    }

    // NextFloor 입력: 능력치 비교
    private void HandleCompareKey()
    {
        if (Screen.IsTop && _compareButton.interactable)
        {
            OnClickCompare();
        }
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
