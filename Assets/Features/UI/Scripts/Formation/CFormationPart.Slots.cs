using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// CFormationPart의 슬롯 조작 (고르기, 자리 바꾸기, 빼기)과 카드 넣기·끌기 안내
/// 사용 방법
///  - 직접 붙이지 않는다. CFormationPart.cs와 한 클래스(partial)로 합쳐진다.
/// </summary>
public partial class CFormationPart
{
    #region 슬롯 조작 (고르기, 자리 바꾸기, 빼기)
    // 슬롯이 가리키는 대상: 동료 편성이면 동료, 총기 편성이면 그 동료의 총기
    private string GetSlotTarget(int slot)
    {
        string companionId = CFormationReader.GetSlotCompanion(slot);
        return IsGunMode ? CFormationReader.GetCompanionGun(companionId) : companionId;
    }

    // OnClicked 이벤트를 받았을 때
    private void HandleSlotClicked(int slot)
    {
        OnSlotClicked(slot);
    }

    /// <summary>
    /// 슬롯을 눌렀을 때 (마우스 클릭, 확인 입력). 상세 설명의 [슬롯 조작] 순서대로 정한다.
    /// </summary>
    private void OnSlotClicked(int slot)
    {
        // 1) 집은 동안: 다른 슬롯이면 바꾸고, 같은 슬롯이면 취소
        if (IsPicking)
        {
            if (slot == _pickedSlot)
            {
                CancelPick();
            }
            else
            {
                SwapSlots(_pickedSlot, slot);
            }

            return;
        }

        // 2) 이미 고른 슬롯을 한 번 더: 동료가 있으면 집기
        if (slot == _selectedSlot && !string.IsNullOrEmpty(CFormationReader.GetSlotCompanion(slot)))
        {
            _pickedSlot = slot;
            Screen.Refresh();
            SetMessage(GetPickedText());
            return;
        }

        // 3) 다른 슬롯: 고르고 고르는 창(보유 목록)으로 이동
        SelectSlot(slot);
        SelectInList();
    }

    private void SelectSlot(int slot)
    {
        _selectedSlot = slot;

        string target = _isSkillMode ? CFormationReader.GetSlotCompanion(slot) : GetSlotTarget(slot);

        if (!string.IsNullOrEmpty(target))
        {
            Screen.SelectedId = target;
        }

        Screen.Refresh();

        // 동료가 있는 슬롯이면 자리 바꾸기 방법을 알려 줌
        SetMessage(string.IsNullOrEmpty(CFormationReader.GetSlotCompanion(slot)) ? string.Empty : SwapHintText);
    }

    // OnSlotDropped 이벤트를 받았을 때
    private void HandleSlotDropped(int from, int to)
    {
        SwapSlots(from, to);
    }

    // 두 슬롯을 바꿈 (자리 바꾸기, 슬롯을 슬롯에 끌어다 놓기). 총기·스킬은 동료를 따라감
    private void SwapSlots(int from, int to)
    {
        _pickedSlot = NoSlot;
        CPartyManager party = CPartyManager.Instance;

        if (party == null)
        {
            ShowResult(CFormationReader.NotReadyText);
            return;
        }

        PartyEditResult result = party.MoveSlot(from, to);

        // 바꾼 뒤에는 옮겨 간 슬롯을 고름 (키보드·패드 선택도 그 슬롯으로)
        if (result == PartyEditResult.Success)
        {
            _selectedSlot = to;
        }

        ShowResult(CFormationReader.PartyResultText(result));
        SelectSlotObject(_selectedSlot);
    }

    private void CancelPick()
    {
        int slot = _pickedSlot;
        _pickedSlot = NoSlot;
        SetMessage(string.Empty);
        Screen.Refresh();
        SelectSlotObject(slot);
    }

    // 키보드·패드 선택을 그 슬롯으로
    private void SelectSlotObject(int slot)
    {
        if (EventSystem.current != null && slot >= 0 && slot < _slots.Length)
        {
            EventSystem.current.SetSelectedGameObject(_slots[slot].gameObject);
        }
    }

