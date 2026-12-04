using System;

/// <summary>
/// 플레이어의 스탯 하나의 강화 단계 (저장 대상)
/// 골드 차감은 재화/저장 파트(준규)에서 하므로, 여기서는 판정과 단계 변경만 한다.
/// </summary>
[Serializable]
public class StatUpgradeState
{
    #region 필드
    public StatType statType;
    public int step;
    #endregion

    #region 생성자
    public StatUpgradeState(StatType statType)
    {
        this.statType = statType;
        step = 0;
    }
    #endregion

    #region 커스텀 (public)
    public int GetCost(CStatUpgradeData data) => data.GetCost(step);

    public float GetCurrentValue(CStatUpgradeData data) => data.GetValue(step);

    public bool CanUpgrade(CStatUpgradeData data, int gold)
    {
        return !data.IsMaxStep(step) && gold >= data.GetCost(step);
    }

    public void ApplyUpgrade(CStatUpgradeData data)
    {
        if (!data.IsMaxStep(step))
        {
            step++;
        }
    }
    #endregion
}