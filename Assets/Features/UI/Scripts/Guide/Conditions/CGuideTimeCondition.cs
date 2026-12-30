using System;
using UnityEngine;

/// <summary>
/// 기다리기 시작한 뒤 정한 시간이 지났는지. 배속의 영향을 받지 않고, 일시정지 중에는 세지 않는다.
/// </summary>
[Serializable]
public class CGuideTimeCondition : CGuideCondition
{
    #region 인스펙터
    [SerializeField] private float _seconds = 1f;
    #endregion

    public override string MenuName => "시간";

    public override bool IsMet(CGuideContext context)
    {
        return context.WaitSeconds >= _seconds;
    }
}
