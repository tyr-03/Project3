using System;
using UnityEngine;

/// <summary>
/// 그 층을 깼는지, 아직 못 깼는지
/// </summary>
[Serializable]
public class CGuideClearedCondition : CGuideCondition
{
    #region 인스펙터
    [SerializeField] private int _floor;
    [Tooltip("켜면 깼을 때, 끄면 아직 못 깼을 때")]
    [SerializeField] private bool _isCleared = true;
    #endregion

    public override string MenuName => "깬 층";

    public override bool IsMet(CGuideContext context)
    {
        CStageProgressManager progress = CStageProgressManager.Instance;
        return progress != null && progress.IsFloorCleared(_floor) == _isCleared;
    }
}
