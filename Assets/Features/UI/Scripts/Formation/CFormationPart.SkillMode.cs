using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// CFormationPart의 스킬 편성 모드 (고른 슬롯 동료의 스킬 바꾸기)
/// 사용 방법
///  - 직접 붙이지 않는다. CFormationPart.cs와 한 클래스(partial)로 합쳐진다.
/// </summary>
public partial class CFormationPart
{
    #region 스킬 편성 모드
    // 상세는 고른 슬롯의 동료, 오른쪽은 해금한 스킬 목록
    private void RefreshSkillMode()
    {
        string companionId = CFormationReader.GetSlotCompanion(_selectedSlot);
        Screen.SelectedId = string.IsNullOrEmpty(companionId) ? null : companionId;

        DrawSkillList();
        DrawDetail();
        DrawSlots();
    }

    // 고른 슬롯 동료의 고를 수 있는 액티브 효과를 카드로 (사용 중인 효과는 테두리 + "사용 중")
    private void DrawSkillList()
    {
        string companionId = CFormationReader.GetSlotCompanion(_selectedSlot);

        if (string.IsNullOrEmpty(companionId))
        {
            _skillView?.Hide();
            Screen.ListPanel.ShowMessage(SkillListTitle, NeedCompanionText);
            return;
        }

        OwnedCompanion owned;
        CCompanionData data;

        if (!TryGetSkillOwner(companionId, out owned, out data))
        {
            _skillView?.Hide();
            Screen.ListPanel.ShowMessage(SkillListTitle, NotReadySkillListText);
            return;
        }

        // 스킬 변경 화면: 보유 목록 자리를 덮고 ★1~★5 카드를 그림 (상시 효과 동료도 카드로 보여 줌)
        if (_skillView != null)
        {
            Screen.ListPanel.ShowMessage(string.Empty, string.Empty);
            _skillView.Draw(companionId, GetShortName(companionId), owned, data);
            return;
        }

        List<StarUnlock> unlocks = data.skill.GetSelectableUnlocks(owned.Star);

        if (unlocks.Count == 0)
        {
            Screen.ListPanel.ShowMessage(SkillListTitle, PassiveSkillListText);
            return;
        }

        int usingStar = owned.GetSkillStar(data.skill);
        _skillEntries.Clear();

        for (int i = 0; i < unlocks.Count; i++)
        {
            StarUnlock unlock = unlocks[i];
            bool isUsing = unlock.star == usingStar;

            _skillEntries.Add(new CUpgradeEntry
            {
                id = SkillCardPrefix + unlock.star,
                displayName = string.Format(SkillCardNameFormat, unlock.star, GetUnlockName(unlock)),
                kindName = data.skill.displayName,
                companionType = data.type,
                grade = data.grade,
                icon = data.icon,
                level = owned.Level,
                star = unlock.star,
                badge = isUsing ? UsingSkillBadge : string.Empty,
                isMarked = isUsing
            });
        }

        // 제목을 "스킬"로 바꾼 뒤 카드를 그림 (카드가 있으면 안내 문구는 Draw가 숨김)
        Screen.ListPanel.ShowMessage(SkillListTitle, string.Empty);
        Screen.ListPanel.Draw(_skillEntries, SkillCardPrefix + usingStar, Screen.ListPanel.SetSelected, OnSkillCardClicked);
    }

    // 스킬 카드를 눌렀을 때(확인 입력 · 더블클릭): 고른 슬롯 동료의 스킬을 그 성급 효과로 바꿈
    private void OnSkillCardClicked(string cardId)
    {
        string companionId = CFormationReader.GetSlotCompanion(_selectedSlot);
        int star;
        CPartyManager party = CPartyManager.Instance;

        if (party == null || string.IsNullOrEmpty(companionId) || !TryParseSkillCard(cardId, out star))
        {
            ShowResult(NeedCompanionText);
            return;
        }

        SkillSelectResult result = party.SelectSkill(companionId, star);
        ShowResult(SkillResultText(result, companionId, star));
        Screen.ListPanel.SetSelected(cardId);
    }

    private static bool TryParseSkillCard(string cardId, out int star)
    {
        star = 0;
        return !string.IsNullOrEmpty(cardId) && cardId.StartsWith(SkillCardPrefix)
            && int.TryParse(cardId.Substring(SkillCardPrefix.Length), out star);
    }

