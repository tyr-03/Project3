using System;
using UnityEngine;

/// <summary>
/// 그 기능이 해금됐는지
/// </summary>
[Serializable]
public class CGuideUnlockCondition : CGuideCondition
{
    #region 인스펙터
    [Tooltip("스테이지 데이터의 UnlockFeatureId")]
    [SerializeField] private string _featureId;
    [Tooltip("켜면 방금 전투에서 처음 해금됐을 때만 맞다")]
    [SerializeField] private bool _isJustUnlocked;
    #endregion

    public override string MenuName => "해금됨";

    public override bool IsMet(CGuideContext context)
    {
        if (_isJustUnlocked)
        {
            return context.Scene.NewUnlockId == _featureId;
        }

        CStageProgressManager progress = CStageProgressManager.Instance;
        return progress != null && progress.IsFeatureUnlocked(_featureId);
    }
}
