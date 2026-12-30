using UnityEngine;

/// <summary>
/// CFormationPart의 슬롯과 카드 조작 (누르기, 교체하기, 빼기, 끌기)
/// 사용 방법
///  - 직접 붙이지 않는다. CFormationPart.cs와 한 클래스(partial)로 합쳐진다.
///  - 넣기는 모두 Insert, 자리 바꾸기는 모두 Swap을 거친다. 클릭, 번호 입력, 끌기가 같은 함수를 쓴다.
/// </summary>
public partial class CFormationPart
{
    #region 내부 변수
    private int _selectedSlot = NoSlot;     // 고른 슬롯
    private int _actionSlot = NoSlot;       // 교체하기와 빼기가 나와 있는 슬롯
    private int _heldSlot = NoSlot;         // 교체하기를 누르고 상대를 기다리는 슬롯
    private string _heldId;                 // 들어갈 슬롯을 기다리는 카드
    private string _focusedId;              // 커서가 마지막에 있던 카드
    private int _dragSlot = NoSlot;         // 끌고 있는 슬롯
    private int _dragOverSlot = NoSlot;     // 끌던 것이 위에 있는 슬롯
    private bool _isDraggingCard;
    private bool _isDraggedOut;             // 끌고 있는 슬롯이 줄 밖에 있는지
    private float _ignoreClickUntil;        // 이 시각까지 카드 클릭을 무시
    #endregion

    #region 프로퍼티
    private bool IsHoldingCard => !string.IsNullOrEmpty(_heldId);
    private bool IsDragging => _isDraggingCard || _dragSlot != NoSlot;
    #endregion

    #region 슬롯과 카드의 상태
    // 총기 편성에서는 동료가 있는 슬롯만 쓸 수 있다
    private bool IsUsableSlot(int slot)
    {
        return !IsGunMode || !string.IsNullOrEmpty(CFormationReader.GetSlotCompanion(slot));
    }

    // 그 슬롯에 들어 있는 것: 동료 편성이면 동료, 총기 편성이면 그 동료의 총기
    private string GetSlotContent(int slot)
    {
        string companionId = CFormationReader.GetSlotCompanion(slot);
        return IsGunMode ? CFormationReader.GetCompanionGun(companionId) : companionId;
    }

    private bool HasContent(int slot)
    {
        return !string.IsNullOrEmpty(GetSlotContent(slot));
    }

    // 바로 넣을 수 있는 첫 슬롯 (빈 슬롯, 총기가 없는 동료). 없으면 NoSlot
    private int FindOpenSlot()
    {
        for (int i = 0; i < _slots.Length; i++)
        {
            if (IsUsableSlot(i) && !HasContent(i))
            {
                return i;
            }
        }

        return NoSlot;
    }

    // 편성하지 않은 동료가 든 총기의 주인. 아니면 null (편성된 동료의 총기는 목록에 없음)
    private string GetGunOwner(string gunId)
    {
        CEquipmentManager equipment = CEquipmentManager.Instance;
        string owner = IsGunMode && equipment != null ? equipment.GetCompanionUsingGun(gunId) : null;
        return string.IsNullOrEmpty(owner) ? null : owner;
    }
    #endregion

    #region 누르기
    private void HandleSlotClicked(int slot)
    {
        PressSlot(slot);
    }

    /// <summary>
    /// 슬롯을 눌렀을 때 (클릭, 확인 입력, 번호 입력)
    /// </summary>
    private void PressSlot(int slot)
    {
        if (!IsUsableSlot(slot))
        {
            return;
        }

        if (IsTargetMode)
        {
            SelectTarget(slot);
            return;
        }

        if (IsSkillMode)
        {
            SelectSkillSlot(slot);
            return;
        }

        // 상대를 기다리던 슬롯이 있으면 바로 바꾼다
        if (_heldSlot != NoSlot)
        {
            if (slot != _heldSlot)
            {
                Swap(_heldSlot, slot);
            }

            return;
        }

        bool isSameSlot = slot == _selectedSlot;
        _selectedSlot = slot;

        if (IsHoldingCard)
        {
            PlaceCard(slot, _heldId, _actionSlot == slot);
            return;
        }

        // 고른 슬롯을 한 번 더: 교체하기와 빼기
        if (isSameSlot && HasContent(slot))
        {
            ShowActions(slot);
            return;
        }

        _actionSlot = NoSlot;
        GameObject card = Screen.ListPanel.FindCard(_focusedId);
        RefreshAndSelect(card != null ? card : _slots[slot].Button.gameObject);
    }

