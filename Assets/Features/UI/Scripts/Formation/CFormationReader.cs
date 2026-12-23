using System.Collections.Generic;
using UnityEngine;

#region 상세 설명
/*
[편성 파트에서 쓰는 팀원 데이터 읽기 모음]
편성 화면은 팀원 매니저(CPartyManager, CEquipmentManager, CGameDatabase)를 자주 읽는다.
읽는 코드가 화면 코드 사이사이에 섞여 있으면 화면 흐름을 읽기 어려워서, "읽기만 하는 함수"를 이 클래스로 모았다.
- 값을 바꾸는 일(편성·장착 호출)은 하지 않는다. 읽기와 결과 문구 바꾸기만 한다.
- 매니저가 씬에 없으면 null·-1·빈 목록을 돌려준다. (부르는 쪽이 "준비 안 됨" 문구를 띄움)
- 팀원 데이터의 빈 칸은 null 또는 빈 문자열일 수 있어서 Normalize로 null에 맞춰 비교한다.
*/
#endregion
/// <summary>
/// 강화·편성 화면 코드가 같이 쓰는 팀원 데이터 읽기 함수와 결과 문구
/// 사용 방법
///  - 붙이지 않는다. CFormationReader.GetSlotCompanion(0)처럼 바로 부른다.
/// </summary>
public static class CFormationReader
{
    #region 상수
    public const string NoneText = "없음";
    public const string DefaultGunText = "기본 총기";
    public const string NotReadyText = "편성 정보를 불러오지 못했습니다.";
    // 편성 화면이 안내 줄 색(금색 = 막힘)을 고를 때 비교하므로 public
    public const string LockedText = "지금은 편성을 바꿀 수 없습니다.";
    private const string NotOwnedText = "보유하지 않은 대상입니다.";
    public const string PlayerGunText = "알파가 장착 중인 총기입니다.";
    // 카드 표시: 편성된 동료 / 편성하지 않은 동료가 든 총기
    private const string PartyBadgeFormat = "편성 {0}";
    public const string OtherCompanionBadge = "동료 장착";
    #endregion

    #region 슬롯 · 동료 · 총기
    /// <summary>
    /// 그 슬롯의 동료 id. 비었거나 매니저가 없으면 null 또는 빈 문자열
    /// </summary>
    public static string GetSlotCompanion(int slot)
    {
        CPartyManager party = CPartyManager.Instance;
        return party != null ? party.Party.GetSlot(slot) : null;
    }

    /// <summary>
    /// 동료가 든 총기 id. 없으면 null 또는 빈 문자열
    /// </summary>
    public static string GetCompanionGun(string companionId)
    {
        CEquipmentManager equipment = CEquipmentManager.Instance;
        return equipment != null && !string.IsNullOrEmpty(companionId) ? equipment.GetCompanionGunId(companionId) : null;
    }

    /// <summary>
    /// 동료가 들어 있는 슬롯 번호. 편성되지 않았으면 -1
    /// </summary>
    public static int FindPartySlot(string companionId)
    {
        CPartyManager party = CPartyManager.Instance;
        return party != null ? party.Party.FindSlot(companionId) : -1;
    }

