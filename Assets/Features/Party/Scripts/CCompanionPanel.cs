using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// [PT-01 ~ PT-03] 동료 패널: 보유 동료 목록 + 파티 슬롯 4칸
/// - 목록의 동료를 누르면 선택 -> 파티 슬롯을 누르면 장착 (빈 슬롯은 합류, 찬 슬롯은 교체)
/// - 선택 없이 찬 슬롯을 누르면 이동 대상으로 선택 -> 다른 슬롯을 누르면 두 슬롯 순서 교환
/// - 슬롯의 X 버튼은 해제
/// </summary>
public class CCompanionPanel : MonoBehaviour
{
    #region 인스펙터
    [Header("보유 동료 목록")]
    [SerializeField] private Transform _listContent;
    [SerializeField] private CCompanionListItem _itemPrefab;

    [Header("파티 슬롯 (4칸)")]
    [SerializeField] private CPartySlotUI[] _slotUIs;

    [Header("안내 메세지")]
    [SerializeField] private TMP_Text _messageText;

    [Header("동료 상세 정보")]
    [SerializeField] private CCompanionDetailPanel _detailPanel;

    #endregion

    #region 내부 변수
    private readonly List<CCompanionListItem> itemPool = new List<CCompanionListItem>();

    private CompanionSortType sortType = CompanionSortType.Default;
    private CompanionType? filterType = null;

    private string selectedCompanionId; // 목록에서 선택한 동료
    private int selectedSlot = -1;      // 이동하려고 선택한 슬롯
    private string viewedCompanionId;  // 상세 정보에 보여주는 동료 (선택을 해제해도 마지막으로 본 동료를 유지)


    private bool initialized;
    #endregion

    #region 이벤트 함수
    void Start()
    {
        initialized = true;
        Subscribe();
        Refresh();
    }

    private void OnEnable()
    {
        // 매니저 Awake보다 먼저 호출될 수 있으므로 Start이후에만 처리
        if (initialized)
        {
            Subscribe();
            Refresh();
        }
    }

private void OnDisable()
    {
        Unsubscribe();
        ClearSelection();
        viewedCompanionId = null;   // 패널을 닫으면 상세 정보도 초기화
    }
    #endregion

    #region 커스텀 (public) - 버튼에 연결
    /// <summary>
    /// 정렬 버튼: 0 = 기본 (편성>등급>레벨), 1 = 레벨순, 2 = 등급순
    /// </summary>
    /// <param name="type"></param>
    public void OnClickSort(int type)
    {
        sortType = (CompanionSortType)type;
        Refresh();
    }

    /// <summary>
    /// 필터 버튼: -1 = 전체, 0 = 힐러, 1 = 에스퍼, 2 = 딜러, 3 = 오퍼레이터
    /// </summary>
    /// <param name="type"></param>
    public void OnClickFilter(int type)
    {
        filterType = type < 0 ? (CompanionType?)null : (CompanionType)type;
        Refresh();
    }
    #endregion

    #region 커스텀 (private)
    private void Subscribe()
    {
        var manager = CPartyManager.Instance;
        if (manager == null)
        {
            return;
        }

        manager.Party.OnChanged -= Refresh;
        manager.Party.OnChanged += Refresh;

        manager.Inventory.OnChanged -= Refresh;
        manager.Inventory.OnChanged += Refresh;
    }

    private void Unsubscribe()
    {
        var manager = CPartyManager.Instance;
        if (manager == null)
        {
            return;
        }

        manager.Party.OnChanged -= Refresh;
        manager.Inventory.OnChanged -= Refresh;
    }

    private void ClearSelection()
    {
        selectedCompanionId = null;
        selectedSlot = -1;
    }

    private void Refresh()
    {
        var manager = CPartyManager.Instance;

        if (manager == null)
        {
            Debug.LogError("[CompanionPanel] CPartyManager가 씬에 없음.");
            return;
        }

        RefreshList(manager);
        RefreshSlots(manager);
        RefreshDetail(manager);

    }

