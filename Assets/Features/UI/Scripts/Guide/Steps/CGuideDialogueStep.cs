using System;
using System.Threading;
using UnityEngine;
using Cysharp.Threading.Tasks;

/// <summary>
/// 대사창을 띄우고 끝까지 넘기기를 기다린다. 전투에서는 게임이 멈춘다.
/// </summary>
[Serializable]
public class CGuideDialogueStep : CGuideStep
{
    #region 인스펙터
    [SerializeField] private CDialogueData _dialogue;
    #endregion

    public override string MenuName => "대사창";

    public override async UniTask PlayAsync(CGuideContext context, CancellationToken token)
    {
        if (_dialogue == null || _dialogue.Lines.Count == 0)
        {
            Debug.LogWarning("[GuideDialogueStep] 대사가 없어 건너뜁니다: " + context.Guide.name, context.Guide);
            return;
        }

        await context.TakeScreenAsync(0f, token);

        try
        {
            await context.Views.Dialogue.PlayAsync(_dialogue, context, token);
        }
        finally
        {
            context.Views.Dialogue.Close();
            context.ReleaseScreen();
        }
    }
}
