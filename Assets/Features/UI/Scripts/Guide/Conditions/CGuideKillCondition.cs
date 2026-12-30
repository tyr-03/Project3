using System;
using UnityEngine;

/// <summary>
/// 이번 전투에서 처치한 적이 정한 수 이상인지
/// </summary>
[Serializable]
public class CGuideKillCondition : CGuideCondition
{
    #region 인스펙터
    [SerializeField] private int _count = 1;
    #endregion

    public override string MenuName => "처치 수";

    public override bool IsMet(CGuideContext context)
    {
        return context.Scene.KillCount >= _count;
    }
}
