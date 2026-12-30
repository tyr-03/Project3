using System;
using System.Threading;
using Cysharp.Threading.Tasks;

/// <summary>
/// 전투를 끝내고 캠프로 돌아간다. 안내를 건너뛰어도 돌아간다.
/// </summary>
[Serializable]
public class CGuideReturnToCampStep : CGuideStep
{
    public override string MenuName => "캠프로 돌아가기";

    public override UniTask PlayAsync(CGuideContext context, CancellationToken token)
    {
        context.Scene.ReturnToCamp();
        return UniTask.CompletedTask;
    }

    public override void ApplySkipped(CGuideContext context)
    {
        context.Scene.ReturnToCamp();
    }
}
