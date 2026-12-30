using System;
using System.Threading;
using Cysharp.Threading.Tasks;

#region 상세 설명
/*
[새 단계를 만드는 법]
1. 이 폴더에 CGuideStep을 상속한 클래스를 만들고 [Serializable]을 붙인다.
2. MenuName에 추가 목록에 보일 이름을 적고, PlayAsync에서 할 일을 한다. 함수가 끝나면 다음 단계로 넘어간다.
3. 화면에 무언가를 띄우면 context.TakeScreenAsync로 차례를 받고, 끝나면 ReleaseScreen으로 돌려준다.
   도중에 취소돼도 정리되도록 try / finally로 감싼다.

- 에셋 하나를 여러 번 쓰므로 진행 중에 바뀌는 값은 단계에 저장하지 않는다.
- 안내를 건너뛰면 남은 단계의 ApplySkipped가 불린다. 꼭 일어나야 하는 일이 있을 때만 만든다.
- 클래스 이름을 바꾸면 이미 저장된 에셋의 단계가 끊긴다.
*/
#endregion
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