    /// <summary>
    /// 첫 빈 슬롯 번호. 다 찼으면 -1
    /// </summary>
    public static int FindEmptySlot()
    {
        for (int i = 0; i < CPartyData.SlotCount; i++)
        {
            if (string.IsNullOrEmpty(GetSlotCompanion(i)))
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// 총기를 편성된 동료가 들고 있는지 (카드의 "편성 중" 테두리)
    /// </summary>
    public static bool IsGunUsedByParty(string gunId)
    {
        CEquipmentManager equipment = CEquipmentManager.Instance;
        string owner = equipment != null ? equipment.GetCompanionUsingGun(gunId) : null;
        return !string.IsNullOrEmpty(owner) && FindPartySlot(owner) >= 0;
    }

    /// <summary>
    /// 동료의 카드 표시 "편성 n" (슬롯 번호는 1부터). 편성되지 않았으면 빈 문자열
    /// </summary>
    public static string GetPartyBadge(string companionId)
    {
        int slot = FindPartySlot(companionId);
        return slot >= 0 ? string.Format(PartyBadgeFormat, slot + 1) : string.Empty;
    }

    /// <summary>
    /// 동료가 든 총기의 카드 표시. 편성된 동료면 "편성 n", 아니면 "동료 장착", 든 동료가 없으면 빈 문자열
    /// </summary>
    public static string GetGunOwnerBadge(string ownerId)
    {
        if (string.IsNullOrEmpty(ownerId))
        {
            return string.Empty;
        }

        return FindPartySlot(ownerId) >= 0 ? GetPartyBadge(ownerId) : OtherCompanionBadge;
    }

    /// <summary>
    /// 보유 동료 id 목록 (편성 밖 동료 포함)
    /// </summary>
    public static List<string> GetOwnedCompanionIds()
    {
        List<string> ids = new List<string>();
        CPartyManager party = CPartyManager.Instance;

        if (party == null)
        {
            return ids;
        }

        for (int i = 0; i < party.Inventory.owned.Count; i++)
        {
            ids.Add(party.Inventory.owned[i].companionId);
        }

        return ids;
    }

    /// <summary>
    /// 레벨이 높은 순 보유 동료 (팀원 레벨 정렬: 같으면 등급 높은 순)
    /// </summary>
    public static List<OwnedCompanion> GetOwnedCompanionsByLevel()
    {
        CPartyManager party = CPartyManager.Instance;
        return party != null ? party.Inventory.GetList(CompanionSortType.Level) : new List<OwnedCompanion>();
    }

    /// <summary>
    /// 빈 칸이 null 또는 빈 문자열일 수 있어 null로 맞춘다. (비교용)
    /// </summary>
    public static string Normalize(string id)
    {
        return string.IsNullOrEmpty(id) ? null : id;
    }
    #endregion

    #region 이름
    public static string GetCompanionName(string companionId)
    {
        // 빈 슬롯 (팀원 DB는 빈 id를 넣으면 예외)
        if (string.IsNullOrEmpty(companionId))
        {
            return string.Empty;
        }

        CCompanionData data = CGameDatabase.Instance != null ? CGameDatabase.Instance.GetCompanion(companionId) : null;
        return data != null ? data.displayName : companionId;
    }

    public static string GetGunName(string gunId)
    {
        if (string.IsNullOrEmpty(gunId))
        {
            return DefaultGunText;
        }

        CEquipmentData data = CGameDatabase.Instance != null ? CGameDatabase.Instance.GetEquipment(gunId) : null;
        return data != null ? data.displayName : gunId;
    }

    // 동료의 액티브 스킬 이름 (팀원 데이터에 동료마다 스킬이 하나)
    public static string GetSkillName(string companionId)
    {
        if (string.IsNullOrEmpty(companionId))
        {
            return NoneText;
        }

        CCompanionData data = CGameDatabase.Instance != null ? CGameDatabase.Instance.GetCompanion(companionId) : null;
        return data != null && data.skill != null ? data.skill.displayName : NoneText;
    }
    #endregion

    #region 그림
    // 동료 얼굴 그림 (HUD 얼굴, 없으면 카드 그림). 빈 칸이면 null
    public static Sprite GetCompanionFace(string companionId)
    {
        if (string.IsNullOrEmpty(companionId))
        {
            return null;
        }

        CCompanionData data = CGameDatabase.Instance != null ? CGameDatabase.Instance.GetCompanion(companionId) : null;

        if (data == null)
        {
            return null;
        }

        return data.hudIcon != null ? data.hudIcon : data.icon;
    }
    #endregion

    #region 팀원 함수 결과 → 화면 문구 (성공이면 빈 문자열)
    public static string PartyResultText(PartyEditResult result)
    {
        switch (result)
        {
            case PartyEditResult.Success:
                return string.Empty;

            case PartyEditResult.Locked:
                return LockedText;

            case PartyEditResult.NotOwned:
                return NotOwnedText;

            default:
                return NotReadyText;
        }
    }

    public static string EquipmentResultText(EquipmentEquipResult result)
    {
        switch (result)
        {
            case EquipmentEquipResult.Success:
                return string.Empty;

            case EquipmentEquipResult.Locked:
                return LockedText;

            case EquipmentEquipResult.InUseByPlayer:
                return PlayerGunText;

            case EquipmentEquipResult.NotOwned:
                return NotOwnedText;

            case EquipmentEquipResult.CompanionNotOwned:
                return NotOwnedText;

            default:
                return NotReadyText;
        }
    }
    #endregion
}
