using System;

/// <summary>
/// 안내를 시작하거나 다음 단계로 넘어갈 조건 하나
/// 사용 방법
///  - 상속해서 IsMet을 만든다. 여러 조건을 모두 볼지 하나만 볼지는 CGuideConditionList가 정한다.
/// </summary>
[Serializable]
public abstract class CGuideCondition : CGuidePart
{
    /// <summary>
    /// 지금 조건이 맞는지. 매 프레임 불린다.
    /// </summary>
    public abstract bool IsMet(CGuideContext context);
}
