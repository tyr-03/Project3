using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// CFormationPart의 그리기 (목록, 슬롯, 아래 버튼)와 방향 이동
/// 사용 방법
///  - 직접 붙이지 않는다. CFormationPart.cs와 한 클래스(partial)로 합쳐진다.
/// </summary>
public partial class CFormationPart
{
    #region 내부 변수
    private bool _isCursorInList;
    #endregion

    #region 그리기
    // 편성된 동료와 그 동료들의 총기는 슬롯에 보이므로 목록에서 뺀다
    private void DrawList()
    {
        Screen.ListPanel.gameObject.SetActive(!IsSkillMode);

        if (IsSkillMode)
        {
            return;
        }

        List<CUpgradeEntry> list = Screen.ListPanel.GetList();
        list.RemoveAll(entry => entry.partyNumber > 0);

        for (int i = 0; i < list.Count; i++)
        {
            // 알파의 총기는 가져올 수 없고, 다른 동료의 총기는 어둡게만 보인다
            list[i].isBlocked = list[i].isAlphaGun;
            list[i].isDimmed = list[i].ownerFace != null;
        }

        if (CCampManageScreen.FindIndex(list, _focusedId) < 0)
        {
            _focusedId = list.Count > 0 ? list[0].id : null;
        }

        Screen.ListPanel.LeftTarget = _slots[GetListLeftSlot()].Button;
        Screen.ListPanel.Draw(list, _heldId, HandleCardClicked, HandleCardFocused);
    }

    private void DrawSlots()
    {
        CGameDatabase database = CGameDatabase.Instance;

        for (int i = 0; i < _slots.Length; i++)
        {
            string companionId = CFormationReader.GetSlotCompanion(i);
            CCompanionData companion = database != null && !string.IsNullOrEmpty(companionId) ? database.GetCompanion(companionId) : null;
            string gunId = CFormationReader.GetCompanionGun(companionId);

            if (IsGunMode)
            {
                CUpgradeEntry gun = Screen.Source.Get(gunId);

                // 동료 얼굴은 총기 아래에 따로 보인다
                if (gun != null)
                {
                    gun.ownerFace = null;
                }

                _slots[i].DrawGun(gun, companion);
            }
            else
            {
                CEquipmentData gun = database != null && !string.IsNullOrEmpty(gunId) ? database.GetEquipment(gunId) : null;
                bool isSkillUsing = IsSkillMode && i == _selectedSlot;
                _slots[i].DrawCompanion(Screen.Source.Get(companionId), gun, GetUsingSkillIcon(companionId), isSkillUsing);
            }

            _slots[i].Button.interactable = !IsTargetMode && (IsSkillMode ? companion != null : IsUsableSlot(i));
            _slots[i].CanDrag = HasContent(i) && !IsSkillMode && !IsTargetMode;
        }
    }

    private void DrawButtons()
    {
        bool isCompanionMode = !IsGunMode && !IsSkillMode;
        bool hasMember = CFormationBulkEdit.CountPartyMembers() > 0;
        bool canBulkEdit = !IsSkillMode && !IsTargetMode;

        _skillButton.gameObject.SetActive(isCompanionMode);
        _skillButton.interactable = hasMember;
        _targetButton.gameObject.SetActive(isCompanionMode);
        _targetButton.interactable = hasMember;
        _targetCell.SetSelected(IsTargetMode);

        _compareButton.gameObject.SetActive(IsGunMode);
        _compareButton.interactable = _selectedSlot != NoSlot && !string.IsNullOrEmpty(_focusedId);

        _skillExitButton.gameObject.SetActive(IsSkillMode);
        _skillInfoButton.gameObject.SetActive(IsSkillMode);

        _autoButton.gameObject.SetActive(canBulkEdit);
        _autoButton.interactable = CFormationBulkEdit.CanAutoFill(IsGunMode);
        _autoLabel.text = IsGunMode ? AutoGunText : AutoCompanionText;
        _clearButton.gameObject.SetActive(canBulkEdit);
        _clearButton.interactable = CFormationBulkEdit.HasAnythingToClear(IsGunMode);
        _clearLabel.text = IsGunMode ? ClearGunText : ClearCompanionText;
    }

    // 고름, 어두움, 슬롯 위 버튼
    private void DrawSlotStates()
    {
        for (int i = 0; i < _slots.Length; i++)
        {
            bool isDragTarget = i == _dragOverSlot;
            bool isDragSource = i == _dragSlot;
            _slots[i].SetSelected(isDragTarget || (isDragSource && _isDraggedOut) || (!IsDragging && IsMarkedSlot(i)));
            _slots[i].SetDimmed(IsDimmedSlot(i));

            if (isDragTarget && HasContent(i))
            {
                _slots[i].ShowActions(true, false, true);
            }
            else if (isDragSource && _isDraggedOut)
            {
                _slots[i].ShowActions(false, true, true);
            }
            else if (i == _actionSlot)
            {
                _slots[i].ShowActions(true, !IsHoldingCard, false);
            }
            else
            {
                _slots[i].HideActions();
            }
        }
    }

