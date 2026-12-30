using System;
using UnityEngine;

/// <summary>
/// 동료를 보유했는지, 편성했는지
/// </summary>
[Serializable]
public class CGuideCompanionCondition : CGuideCondition
{
    private enum ECompanionCheck
    {
        [InspectorName("보유")]
        Owned,
        [InspectorName("편성")]
        Equipped
    }

    #region 인스펙터
    [SerializeField] private ECompanionCheck _check;
    [Tooltip("켜면 한 명이라도 있을 때, 끄면 한 명도 없을 때")]
    [SerializeField] private bool _hasAny = true;
    #endregion

    public override string MenuName => "동료";

    public override bool IsMet(CGuideContext context)
    {
        CPartyManager party = CPartyManager.Instance;

        if (party == null)
        {
            return false;
        }

        bool hasAny = _check == ECompanionCheck.Owned ? party.Inventory.owned.Count > 0 : HasEquipped(party);
        return hasAny == _hasAny;
    }

    private bool HasEquipped(CPartyManager party)
    {
        for (int i = 0; i < party.Party.slotIds.Length; i++)
        {
            if (!string.IsNullOrEmpty(party.Party.slotIds[i]))
            {
                return true;
            }
        }

        return false;
    }
}
