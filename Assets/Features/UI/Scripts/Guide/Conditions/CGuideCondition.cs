using System;

#region 상세 설명
/*
[새 조건을 만드는 법]
1. 이 폴더에 CGuideCondition을 상속한 클래스를 만들고 [Serializable]을 붙인다.
2. MenuName에 추가 목록에 보일 이름을 적고, IsMet에서 맞는지 돌려준다.
다른 스크립트는 고치지 않아도 인스펙터의 추가 목록에 나온다.

- 에셋 하나를 여러 번 쓰므로 진행 중에 바뀌는 값(센 횟수, 지난 시간)은 조건에 저장하지 않고 CGuideContext에서 읽는다.
- 클래스 이름을 바꾸면 이미 저장된 에셋의 조건이 끊긴다.
*/
#endregion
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