    private void RefreshList(CPartyManager manager)
    {
        var db = CGameDatabase.Instance;
        var partyIds = manager.Party.GetPartyIds();
        var list = manager.Inventory.GetList(sortType, filterType, partyIds);

        while (itemPool.Count < list.Count)
        {
            itemPool.Add(Instantiate(_itemPrefab, _listContent));
        }

        for (int i = 0; i < itemPool.Count; i++)
        {
            bool active = i < list.Count;
            itemPool[i].gameObject.SetActive(active);

            if (!active)
            {
                continue;
            }

            var owned = list[i];
            var data = db.GetCompanion(owned.companionId);

            itemPool[i].Setup(owned, data, partyIds.Contains(owned.companionId), owned.companionId == selectedCompanionId, OnClickCompanion);
        }
    }

    private void RefreshSlots(CPartyManager manager)
    {
        var db = CGameDatabase.Instance;

        for (int i = 0; i < _slotUIs.Length; i++)
        {
            string id = manager.Party.GetSlot(i);
            var data = string.IsNullOrEmpty(id) ? null : db.GetCompanion(id);

            _slotUIs[i].Setup(i, data, i == selectedSlot, OnClickSlot, OnClickUnequip);
        }
    }

private void RefreshDetail(CPartyManager manager)
    {
        if (_detailPanel == null)
        {
            return;
        }

        // 목록에서 고른 동료를 우선하고, 없으면 이동하려고 고른 슬롯의 동료를 보여준다.
        if (!string.IsNullOrEmpty(selectedCompanionId))
        {
            viewedCompanionId = selectedCompanionId;
        }
        else if (selectedSlot >= 0)
        {
            string slotId = manager.Party.GetSlot(selectedSlot);

            if (!string.IsNullOrEmpty(slotId))
            {
                viewedCompanionId = slotId;
            }
        }

        var owned = string.IsNullOrEmpty(viewedCompanionId) ? null : manager.Inventory.Get(viewedCompanionId);
        _detailPanel.Show(owned);   // 보유하지 않은 ID거나 null이면 빈 상태
    }


    private void OnClickCompanion(string id)
    {
        // 같은 동료를 다시 누르면 선택 해제
        selectedCompanionId = selectedCompanionId == id ? null : id;
        selectedSlot = -1;
        ShowMessage(string.Empty);
        Refresh();
    }

    private void OnClickSlot(int index)
    {
        var manager = CPartyManager.Instance;
        PartyEditResult result = PartyEditResult.Success;

        if (!string.IsNullOrEmpty(selectedCompanionId))
        {
            // 목록에서 고른 동료를 이 슬롯에 장착 (합류 / 교체)
            result = manager.Equip(index, selectedCompanionId);
            ClearSelection();
        }
        else if (selectedSlot >= 0)
        {
            // 이동 대상으로 고른 슬롯과 이 슬롯의 순서 교환 (같은 슬롯을 다시 누르면 취소)
            if (selectedSlot != index)
            {
                result = manager.MoveSlot(selectedSlot, index);
            }

            ClearSelection();
        }
        else if (!string.IsNullOrEmpty(manager.Party.GetSlot(index)))
        {
            // 찬 슬롯을 누르면 이동 대상으로 선택
            selectedSlot = index;
        }

        ShowResult(result);
        Refresh();
    }

    private void OnClickUnequip(int index)
    {
        var result = CPartyManager.Instance.Unequip(index);

        ClearSelection();
        ShowResult(result);
        Refresh();
    }
    
    private void ShowResult(PartyEditResult result)
    {
        switch (result)
        {
            case PartyEditResult.Locked:
                ShowMessage("전투 중에는 파티를 변경할 수 없음.");
                break;

            case PartyEditResult.NotOwned:
                ShowMessage("보유하지 않은 동료");
                break;

            default:
                ShowMessage(string.Empty);
                break;
        }
    }

    private void ShowMessage(string message)
    {
        if (_messageText != null)
        {
            _messageText.text = message;
        }
    }
    #endregion
}
