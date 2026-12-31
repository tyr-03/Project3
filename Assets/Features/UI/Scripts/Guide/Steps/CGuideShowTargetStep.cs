using System;
using System.Threading;
using UnityEngine;
using Cysharp.Threading.Tasks;

/// <summary>
/// 이름표가 붙은 버튼을 감추거나 다시 보인다.
/// </summary>
[Serializable]
public class CGuideShowTargetStep : CGuideStep
{
    #region 인스펙터
    [SerializeField] private CGuideTargetData[] _targets;
    [Tooltip("켜면 보이고, 끄면 감춘다")]
    [SerializeField] private bool _isVisible;
    #endregion

    public override string MenuName => "버튼 보이기, 감추기";

    public override UniTask PlayAsync(CGuideContext context, CancellationToken token)
    {
        for (int i = 0; i < _targets.Length; i++)
        {
            context.SetTargetVisible(_targets[i], _isVisible);
        }

        return UniTask.CompletedTask;
    }
}
