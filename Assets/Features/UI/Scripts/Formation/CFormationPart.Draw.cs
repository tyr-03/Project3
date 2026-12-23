using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// CFormationPart의 편성 파트 그리기 (상세, 슬롯, 목록)
/// 사용 방법
///  - 직접 붙이지 않는다. CFormationPart.cs와 한 클래스(partial)로 합쳐진다.
/// </summary>
public partial class CFormationPart
{
    #region 그리기
    // 그림 칸·이름(공통 화면)과 동료일 때 스킬·장착 총기 줄
    private void DrawDetail()
    {
        CUpgradeEntry entry = Source.Get(Screen.SelectedId);
        Screen.DrawEntry(entry);
        // 스킬 변경 화면은 이름 뒤에 보유 성급 ("에스퍼 ★4")
        string nameSuffix = _isSkillMode && entry != null ? string.Format(SlotStarFormat, entry.star) : null;
        Style?.DrawIdentity(entry, nameSuffix);

        // 스킬 변경 화면이 열려 있으면 그 자리에 스킬 설명 상자가 있음
        bool showRows = entry != null && !IsGunMode && !(_isSkillMode && _skillView != null && _skillView.IsOpen);
        _skillRow.gameObject.SetActive(showRows);
        _gunRow.gameObject.SetActive(showRows);
        DrawGunDetail(entry);

        if (!showRows)
        {
            return;
        }

        _skillValue.text = CFormationReader.GetSkillName(entry.id);
        _gunValue.text = GetGunRowText(CFormationReader.GetCompanionGun(entry.id));
    }

    // 총기 편성: 그림 위 "알파 장착 중", 이름 아래 장착 대상(고른 슬롯 동료) / 현재 장착(그 동료의 총기)
    private void DrawGunDetail(CUpgradeEntry entry)
    {
        bool isGunDetail = IsGunMode && !_isSkillMode && entry != null;

        if (_stateTag != null)
        {
            // 알파 총기 = "알파 장착 중"(금색), 고른 슬롯 동료가 든 총기 = "장착 중", 그 밖 = "교체 후보"
            CEquipmentManager equipment = CEquipmentManager.Instance;
            bool isPlayerGun = isGunDetail && equipment != null && equipment.EquippedGunId == entry.id;
            string slotCompanion = CFormationReader.GetSlotCompanion(_selectedSlot);
            bool isSlotGun = isGunDetail && !string.IsNullOrEmpty(slotCompanion) && CFormationReader.GetCompanionGun(slotCompanion) == entry.id;
            _stateTag.SetActive(isGunDetail);
            _stateTagLabel.text = isPlayerGun ? PlayerStateText : (isSlotGun ? EquippedBadge : CandidateStateText);
            _stateTagLabel.color = isPlayerGun ? _stateTagGoldColor : _stateTagNormalColor;
        }

        if (_gunDetails == null)
        {
            return;
        }

        _gunDetails.SetActive(isGunDetail);

        if (!isGunDetail)
        {
            return;
        }

        string companionId = CFormationReader.GetSlotCompanion(_selectedSlot);

        if (string.IsNullOrEmpty(companionId))
        {
            _gunTargetValue.text = GunTargetEmptyText;
            _gunCurrentValue.text = NoValueText;
            return;
        }

        _gunTargetValue.text = string.Format(GunTargetFormat, _selectedSlot + 1, GetShortName(companionId));
        string gunName = CFormationReader.GetGunName(CFormationReader.GetCompanionGun(companionId));
        int space = string.IsNullOrEmpty(gunName) ? -1 : gunName.LastIndexOf(' ');
        // "저격총 SSR" → "저격총　·　SSR"
        _gunCurrentValue.text = space > 0 ? gunName.Substring(0, space) + "　·　" + gunName.Substring(space + 1) : (string.IsNullOrEmpty(gunName) ? NoValueText : gunName);
    }

