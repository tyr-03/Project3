using System;
using System.Threading;
using UnityEngine;
using Cysharp.Threading.Tasks;

/// <summary>
/// 아무것도 띄우지 않고 조건이 맞을 때까지 기다린다. 게임은 그대로 진행된다.
/// </summary>
[Serializable]
public class CGuideWaitStep : CGuideStep
{
    #region 인스펙터
    [SerializeField] private CGuideConditionList _conditions = new CGuideConditionList();
    #endregion

    public override string MenuName => "기다리기";

    public override async UniTask PlayAsync(CGuideContext context, CancellationToken token)
    {
        while (!_conditions.IsMet(context))
        {
            await UniTask.Yield(PlayerLoopTiming.Update, token);
        }
    }
}
