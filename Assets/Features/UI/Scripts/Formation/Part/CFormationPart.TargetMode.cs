using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// CFormationPart의 대상 설정 (슬롯 위에서 동료마다 먼저 노릴 적을 고르기)
/// 사용 방법
///  - 직접 붙이지 않는다. CFormationPart.cs와 한 클래스(partial)로 합쳐진다.
///  - 값은 CPartyManager가 동료별로 갖고 저장한다. 전투의 대상 설정 창과 같은 값이다.
/// </summary>
public partial class CFormationPart
{
    private void EnterTargetMode()
    {
        int slot = FindMember(_selectedSlot);
        ClearHeld();
        _mode = EFormationMode.Target;
        Screen.Refresh();
        SelectTarget(slot);
    }

    private void ExitTargetMode()
    {
        _mode = EFormationMode.Normal;
        RefreshAndSelect(_targetButton.gameObject);
    }

    private void DrawTargetPickers()
    {
        CPartyManager party = CPartyManager.Instance;

        for (int i = 0; i < _slots.Length; i++)
        {
            string companionId = CFormationReader.GetSlotCompanion(i);

            if (IsTargetMode && party != null && !string.IsNullOrEmpty(companionId))
            {
                _slots[i].TargetPicker.Draw(party.GetTargetPriority(companionId));
            }
            else
            {
                _slots[i].TargetPicker.Hide();
            }
        }
    }

    // 확인 입력은 다음 동료로 넘어가고, 마우스 클릭은 정하기만 한다
    private void HandleTargetPicked(int slot, ETargetPriority priority, bool isSubmit)
    {
        CPartyManager party = CPartyManager.Instance;

        if (party == null)
        {
            return;
        }

        party.SetTargetPriority(CFormationReader.GetSlotCompanion(slot), priority);
        DrawTargetPickers();
        int next = FindNextMember(slot, 1);

        if (isSubmit && next != NoSlot)
        {
            SelectTarget(next);
        }
    }

    // 그 동료의 정해진 대상으로 커서를 옮긴다. 빈 슬롯이면 아무것도 하지 않는다
    private void SelectTarget(int slot)
    {
        if (slot == NoSlot || string.IsNullOrEmpty(CFormationReader.GetSlotCompanion(slot)))
        {
            return;
        }

        _selectedSlot = slot;
        DrawSlotStates();
        CUISelection.Select(_slots[slot].TargetPicker.Current.gameObject);
    }

    private void LinkTargetPickers()
    {
        for (int i = 0; i < _slots.Length; i++)
        {
            int left = FindNextMember(i, -1);
            int right = FindNextMember(i, 1);
            _slots[i].TargetPicker.Link(left != NoSlot ? _slots[left].TargetPicker.Last : null,
                right != NoSlot ? _slots[right].TargetPicker.First : null, _targetButton);
        }

        int first = FindNextMember(NoSlot, 1);
        Selectable up = first != NoSlot ? _slots[first].TargetPicker.Current : null;
        _targetButton.navigation = CUINavigation.Make(up, null, _skillButton, null);
        _skillButton.navigation = CUINavigation.Make(up, null, null, _targetButton);
    }

    // from에서 step 방향으로 다음에 있는 동료의 슬롯. 없으면 NoSlot
    private static int FindNextMember(int from, int step)
    {
        for (int i = from + step; i >= 0 && i < CPartyData.SlotCount; i += step)
        {
            if (!string.IsNullOrEmpty(CFormationReader.GetSlotCompanion(i)))
            {
                return i;
            }
        }

        return NoSlot;
    }

    // 동료가 있는 슬롯을 고른다: 주어진 슬롯 → 커서가 있는 슬롯 → 첫 동료
    private int FindMember(int slot)
    {
        if (slot != NoSlot && !string.IsNullOrEmpty(CFormationReader.GetSlotCompanion(slot)))
        {
            return slot;
        }

        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;

        for (int i = 0; i < _slots.Length; i++)
        {
            if (_slots[i].Button.gameObject == selected && !string.IsNullOrEmpty(CFormationReader.GetSlotCompanion(i)))
            {
                return i;
            }
        }

        return FindNextMember(NoSlot, 1);
    }
}
