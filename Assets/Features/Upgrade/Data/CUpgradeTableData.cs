using UnityEngine;

    // 레벨업 비용 / 성급별 레벨 상한 / 성급 필요 조각 수 (CM-01)
    // 수치는 전부 임시값이며 밸런싱 시 SO 수정만으로 조정한다.
[CreateAssetMenu(menuName = "GameData/UpgradeTable", fileName = "UpgradeTable_")]
public class CUpgradeTableData : ScriptableObject, IDataId
{
    #region 상수
    public const int MaxStar = 5;
    #endregion

    #region 인스펙터
    [SerializeField] private string _tableId;

    [Tooltip("인덱스 0 = ★1 상한, 4 = ★5 상한")]
    public int[] levelCapByStar = { 10, 20, 30, 40, 50 };

    [Header("레벨업 골드 비용 = base x growth^(level-1)")]
    public int baseLevelUpCost = 100;
    public float levelUpCostGrowth = 1.15f;

    [Tooltip("인덱스 0 = ★1→★2, 1 = ★2→★3 ... 길이 4")]
    public int[] starUpPieceCosts = { 5, 10, 20, 40 };

    [Header("공격력 성장 = baseStat.attack x (1 + statGrowthPerLevel x (level-1)) x 성급 배율")]
    [Tooltip("레벨당 공격력 증가율 (0.05 = 레벨당 +5%)")]
    public float statGrowthPerLevel = 0.05f;

    [Tooltip("인덱스 0 = ★1 배율, 4 = ★5 배율")]
    public float[] starStatMultipliers = { 1f, 1.1f, 1.25f, 1.45f, 1.7f };
    #endregion

    #region 프로퍼티
    public string Id => _tableId;
    #endregion

    #region 커스텀 (public)
    public int GetLevelCap(int star)
    {
        int i = Mathf.Clamp(star, 1, MaxStar) - 1;

        return levelCapByStar[i];
    }

    public int GetLevelUpCost(int currentLevel)
    {
        float cost = baseLevelUpCost * Mathf.Pow(levelUpCostGrowth, Mathf.Max(0, currentLevel - 1));

        return Mathf.CeilToInt(cost);
    }

    // 현재 성급에서 다음 성급으로 올리는 데 필요한 조각 수. 최대 성급이면 -1
    public int GetStarUpCost(int currentStar)
    {
        if (currentStar >= MaxStar)
        {
            return -1;
        }

        return starUpPieceCosts[currentStar - 1];
    }

    /// <summary>
    /// 레벨에 따른 공격력 배율. 레벨 1 = 1.0
    /// </summary>
    public float GetLevelMultiplier(int level)
    {
        return 1f + statGrowthPerLevel * Mathf.Max(0, level - 1);
    }

    /// <summary>
    /// 성급에 따른 공격력 배율. 배열이 비어 있거나 짧으면 1.0
    /// </summary>
    public float GetStarMultiplier(int star)
    {
        int i = Mathf.Clamp(star, 1, MaxStar) - 1;

        if (starStatMultipliers == null || i >= starStatMultipliers.Length)
        {
            return 1f;
        }

        return starStatMultipliers[i];
    }
    #endregion

}