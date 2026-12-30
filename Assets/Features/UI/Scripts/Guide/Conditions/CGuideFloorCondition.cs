using System;
using UnityEngine;

/// <summary>
/// 지금 전투 중인 층이 정한 범위 안인지. 캠프에서는 맞지 않는다.
/// </summary>
[Serializable]
public class CGuideFloorCondition : CGuideCondition
{
    #region 인스펙터
    [SerializeField] private int _minFloor;
    [SerializeField] private int _maxFloor;
    #endregion

    public override string MenuName => "층";

    public override bool IsMet(CGuideContext context)
    {
        int floor = context.Scene.FloorIndex;
        return context.Scene.Combat != null && floor >= _minFloor && floor <= _maxFloor;
    }
}
