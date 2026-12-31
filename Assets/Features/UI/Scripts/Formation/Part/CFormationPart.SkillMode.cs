using UnityEngine;

/// <summary>
/// CFormationPart의 스킬 변경 (고른 슬롯 동료의 스킬 바꾸기)
/// 사용 방법
///  - 직접 붙이지 않는다. CFormationPart.cs와 한 클래스(partial)로 합쳐진다.
///  - 목록 자리에 스킬 줄(CSkillChangeView)을 켠다. 슬롯은 동료를 고르는 데만 쓴다.
/// </summary>
public partial class CFormationPart
{
    // 고른 슬롯 → 커서가 있는 슬롯 → 첫 동료 순서로 연다
    private void EnterSkillMode()
    {
        int slot = FindMember(_selectedSlot);

        if (slot == NoSlot)
        {
            return;
        }

        ClearHeld();
        _mode = EFormationMode.Skill;
        SelectSkillSlot(slot);
    }

    private void ExitSkillMode()
    {
        _mode = EFormationMode.Normal;
        _selectedSlot = FindOpenSlot();
        RefreshAndSelect(_skillButton.gameObject);
    }

    // 그 슬롯의 동료로 스킬 줄을 바꾼다. 빈 슬롯은 고를 수 없다
    private void SelectSkillSlot(int slot)
    {
        if (string.IsNullOrEmpty(CFormationReader.GetSlotCompanion(slot)))
        {
            return;
        }

        _selectedSlot = slot;
        Screen.Refresh();
        CUISelection.Select(_skillView.GetFirstSelected());
    }

    private void DrawSkillView()
    {
        OwnedCompanion owned;
        CCompanionData data;

        if (IsSkillMode && TryGetSkillOwner(CFormationReader.GetSlotCompanion(_selectedSlot), out owned, out data))
        {
            _skillView.Draw(owned, data, _slots[_selectedSlot].Button);
        }
        else
        {
            _skillView.Hide();
        }
    }

    // 스킬 줄을 눌렀을 때: 바로 바뀐다
    private void HandleSkillPicked(int star)
    {
        CPartyManager party = CPartyManager.Instance;

        if (party != null)
        {
            party.SelectSkill(CFormationReader.GetSlotCompanion(_selectedSlot), star);
            Screen.Refresh();
        }
    }

    private void OnClickSkillExit()
    {
        ExitSkillMode();
    }

    // 마우스로 누르면 쓰고 있는 스킬, 키보드와 패드는 커서가 마지막에 있던 스킬
    private void HandleSkillInfoPressed(bool isMouse)
    {
        OpenSkillInfo(isMouse && _skillView.UsingStar > 0 ? _skillView.UsingStar : _skillView.FocusedStar);
    }

    private void OpenSkillInfo(int star)
    {
        OwnedCompanion owned;
        CCompanionData data;

        if (TryGetSkillOwner(CFormationReader.GetSlotCompanion(_selectedSlot), out owned, out data))
        {
            _skillInfoPopup.Open(owned, data, star);
        }
    }

    // 슬롯 아래 스킬 칸의 그림. 빈 슬롯이면 null
    private Sprite GetUsingSkillIcon(string companionId)
    {
        OwnedCompanion owned;
        CCompanionData data;

        if (!TryGetSkillOwner(companionId, out owned, out data))
        {
            return null;
        }

        return _art.GetSlotSkillIcon(data.type, data.skill, owned.Star, owned.selectedSkillStar);
    }

    // 보유 동료와 스킬 데이터. 하나라도 없으면 false
    private static bool TryGetSkillOwner(string companionId, out OwnedCompanion owned, out CCompanionData data)
    {
        CPartyManager party = CPartyManager.Instance;
        CGameDatabase database = CGameDatabase.Instance;
        bool hasId = !string.IsNullOrEmpty(companionId);

        owned = hasId && party != null ? party.Inventory.Get(companionId) : null;
        data = hasId && database != null ? database.GetCompanion(companionId) : null;
        return owned != null && data != null && data.skill != null;
    }
}