    // 마우스로 슬롯을 슬롯 줄 밖에 놓음: 빼기 (스킬 편성은 빼는 개념이 없음)
    private void HandleSlotDraggedOut(int slot)
    {
        _pickedSlot = NoSlot;

        if (!_isSkillMode)
        {
            RemoveFromSlot(slot);
        }
    }

    // 한 칸 빼기: 동료 편성 = 그 슬롯의 동료, 총기 편성 = 그 동료의 총기
    private void RemoveFromSlot(int slot)
    {
        _selectedSlot = slot;
        string companionId = CFormationReader.GetSlotCompanion(slot);

        if (string.IsNullOrEmpty(companionId))
        {
            return;
        }

        CPartyManager party = CPartyManager.Instance;
        CEquipmentManager equipment = CEquipmentManager.Instance;

        if (IsGunMode && equipment != null)
        {
            ShowResult(CFormationReader.EquipmentResultText(equipment.UnequipCompanion(companionId)));
        }
        else if (!IsGunMode && party != null)
        {
            ShowResult(CFormationReader.PartyResultText(party.Unequip(slot)));
        }
        else
        {
            ShowResult(CFormationReader.NotReadyText);
        }
    }
    #endregion

    #region 카드 넣기
    // 카드를 패드로 고르기만 했을 때: 상세만 바꿈
    private void ShowDetail(string id)
    {
        Screen.SelectedId = id;
        Screen.ListPanel.SetSelected(id);
        DrawDetail();
    }

    #region 끌기 안내
    // 끌던 슬롯·카드가 슬롯 위로 올라옴: 놓으면 무슨 일이 생기는지 안내 줄에 씀 (동료 편성만)
    private void HandleSlotDragEnter(int slot, int fromSlot, string cardId)
    {
        if (IsGunMode || _isSkillMode)
        {
            return;
        }

        if (fromSlot >= 0)
        {
            string from = GetShortName(CFormationReader.GetSlotCompanion(fromSlot));
            string to = GetShortName(CFormationReader.GetSlotCompanion(slot));
            SetMessage(string.Format(DragSwapFormat, from, CNameText.Josa(from, "과", "와"), to), _blockedMessageColor);
            return;
        }

        string cardName = GetShortName(cardId);
        SetMessage(string.Format(DragInsertFormat, slot + 1, cardName, CNameText.Josa(cardName, "이", "가")), _guideMessageColor);
    }

    private void HandleSlotDragLeave(int slot)
    {
        SetMessage(string.Empty);
    }

    // 슬롯을 끄는 중 줄 밖으로 나가면 "놓으면 딜러가 편성에서 해제됩니다."
    private void HandleSlotDragOutChanged(int slot, bool isOut)
    {
        if (IsGunMode || _isSkillMode)
        {
            return;
        }

        if (!isOut)
        {
            SetMessage(string.Empty);
            return;
        }

        string memberName = GetShortName(CFormationReader.GetSlotCompanion(slot));
        SetMessage(string.Format(DragOutFormat, memberName, CNameText.Josa(memberName, "이", "가")), _removeMessageColor);
    }

    // 색을 정해서 안내 줄을 씀 (끌기 안내용)
    private void SetMessage(string message, Color color)
    {
        SetMessage(message);
        _messageLabel.color = color;
    }

    // "딜러 SSR" → "딜러" (뒤에 붙은 등급을 뺀 동료 이름)
    private static string GetShortName(string companionId)
    {
        string companionName = CFormationReader.GetCompanionName(companionId);

        if (string.IsNullOrEmpty(companionName))
        {
            return string.Empty;
        }

        int space = companionName.LastIndexOf(' ');

        if (space > 0 && companionName.Substring(space + 1).ToUpperInvariant() == companionName.Substring(space + 1))
        {
            companionName = companionName.Substring(0, space);
        }

        return companionName;
    }
    #endregion

    // OnCardDropped 이벤트를 받았을 때
    private void HandleCardDropped(int slot, string id)
    {
        OnCardDropped(slot, id);
    }

