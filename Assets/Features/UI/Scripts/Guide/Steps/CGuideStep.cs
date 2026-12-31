using System;
using System.Threading;
using Cysharp.Threading.Tasks;

/// <summary>
/// 안내가 차례로 보여 주거나 하는 일 하나
/// 사용 방법
///  - 상속해서 PlayAsync를 만든다. CGuidePlayer가 위에서부터 하나씩 부른다.
/// </summary>
[Serializable]
public abstract class CGuideStep : CGuidePart
{
    /// <summary>
    /// 이 단계를 한다. 끝나면 다음 단계로 넘어간다.
    /// </summary>
    /// <param name="context">이 안내의 진행 상태와 화면</param>
    /// <param name="token">전투가 끝나거나 건너뛸 때 취소된다</param>
    public abstract UniTask PlayAsync(CGuideContext context, CancellationToken token);

    /// <summary>
    /// 안내를 건너뛰었을 때 이 단계 대신 할 일. 없으면 비워 둔다.
    /// </summary>
    public virtual void ApplySkipped(CGuideContext context)
    {
    }
}
