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