    // 카드를 슬롯에 끌어다 놓음: 그 슬롯을 고르고 넣음 (스킬 편성이면 그 슬롯 동료의 스킬을 바꿈)
    private void OnCardDropped(int slot, string id)
    {
        _selectedSlot = slot;

        if (_isSkillMode)
        {
            OnSkillCardClicked(id);
            return;
        }

        AssignToSlot(id);
    }

    // 카드를 눌렀을 때(확인 입력 · 더블클릭): 고른 슬롯에 넣음
    private void AssignToSlot(string id)
    {
        Screen.SelectedId = id;

        if (IsGunMode)
        {
            AssignGun(id);
        }
        else
        {
            AssignCompanion(id);
        }
    }

    private void AssignCompanion(string companionId)
    {
        CPartyManager party = CPartyManager.Instance;

        if (party == null)
        {
            ShowResult(CFormationReader.NotReadyText);
            return;
        }

        PartyEditResult result = party.Equip(_selectedSlot, companionId);

        // 다음 빈 슬롯으로 넘어가 연달아 넣기 쉽게 (어느 슬롯이 비었는지는 팀원 데이터에서 다시 읽음)
        if (result == PartyEditResult.Success)
        {
            int empty = CFormationReader.FindEmptySlot();

            if (empty >= 0)
            {
                _selectedSlot = empty;
            }
        }

        ShowResult(CFormationReader.PartyResultText(result));
    }

    private void AssignGun(string gunId)
    {
        CEquipmentManager equipment = CEquipmentManager.Instance;
        string companionId = CFormationReader.GetSlotCompanion(_selectedSlot);

        if (equipment == null)
        {
            ShowResult(CFormationReader.NotReadyText);
            return;
        }

        // 어느 동료에게 줄지는 화면이 고른 슬롯으로 정함. 빈 슬롯이면 줄 대상이 없음
        if (string.IsNullOrEmpty(companionId))
        {
            ShowResult(NeedCompanionText);
            return;
        }

        ShowResult(CFormationReader.EquipmentResultText(equipment.EquipToCompanion(companionId, gunId)));
    }

    // 결과 문구를 띄우고 다시 그림 (팀원 이벤트로도 다시 그려지지만, 실패해서 이벤트가 없을 때도 선택 표시를 맞추기 위해)
    private void ShowResult(string message)
    {
        Screen.Refresh();
        SetMessage(message);
    }

    // 안내 줄을 쓰고 색을 고른다. 안내(하늘색) / 막힘(금색) / 그 밖의 결과(원래 색)
    // 빈 글이면, 동료가 한 명도 편성되지 않은 동료 편성 화면에서는 편성 안내를 띄움
    private void SetMessage(string message)
    {
        if (!_hasMessageColor)
        {
            _messageColor = _messageLabel.color;
            _hasMessageColor = true;
        }

        if (string.IsNullOrEmpty(message) && !IsGunMode && !_isSkillMode && CFormationBulkEdit.CountPartyMembers() == 0)
        {
            message = VacantHintText;
        }
        else if (string.IsNullOrEmpty(message) && _isSkillMode && _skillView != null)
        {
            message = SkillSavedHintText;
        }

        Color color = _messageColor;

        if (message == NeedCompanionText || message == GunZoneLockedText
            || message == CFormationReader.PlayerGunText || message == CFormationReader.LockedText)
        {
            color = _blockedMessageColor;
        }
        else if (message == VacantHintText || message == SwapHintText || (IsPicking && message == GetPickedText()))
        {
            color = _guideMessageColor;
        }
        else if (message == SkillSavedHintText)
        {
            color = _noteMessageColor;
        }

        _messageLabel.color = color;
        _messageLabel.text = message;
    }

    // "딜러와 자리를 바꿀 동료를 선택하세요." (집은 슬롯의 동료 이름)
    private string GetPickedText()
    {
        string companionName = GetShortName(CFormationReader.GetSlotCompanion(_pickedSlot));

        if (string.IsNullOrEmpty(companionName))
        {
            return PickedText;
        }

        return string.Format(PickedNameFormat, companionName, CNameText.Josa(companionName, "과", "와"));
    }
    #endregion
}
