using System;
using UnityEngine;

// 플레이어가 보유한 동료/장비 1개의 강화 상태 (저장 대상, CM-01)
// 재화 차감은 재화/저장 파트(준규)가 하므로, 여기서는 판정과 상태 변경만 한다.
[Serializable]
public class UpgradeState
{
    #region 내부 변수
    public string id;
    public int level = 1;
    public int star = 1;
    #endregion

    #region 프로퍼티
    public UpgradeState(string id, int startStar) 
    { 
        this.id = id;
        level = 1;
        star = Mathf.Clamp(startStar, 1, CUpgradeTableData.MaxStar);
    }

    public int LevelCap(CUpgradeTableData t) => t.GetLevelCap(star);

    public bool IsAtLevelCap(CUpgradeTableData t) => level >= LevelCap(t);

    public int LevelUpCost(CUpgradeTableData t) => t.GetLevelUpCost(level);

    public bool CanLevelUp(CUpgradeTableData t, int gold) => !IsAtLevelCap(t) && gold >= LevelUpCost(t);

    public int StarUpCost(CUpgradeTableData t) => t.GetStarUpCost(star);
    #endregion

    #region 커스텀 (public)
    public void ApplyLevelUp(CUpgradeTableData t)
    {
        if (!IsAtLevelCap(t))
        {
            level++;
        }
    }

    public bool CanStarUp(CUpgradeTableData t, int pieces)
    {
        int cost = StarUpCost(t);

        return cost > 0 && pieces >= cost;
    }

    public void ApplyStarUp()
    {
        if (star < CUpgradeTableData.MaxStar)
        {
            star++;
        }
    }
    #endregion

}
