using System;
using System.Threading;
using UnityEngine;
using Cysharp.Threading.Tasks;

/// <summary>
/// 소환 화면을 배너 하나로 고정하고 다시 소환을 막는다. 안내가 끝나면 저절로 풀린다.
/// </summary>
[Serializable]
public class CGuideSummonLockStep : CGuideStep
{
    #region 인스펙터
    [Tooltip("소환 화면 배너 목록의 순서. 0은 통상")]
    [SerializeField] private int _bannerIndex = 1;
    #endregion

    public override string MenuName => "소환 배너 고정";

    public override UniTask PlayAsync(CGuideContext context, CancellationToken token)
    {
        context.LockSummon(_bannerIndex);
        return UniTask.CompletedTask;
    }
}
