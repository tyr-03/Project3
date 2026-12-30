using System;
using UnityEngine;

/// <summary>
/// 이름표가 붙은 버튼이나 화면이 지금 보이는지
/// </summary>
[Serializable]
public class CGuideTargetVisibleCondition : CGuideCondition
{
    #region 인스펙터
    [SerializeField] private CGuideTargetData _target;
    [Tooltip("켜면 보일 때, 끄면 보이지 않을 때")]
    [SerializeField] private bool _isVisible = true;
    #endregion

    public override string MenuName => "대상이 보임";

    public override bool IsMet(CGuideContext context)
    {
        return CGuideTargetList.IsVisible(_target) == _isVisible;
    }
}