    private void DrawSlots()
    {
        for (int i = 0; i < _slots.Length; i++)
        {
            string companionId = CFormationReader.GetSlotCompanion(i);
            bool hasMember = !string.IsNullOrEmpty(companionId);

            // 아래 줄: 총기 편성 = 장착 총기, 스킬 편성 = 액티브 스킬 (동료 편성은 비움)
            string gunId = null;
            string subText = string.Empty;

            if (hasMember && _isSkillMode)
            {
                subText = GetUsingSkillText(companionId);
            }
            else if (hasMember && IsGunMode)
            {
                gunId = CFormationReader.GetCompanionGun(companionId);
                subText = CFormationReader.GetGunName(gunId);
            }

            string memberName = hasMember ? CFormationReader.GetCompanionName(companionId) : null;
            _slots[i].Draw(memberName, CFormationReader.GetCompanionFace(companionId), subText, i == _selectedSlot, i == _pickedSlot);

            // 스킬 변경 화면: 큰 효과 이름 + 아래 띠(동료 · ★성급)
            bool isSkillLook = hasMember && _isSkillMode && _skillView != null;
            string effectName = string.Empty;
            string starText = string.Empty;

            if (isSkillLook)
            {
                GetSlotSkill(companionId, out effectName, out starText);
            }

            CCompanionData skillCompanion = isSkillLook && CGameDatabase.Instance != null ? CGameDatabase.Instance.GetCompanion(companionId) : null;
            Sprite skillArt = skillCompanion != null ? (skillCompanion.illust != null ? skillCompanion.illust : skillCompanion.icon) : null;
            _slots[i].SetSkillLook(isSkillLook, effectName, isSkillLook ? GetShortName(companionId) : string.Empty, starText, skillArt);

            // 동료가 있는 슬롯만 마우스로 끌 수 있음
            _slots[i].CanDrag = hasMember;
            if (Style != null)
            {
                // 총기 편성에서 총기를 들지 않은 동료는 기본 총기(리볼버) 그림
                bool isGunLook = hasMember && IsGunMode && !_isSkillMode;
                Sprite gunSprite = Style.GetSlotGun(gunId);
                if (gunSprite == null && isGunLook)
                {
                    gunSprite = Style.GetDefaultGun();
                }
                _slots[i].DrawGun(gunSprite);

                // 총기 편성: 큰 총기 그림 + 띠(얼굴 · 직군 · 총기 종류) + 총기 등급선
                CEquipmentData gun = isGunLook && !string.IsNullOrEmpty(gunId) && CGameDatabase.Instance != null ? CGameDatabase.Instance.GetEquipment(gunId) : null;
                string gunKind = gun != null ? GetGunKindName(gun) : CFormationReader.DefaultGunText;
                Color gradeColor = gun != null ? Style.GetGradeColor(gun.grade) : Color.clear;
                _slots[i].SetGunLook(isGunLook, gunSprite, CFormationReader.GetCompanionFace(companionId), isGunLook ? GetShortName(companionId) : string.Empty, gunKind, gradeColor);

                // 동료 편성: 원화 + 이름·등급 + 띠(Lv)
                bool isCompanionLook = hasMember && !IsGunMode && !_isSkillMode;
                CCompanionData companion = isCompanionLook && CGameDatabase.Instance != null ? CGameDatabase.Instance.GetCompanion(companionId) : null;
                string gradeText = companion != null ? companion.grade.ToString() : string.Empty;
                Color companionGrade = companion != null ? Style.GetGradeColor(companion.grade) : Color.clear;
                Sprite art = companion != null ? (companion.illust != null ? companion.illust : companion.icon) : null;
                string levelText = isCompanionLook ? string.Format(SlotLevelFormat, GetCompanionLevel(companionId)) : string.Empty;
                _slots[i].SetCompanionLook(isCompanionLook, art, isCompanionLook ? GetShortName(companionId) : string.Empty, gradeText, companionGrade, levelText);
            }
        }

        _slotCountLabel.text = string.Format(SlotCountFormat, CFormationBulkEdit.CountPartyMembers(), CPartyData.SlotCount);

        // 스킬 편성에는 자동 편성·비우기·대상 설정이 없음 (확인 = 동료 편성으로 돌아가기)
        _autoButton.gameObject.SetActive(!_isSkillMode);
        _clearButton.gameObject.SetActive(!_isSkillMode);
        _targetButton.gameObject.SetActive(!_isSkillMode);
        _targetButton.interactable = CFormationBulkEdit.CountPartyMembers() > 0;

        // 슬롯 옆 버튼: 할 것이 있을 때만 누를 수 있음 (자리는 그대로)
        _clearButton.interactable = CFormationBulkEdit.HasAnythingToClear(IsGunMode);
        _clearLabel.text = IsGunMode ? ClearGunText : ClearCompanionText;
        _clearLabel.color = _clearButton.interactable ? _removeMessageColor : _disabledLabelColor;
        _autoButton.interactable = CFormationBulkEdit.CanAutoFill(IsGunMode);
        _autoLabel.text = IsGunMode ? AutoGunText : AutoCompanionText;
    }

    private static int GetCompanionLevel(string companionId)
    {
        foreach (OwnedCompanion owned in CFormationReader.GetOwnedCompanionsByLevel())
        {
            if (owned.companionId == companionId)
            {
                return owned.Level;
            }
        }

        return 1;
    }

    // "산탄총 SSR" → "산탄총 · SSR" (왼쪽 장착 총기 줄)
    private static string GetGunRowText(string gunId)
    {
        CEquipmentData gun = !string.IsNullOrEmpty(gunId) && CGameDatabase.Instance != null ? CGameDatabase.Instance.GetEquipment(gunId) : null;
        return gun != null ? string.Format(GunRowFormat, GetGunKindName(gun), gun.grade) : CFormationReader.GetGunName(gunId);
    }

    // "돌격소총 SSR" → "돌격소총" (슬롯 띠에는 종류만, 등급은 아래 선 색으로)
    private static string GetGunKindName(CEquipmentData gun)
    {
        return CNameText.RemoveGrade(gun.displayName, gun.grade);
    }

    // 총기 카드 오른쪽 위 표시 (팀원 데이터 기준, 이 파트에 맞는 문구)
    private string GetGunBadge(string gunId)
    {
        CEquipmentManager equipment = CEquipmentManager.Instance;

        if (equipment == null)
        {
            return string.Empty;
        }

        if (equipment.EquippedGunId == gunId)
        {
            return PlayerBadge;
        }

        string owner = equipment.GetCompanionUsingGun(gunId);

        if (!string.IsNullOrEmpty(owner) && owner == CFormationReader.GetSlotCompanion(_selectedSlot))
        {
            return EquippedBadge;
        }

        return CFormationReader.GetGunOwnerBadge(owner);
    }
    #endregion
}
