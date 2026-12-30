using System.Collections.Generic;
using UnityEngine;

#region 상세 설명
/*
[편성 파트에서 쓰는 팀원 데이터 읽기 모음]
편성 화면은 팀원 매니저(CPartyManager, CEquipmentManager, CGameDatabase)를 자주 읽는다.
읽는 코드가 화면 코드 사이사이에 섞여 있으면 화면 흐름을 읽기 어려워서, "읽기만 하는 함수"를 이 클래스로 모았다.
- 값을 바꾸는 일(편성, 장착 호출)은 하지 않는다. 읽기만 한다.
- 매니저가 씬에 없으면 null, -1, 빈 목록을 돌려준다.
- 팀원 데이터의 빈 칸은 null 또는 빈 문자열일 수 있어서 string.IsNullOrEmpty로 확인한다.
*/
#endregion
/// <summary>
/// 강화, 편성 화면 코드가 같이 쓰는 팀원 데이터 읽기 함수
/// 사용 방법
///  - 붙이지 않는다. CFormationReader.GetSlotCompanion(0)처럼 바로 부른다.
/// </summary>
public static class CFormationReader
{
    #region 상수
    public const string DefaultGunText = "기본 총기";
    #endregion

    #region 슬롯, 동료, 총기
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
    #endregion

    #region 그림
    // 동료의 얼굴 그림. HUD 얼굴이 없는 동료는 카드 그림
    public static Sprite GetFace(CCompanionData companion)
    {
        return companion.hudIcon != null ? companion.hudIcon : companion.icon;
    }

    // 동료의 큰 그림. 전신 그림이 없는 동료는 반신 그림
    public static Sprite GetFullPicture(CCompanionData companion)
    {
        return companion.fullIllust != null ? companion.fullIllust : companion.illust;
    }

    // id로 찾은 동료의 얼굴 그림. 빈 칸이면 null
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

        return GetFace(data);
    }
    #endregion
}
