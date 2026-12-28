using System.Collections.Generic;
using UnityEngine;

#region 상세 설명
/*
[여러 칸을 한 번에 바꾸기]
슬롯 옆 "자동 편성"과 "전체 비우기"가 하는 실제 작업. 확인 창을 띄우는 일은 편성 파트가 하고, 여기서는 팀원 함수만 부른다.
- 자동 편성(동료): 레벨이 높은 순(같으면 등급 순, 팀원 레벨 정렬 그대로)으로 슬롯 1번부터 채운다.
- 자동 장착(총기): 편성된 동료에게 슬롯 순서대로 레벨이 높은 총기를 하나씩 준다. 알파나 편성하지 않은 동료가 든 총기는 건너뛴다.
- 전체 비우기(동료): 모든 슬롯을 비운다.
- 총기 빼기(총기): 편성하지 않은 동료까지 보유 동료 전원의 총기를 뺀다.
- 칸마다 팀원 함수를 부르고, 실패한 칸이 있으면 마지막 실패 문구를 돌려준다. (모두 성공하면 빈 문자열)
*/
#endregion
/// <summary>
/// 편성 파트의 자동 편성·전체 비우기 작업
/// 사용 방법
///  - 붙이지 않는다. 편성 파트가 확인 창의 "적용"에서 CFormationBulkEdit.AutoFill(총기 편성인지)처럼 부르고, 돌려받은 문구를 보여 준다.
/// </summary>
public static class CFormationBulkEdit
{
    /// <summary>
    /// 자동 편성(동료) 또는 자동 장착(총기). 결과 문구를 돌려준다.
    /// </summary>
    public static string AutoFill(bool isGunMode)
    {
        return isGunMode ? AutoFillGuns() : AutoFillCompanions();
    }

    /// <summary>
    /// 전체 비우기(동료) 또는 총기 빼기(총기). 결과 문구를 돌려준다.
    /// </summary>
    public static string ClearAll(bool isGunMode)
    {
        return isGunMode ? ClearGuns() : ClearCompanions();
    }

    /// <summary>
    /// 자동 편성으로 채울 동료 수 (확인 창 문구에 씀)
    /// </summary>
    public static int GetAutoFillCount()
    {
        return Mathf.Min(CPartyData.SlotCount, CFormationReader.GetOwnedCompanionsByLevel().Count);
    }

    /// <summary>
    /// 자동 편성 버튼을 누를 수 있는지 (동료: 보유 동료가 있음, 총기: 편성된 동료가 있음)
    /// </summary>
    public static bool CanAutoFill(bool isGunMode)
    {
        if (isGunMode)
        {
            return CountPartyMembers() > 0;
        }

        return CFormationReader.GetOwnedCompanionsByLevel().Count > 0;
    }

    /// <summary>
    /// 비울 것이 있는지 (동료: 편성된 동료가 있음, 총기: 총기를 든 보유 동료가 있음)
    /// </summary>
    public static bool HasAnythingToClear(bool isGunMode)
    {
        if (isGunMode)
        {
            foreach (string companionId in CFormationReader.GetOwnedCompanionIds())
            {
                if (!string.IsNullOrEmpty(CFormationReader.GetCompanionGun(companionId)))
                {
                    return true;
                }
            }

            return false;
        }

        return CountPartyMembers() > 0;
    }

    /// <summary>
    /// 편성된 동료 수
    /// </summary>
    public static int CountPartyMembers()
    {
        int count = 0;

        for (int i = 0; i < CPartyData.SlotCount; i++)
        {
            if (!string.IsNullOrEmpty(CFormationReader.GetSlotCompanion(i)))
            {
                count++;
            }
        }

        return count;
    }

    // 슬롯 1번부터 레벨이 높은 동료를 넣음. 이미 다른 슬롯에 있는 동료면 팀원 규칙대로 자리가 바뀐다.
    private static string AutoFillCompanions()
    {
        CPartyManager party = CPartyManager.Instance;

        if (party == null)
        {
            return CFormationReader.NotReadyText;
        }

        List<OwnedCompanion> owned = CFormationReader.GetOwnedCompanionsByLevel();
        int count = Mathf.Min(CPartyData.SlotCount, owned.Count);
        string message = string.Empty;

        for (int i = 0; i < count; i++)
        {
            string result = CFormationReader.PartyResultText(party.Equip(i, owned[i].companionId));

            if (!string.IsNullOrEmpty(result))
            {
                message = result;
            }
        }

        return message;
    }

    // 편성된 동료에게 슬롯 순서대로 레벨이 높은 총기를 하나씩. 알파나 편성하지 않은 동료가 든 총기는 건너뜀
    private static string AutoFillGuns()
    {
        CEquipmentManager equipment = CEquipmentManager.Instance;

        if (equipment == null)
        {
            return CFormationReader.NotReadyText;
        }

        List<GunListItem> guns = equipment.GetGunList(EquipmentSortType.Level);
        int gunIndex = 0;
        string message = string.Empty;

        for (int i = 0; i < CPartyData.SlotCount; i++)
        {
            string companionId = CFormationReader.GetSlotCompanion(i);

            if (string.IsNullOrEmpty(companionId))
            {
                continue;
            }

            // 줄 수 있는 다음 총기 찾기
            while (gunIndex < guns.Count && !CanAutoEquip(guns[gunIndex]))
            {
                gunIndex++;
            }

            if (gunIndex >= guns.Count)
            {
                break;
            }

            string result = CFormationReader.EquipmentResultText(equipment.EquipToCompanion(companionId, guns[gunIndex].Id));
            gunIndex++;

            if (!string.IsNullOrEmpty(result))
            {
                message = result;
            }
        }

        return message;
    }

    // 자동 장착에 써도 되는 총기인지 (아무도 들지 않았거나 편성된 동료가 든 총기)
    private static bool CanAutoEquip(GunListItem gun)
    {
        if (gun.IsEquipped)
        {
            return false;
        }

        return !gun.IsEquippedByCompanion || CFormationReader.FindPartySlot(gun.EquippedCompanionId) >= 0;
    }

    private static string ClearCompanions()
    {
        CPartyManager party = CPartyManager.Instance;

        if (party == null)
        {
            return CFormationReader.NotReadyText;
        }

        string message = string.Empty;

        for (int i = 0; i < CPartyData.SlotCount; i++)
        {
            if (string.IsNullOrEmpty(CFormationReader.GetSlotCompanion(i)))
            {
                continue;
            }

            string result = CFormationReader.PartyResultText(party.Unequip(i));

            if (!string.IsNullOrEmpty(result))
            {
                message = result;
            }
        }

        return message;
    }

    // 편성 밖 동료까지 보유 동료 전원의 총기를 뺌
    private static string ClearGuns()
    {
        CEquipmentManager equipment = CEquipmentManager.Instance;

        if (equipment == null)
        {
            return CFormationReader.NotReadyText;
        }

        string message = string.Empty;

        foreach (string companionId in CFormationReader.GetOwnedCompanionIds())
        {
            // 총기가 없는 동료는 건너뜀
            if (string.IsNullOrEmpty(CFormationReader.GetCompanionGun(companionId)))
            {
                continue;
            }

            string result = CFormationReader.EquipmentResultText(equipment.UnequipCompanion(companionId));

            if (!string.IsNullOrEmpty(result))
            {
                message = result;
            }
        }

        return message;
    }
}