    // 목록 카드에 커서가 왔을 때
    private void HandleCardFocused(string id)
    {
        _focusedId = id;
    }

    // 목록 카드를 눌렀을 때 (클릭, 확인 입력)
    private void HandleCardClicked(string id)
    {
        // 바로 들어간 뒤 이어진 두 번째 클릭으로 다음 카드까지 들어가지 않게
        if (Time.unscaledTime < _ignoreClickUntil)
        {
            return;
        }

        _mode = EFormationMode.Normal;

        if (_heldSlot != NoSlot)
        {
            PlaceCard(_heldSlot, id, true);
            return;
        }

        // 고른 슬롯이 없으면 카드를 든 채 슬롯을 기다린다
        if (_selectedSlot == NoSlot)
        {
            _heldId = id;
            RefreshAndSelect(GetFirstUsableSlot());
            return;
        }

        PlaceCard(_selectedSlot, id, id == _heldId && _actionSlot == _selectedSlot);
    }

    /// <summary>
    /// 카드를 슬롯에 넣는다. 물어봐야 하면 교체하기나 확인 창을 띄운다.
    /// </summary>
    /// <param name="isConfirmed">이미 확인한 것으로 볼지 (한 번 더 누름, 교체하기, 끌어다 놓기)</param>
    private void PlaceCard(int slot, string id, bool isConfirmed)
    {
        string owner = GetGunOwner(id);

        if (owner != null)
        {
            ReleaseHeld();
            _selectedSlot = slot;
            DrawSlotStates();
            CGunTakeDialog.Ask(Screen.ConfirmDialog, owner, () => Insert(slot, id));
            return;
        }

        if (isConfirmed || !HasContent(slot))
        {
            Insert(slot, id);
            return;
        }

        _heldId = id;
        ShowActions(slot);
    }

    private void ShowActions(int slot)
    {
        _actionSlot = slot;
        RefreshAndSelect(_slots[slot].SwapButton.gameObject);
    }

    // 슬롯 위 교체하기: 들고 있는 카드가 있으면 넣고, 없으면 상대를 기다린다
    private void HandleSwapClicked(int slot)
    {
        if (IsHoldingCard)
        {
            PlaceCard(slot, _heldId, true);
            return;
        }

        _heldSlot = slot;
        _actionSlot = NoSlot;
        int next = FindUsableSlot(slot, 1);
        next = next != NoSlot ? next : FindUsableSlot(slot, -1);
        RefreshAndSelect(next != NoSlot ? _slots[next].Button.gameObject : Screen.ListPanel.FindCard(_focusedId));
    }

    private void HandleRemoveClicked(int slot)
    {
        Remove(slot);
    }
    #endregion

    #region 넣기, 바꾸기, 빼기
    private void Insert(int slot, string id)
    {
        CPartyManager party = CPartyManager.Instance;
        CEquipmentManager equipment = CEquipmentManager.Instance;

        if (party == null || equipment == null || !Screen.IsOpen)
        {
            return;
        }

        string previousId = GetSlotContent(slot);
        string companionId = CFormationReader.GetSlotCompanion(slot);

        if (string.IsNullOrEmpty(previousId))
        {
            _ignoreClickUntil = Time.unscaledTime + IgnoreClickSeconds;
        }

        // 밀려난 카드가 들어간 카드의 자리에 놓이도록 바꾸기 전에 순서를 붙잡는다
        Screen.ListPanel.KeepOrder(id, previousId);
        ClearHeld();

        if (IsGunMode)
        {
            equipment.EquipToCompanion(companionId, id);
        }
        else
        {
            party.Equip(slot, id);
        }

        _selectedSlot = FindOpenSlot();
        Screen.Refresh();

        // 커서가 있던 카드 자리는 그대로 두고, 사라진 버튼에 있었으면 밀려난 카드로 옮긴다
        if (!IsCursorAlive())
        {
            GameObject card = Screen.ListPanel.FindCard(previousId);
            CUISelection.Select(card != null ? card : _slots[slot].Button.gameObject);
        }
    }

