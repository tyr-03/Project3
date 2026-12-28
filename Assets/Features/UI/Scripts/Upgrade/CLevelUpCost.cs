#region 상세 설명
/*
레벨마다 비용이 달라서, 여러 레벨을 한 번에 올릴 때는 레벨마다 비용을 읽어 더한다.
비용은 팀원 데이터에 있다. 동료와 총기는 CUpgradeTableData, 알파 능력치는 CStatUpgradeData
강화 화면(강화 뒤 레벨과 비용)과 레벨업 창(고를 수 있는 범위와 비용)이 같은 계산을 쓴다.
강화할 수 있는지는 팀원 서비스가 판정하고, 여기서는 보여 줄 값만 구한다.
*/
#endregion
/// <summary>
/// 가진 복제 물질로 몇 레벨까지 올릴 수 있는지와 그 비용을 구한다.
/// 사용 방법
///  - CLevelUpCost.GetMaxCount(대상), CLevelUpCost.GetTotal(대상, 올릴 레벨 수)처럼 부른다. static이라 붙이지 않는다.
/// </summary>
public static class CLevelUpCost
{
    /// <summary>
    /// 지금 올릴 수 있는 레벨 수. 한 레벨도 올릴 수 없으면 0
    /// </summary>
    public static int GetMaxCount(CUpgradeEntry entry)
    {
        if (entry.isAtLevelCap || (entry.upgradeTable == null && entry.statUpgrade == null))
        {
            return 0;
        }

        int count = 0;

        while (entry.level + count < entry.levelCap && GetTotal(entry, count + 1) <= entry.ownedMaterial)
        {
            count++;
        }

        return count;
    }

    /// <summary>
    /// count레벨을 올리는 데 필요한 복제 물질
    /// </summary>
    public static int GetTotal(CUpgradeEntry entry, int count)
    {
        int total = 0;

        for (int i = 0; i < count; i++)
        {
            total += GetCost(entry, entry.level + i);
        }

        return total;
    }

    // 그 레벨에서 다음 레벨로 올리는 비용
    private static int GetCost(CUpgradeEntry entry, int level)
    {
        return entry.statUpgrade != null ? entry.statUpgrade.GetCost(level) : entry.upgradeTable.GetLevelUpCost(level);
    }
}
