using System;
using System.Threading;
using UnityEngine;
using Cysharp.Threading.Tasks;

#region 상세 설명
/*
- 감춘 버튼은 자리는 그대로 두고 보이지 않으며 누를 수 없다. 버튼을 누를 수 없으면 같은 일을 하는 키도 듣지 않는다.
- 감춘 채로 안내가 끝나거나 취소되면 모두 다시 보인다. 그래서 다시 보이는 단계를 빠뜨려도 버튼이 사라진 채 남지 않는다.
*/
#endregion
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