    private bool IsMarkedSlot(int slot)
    {
        return _heldSlot != NoSlot ? slot == _heldSlot : slot == _selectedSlot;
    }

    private bool IsDimmedSlot(int slot)
    {
        if (IsDragging)
        {
            return slot == _dragSlot && !_isDraggedOut;
        }

        if (IsSkillMode)
        {
            return slot != _selectedSlot;
        }

        if (_actionSlot != NoSlot)
        {
            return slot != _actionSlot;
        }

        // 상대를 고르는 중에는 모든 슬롯이 밝다
        return _isCursorInList && !IsTargetMode && _heldSlot == NoSlot && _selectedSlot != NoSlot && slot != _selectedSlot;
    }
    #endregion

    #region 방향 이동
    private void LinkNavigation()
    {
        if (IsTargetMode)
        {
            LinkTargetPickers();
            return;
        }

        Selectable list = GetSelectable(IsSkillMode ? _skillView.GetFirstSelected() : Screen.ListPanel.FindCard(_focusedId));
        Selectable leftButton = GetLeftButton();

        for (int i = 0; i < _slots.Length; i++)
        {
            int left = FindUsableSlot(i, -1);
            int right = FindUsableSlot(i, 1);
            Selectable down = i < 2 || IsSkillMode || !_autoButton.interactable ? leftButton : _autoButton;
            _slots[i].Button.navigation = CUINavigation.Make(null, down, left != NoSlot ? _slots[left].Button : null,
                right != NoSlot ? _slots[right].Button : list);
            _slots[i].SwapButton.navigation = CUINavigation.Make(null, _slots[i].RemoveButton, null, null);
            _slots[i].RemoveButton.navigation = CUINavigation.Make(_slots[i].SwapButton, null, null, null);
        }

        LinkBottomButtons(list);
    }

    // 아래 버튼: 켜져 있고 누를 수 있는 것끼리 왼쪽부터 잇는다
    private void LinkBottomButtons(Selectable list)
    {
        Button[] buttons = { _skillButton, _targetButton, _compareButton, _skillExitButton, _skillInfoButton, _autoButton, _clearButton };
        List<Button> shown = new List<Button>();

        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i].gameObject.activeSelf && buttons[i].interactable)
            {
                shown.Add(buttons[i]);
            }
        }

        for (int i = 0; i < shown.Count; i++)
        {
            bool isRightSide = shown[i] == _autoButton || shown[i] == _clearButton;
            int slot = FindUsableSlot(isRightSide ? _slots.Length : NoSlot, isRightSide ? -1 : 1);
            Selectable up = slot != NoSlot ? _slots[slot].Button : null;
            Selectable left = i > 0 ? shown[i - 1] : null;
            Selectable right = i < shown.Count - 1 ? shown[i + 1] : list;
            shown[i].navigation = CUINavigation.Make(up, null, left, right);
        }
    }

    // 지금 모드에서 가장 왼쪽의 누를 수 있는 아래 버튼
    private Selectable GetLeftButton()
    {
        if (IsSkillMode)
        {
            return _skillInfoButton;
        }

        if (!IsGunMode)
        {
            return _skillButton;
        }

        return _compareButton.interactable ? _compareButton : _autoButton;
    }

    // from에서 step 방향으로 다음에 있는 누를 수 있는 슬롯. 없으면 NoSlot
    private int FindUsableSlot(int from, int step)
    {
        for (int i = from + step; i >= 0 && i < _slots.Length; i += step)
        {
            if (_slots[i].Button.interactable)
            {
                return i;
            }
        }

        return NoSlot;
    }

    private GameObject GetFirstUsableSlot()
    {
        int slot = FindUsableSlot(NoSlot, 1);
        return slot != NoSlot ? _slots[slot].Button.gameObject : null;
    }

    // 목록에서 왼쪽으로 나갈 때 갈 슬롯: 고른 슬롯, 없으면 마지막 슬롯
    private int GetListLeftSlot()
    {
        return _selectedSlot != NoSlot ? _selectedSlot : _slots.Length - 1;
    }

    // 커서가 아직 켜져 있는 오브젝트에 있는지
    private static bool IsCursorAlive()
    {
        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        return selected != null && selected.activeInHierarchy;
    }

    private static Selectable GetSelectable(GameObject target)
    {
        return target != null ? target.GetComponent<Selectable>() : null;
    }
    #endregion
}