    // 두 슬롯을 바꾼다. 동료 편성은 동료끼리, 총기 편성은 총기끼리
    private void Swap(int from, int to)
    {
        CPartyManager party = CPartyManager.Instance;
        CEquipmentManager equipment = CEquipmentManager.Instance;
        ClearHeld();

        if (party == null || equipment == null)
        {
            return;
        }

        if (IsGunMode)
        {
            string fromCompanion = CFormationReader.GetSlotCompanion(from);
            string toCompanion = CFormationReader.GetSlotCompanion(to);
            string fromGun = CFormationReader.GetCompanionGun(fromCompanion);
            string toGun = CFormationReader.GetCompanionGun(toCompanion);

            // 총기를 옮기면 원래 들고 있던 동료는 팀원 쪽에서 빈손이 되므로 있는 총기만 옮긴다
            if (!string.IsNullOrEmpty(toGun))
            {
                equipment.EquipToCompanion(fromCompanion, toGun);
            }

            if (!string.IsNullOrEmpty(fromGun))
            {
                equipment.EquipToCompanion(toCompanion, fromGun);
            }
        }
        else
        {
            party.MoveSlot(from, to);
        }

        _selectedSlot = FindOpenSlot();
        RefreshAndSelect(_slots[to].Button.gameObject);
    }

    // 슬롯을 비운다. 다시 채우기 쉽게 그 슬롯을 고른 채로 둔다
    private void Remove(int slot)
    {
        CPartyManager party = CPartyManager.Instance;
        CEquipmentManager equipment = CEquipmentManager.Instance;
        ClearHeld();

        if (party == null || equipment == null)
        {
            return;
        }

        if (IsGunMode)
        {
            equipment.UnequipCompanion(CFormationReader.GetSlotCompanion(slot));
        }
        else
        {
            party.Unequip(slot);
        }

        _selectedSlot = slot;
        RefreshAndSelect(_slots[slot].Button.gameObject);
    }

    // 들고 있던 것과 나와 있던 버튼을 지운다. 화면은 다시 그리지 않는다
    private void ClearHeld()
    {
        _heldId = null;
        _heldSlot = NoSlot;
        _actionSlot = NoSlot;
        _dragSlot = NoSlot;
        _dragOverSlot = NoSlot;
        _isDraggingCard = false;
        _isDraggedOut = false;
    }

    private void ReleaseHeld()
    {
        ClearHeld();
        Screen.Refresh();
    }
    #endregion

    #region 끌기
    private void HandleCardDragStarted(string id)
    {
        _mode = EFormationMode.Normal;
        ReleaseHeld();
        _isDraggingCard = true;
        DrawSlotStates();
    }

    private void HandleCardDragEnded()
    {
        _isDraggingCard = false;
        _dragOverSlot = NoSlot;
        DrawSlotStates();
    }

    private void HandleSlotDragStarted(int slot)
    {
        ReleaseHeld();
        CUpgradeEntry entry = Screen.Source.Get(GetSlotContent(slot));
        entry.partyNumber = 0;
        entry.ownerFace = null;
        _dragCard.Setup(entry, true, null, null);
        _dragSlot = slot;
        DrawSlotStates();
    }

    private void HandleSlotDragOutChanged(int slot, bool isOut)
    {
        _isDraggedOut = isOut;
        DrawSlotStates();
    }

    private void HandleSlotDragEnded(int slot, bool isDroppedOut)
    {
        ClearHeld();

        if (isDroppedOut)
        {
            Remove(slot);
            return;
        }

        DrawSlotStates();
    }

    private void HandleDragEntered(int slot)
    {
        _dragOverSlot = slot;
        DrawSlotStates();
    }

    private void HandleDragLeft()
    {
        _dragOverSlot = NoSlot;
        DrawSlotStates();
    }

    private void HandleCardDropped(int slot, string id)
    {
        PlaceCard(slot, id, true);
    }

    private void HandleSlotDropped(int from, int to)
    {
        Swap(from, to);
    }
    #endregion
}
