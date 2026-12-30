using System;
using UnityEngine;

/// <summary>
/// 기다리기 시작한 뒤 이름표가 붙은 버튼을 눌렀는지
/// </summary>
[Serializable]
public class CGuideTargetPressedCondition : CGuideCondition
{
    #region 인스펙터
    [SerializeField] private CGuideTargetData _target;
    #endregion

    public override string MenuName => "대상을 누름";

    public override bool IsMet(CGuideContext context)
    {
        return CGuideTargetList.WasPressedAfter(_target, context.WaitStartTime);
    }
}
