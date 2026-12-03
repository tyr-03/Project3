using System.Data;
using UnityEngine;

/// <summary>
/// [EQ-04] 주인공 스탯 지표 SO
/// 스탯마다 하나씩 만들고, 복제물질(골드)로 강화 (경험치 없음, 단계마다 비용 증가)
/// </summary>
[CreateAssetMenu(menuName = "GameData/StatUpgrade", fileName = "StatUpgrade_")]
public class CStatUpgradeData : ScriptableObject, IDataId
{
	#region 인스펙터
	[SerializeField] private string _statUpgradeId;
	public StatType statType;
	public string displayName;
	public Sprite icon;

    [Header("수치 = baseValue + valuePerStep x step")]
    public float baseValue;
    public float valuePerStep;

    [Tooltip("0이면 단계 제한 없음 (스테이지 진행도 캡 여부는 미정)")]
    public int maxStep = 0;

    [Header("비용 = baseCost x costGrowth^step  (임시값)")]
    public int baseCost = 100;
    public float costGrowth = 1.15f;
    #endregion

    #region 프로퍼티
    public string Id => _statUpgradeId;
    #endregion

    #region 커스텀 (public)
    /// <summary>
    /// 해당 단계에서의 스탯 수치
    /// </summary>
    public float GetValue(int step)
    {
        return baseValue + valuePerStep * Mathf.Max(0, step);
    }

    /// <summary>
    /// 현재 단계에서 다음 단계로 올리는 데 필요한 골드
    /// </summary>
    public int GetCost(int currentStep)
    {
        float cost = baseCost * Mathf.Pow(costGrowth, Mathf.Max(0, currentStep));
        return Mathf.CeilToInt(cost);
    }

    public bool IsMaxStep(int step)
    {
        return maxStep > 0 && step >= maxStep;
    }
    #endregion
}
