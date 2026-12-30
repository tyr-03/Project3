using System;
using System.Threading;
using UnityEngine;
using Cysharp.Threading.Tasks;

/// <summary>
/// 가운데 가이드 창을 띄우고 확인을 기다린다. 전투에서는 게임이 멈춘다. 본 가이드는 설정에서 다시 볼 수 있다.
/// </summary>
[Serializable]
public class CGuideTopicStep : CGuideStep
{
    #region 인스펙터
    [SerializeField] private CGuideTopicData _topic;
    #endregion

    public override string MenuName => "가이드 창";

    public override async UniTask PlayAsync(CGuideContext context, CancellationToken token)
    {
        if (_topic == null)
        {
            Debug.LogWarning("[GuideTopicStep] 가이드가 없어 건너뜁니다: " + context.Guide.name, context.Guide);
            return;
        }

        await context.TakeScreenAsync(0f, token);

        try
        {
            CGuideRecord.MarkTopicSeen(_topic.Id);
            await context.Views.Popup.PlayAsync(_topic, context, token);
        }
        finally
        {
            context.Views.Popup.Close();
            context.ReleaseScreen();
        }
    }

    // 건너뛰어도 설정에서는 다시 볼 수 있게
    public override void ApplySkipped(CGuideContext context)
    {
        if (_topic != null)
        {
            CGuideRecord.MarkTopicSeen(_topic.Id);
        }
    }
}