    // 보유 동료와 스킬 데이터 (없으면 false)
    private static bool TryGetSkillOwner(string companionId, out OwnedCompanion owned, out CCompanionData data)
    {
        CPartyManager party = CPartyManager.Instance;
        CGameDatabase db = CGameDatabase.Instance;

        owned = party != null ? party.Inventory.Get(companionId) : null;
        data = db != null ? db.GetCompanion(companionId) : null;

        return owned != null && data != null && data.skill != null;
    }

    private static string GetUnlockName(StarUnlock unlock)
    {
        return CSkillValuePreview.GetEffectName(unlock.effect);
    }

    // 슬롯 아래 줄: 지금 사용 중인 효과 (★3 스턴). 고를 것이 없으면 스킬 이름
    private static string GetUsingSkillText(string companionId)
    {
        OwnedCompanion owned;
        CCompanionData data;

        if (!TryGetSkillOwner(companionId, out owned, out data))
        {
            return CFormationReader.GetSkillName(companionId);
        }

        StarUnlock unlock;

        if (!data.skill.TryGetSelectedUnlock(owned.Star, owned.selectedSkillStar, out unlock))
        {
            return CFormationReader.GetSkillName(companionId);
        }

        return string.Format(SkillSlotTextFormat, unlock.star, GetUnlockName(unlock));
    }

    // 스킬 변경 화면 슬롯: 사용 중인 효과 이름과 "★ 4" (상시 효과 동료는 "상시 효과" / "패시브")
    private static void GetSlotSkill(string companionId, out string effectName, out string starText)
    {
        OwnedCompanion owned;
        CCompanionData data;
        effectName = CFormationReader.GetSkillName(companionId);
        starText = string.Empty;

        if (!TryGetSkillOwner(companionId, out owned, out data))
        {
            return;
        }

        if (data.skill.isPassive)
        {
            effectName = SlotPassiveName;
            starText = SlotPassiveStar;
            return;
        }

        StarUnlock unlock;

        if (data.skill.TryGetSelectedUnlock(owned.Star, owned.selectedSkillStar, out unlock))
        {
            effectName = GetUnlockName(unlock);
            starText = string.Format(SlotStarFormat, unlock.star);
        }
    }

    private static string SkillResultText(SkillSelectResult result, string companionId, int star)
    {
        switch (result)
        {
            case SkillSelectResult.Success:
                OwnedCompanion owned;
                CCompanionData data;
                StarUnlock unlock;

                if (TryGetSkillOwner(companionId, out owned, out data) && data.skill.TryGetSelectedUnlock(owned.Star, star, out unlock))
                {
                    return string.Format(SkillChangedFormat, unlock.star, GetUnlockName(unlock));
                }

                return string.Empty;

            case SkillSelectResult.Locked:
                return SkillLockedText;

            case SkillSelectResult.NotOwned:
                return CFormationReader.PartyResultText(PartyEditResult.NotOwned);

            case SkillSelectResult.NoSelectableSkill:
                return PassiveSkillListText;

            default:
                return SkillInvalidText;
        }
    }

    // 버튼을 눌렀을 때
    private void OnClickSkillRow()
    {
        EnterSkillMode();
    }

    // 동료 편성에서 NextFloor 입력, "액티브 스킬" 줄: 상세 동료가 편성돼 있으면 그 슬롯을 골라 스킬 편성으로
    private void EnterSkillMode()
    {
        if (IsGunMode || _isSkillMode)
        {
            return;
        }

        int slot = CFormationReader.FindPartySlot(Screen.SelectedId);

        if (slot >= 0)
        {
            _selectedSlot = slot;
        }

        _isSkillMode = true;
        _pickedSlot = NoSlot;
        SetMessage(string.Empty);
        Screen.Refresh();
        SelectSlotObject(_selectedSlot);
    }

    // 스킬 편성에서 NextFloor 입력, 뒤로가기: 동료 편성으로 돌아가 "액티브 스킬" 줄을 고름
    private void ExitSkillMode()
    {
        _isSkillMode = false;
        _pickedSlot = NoSlot;
        SetMessage(string.Empty);
        Screen.Refresh();

        if (EventSystem.current != null)
        {
            GameObject target = _skillRow.gameObject.activeInHierarchy ? _skillRow.gameObject : _slots[_selectedSlot].gameObject;
            EventSystem.current.SetSelectedGameObject(target);
        }
    }
    #endregion
}
