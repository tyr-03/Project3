/// <summary>
/// 안내에 붙이는 조각(조건, 단계)의 공통 부모
/// 사용 방법
///  - 직접 상속하지 않고 CGuideCondition이나 CGuideStep을 상속한다. 인스펙터의 추가 목록에는 MenuName이 보인다.
/// </summary>
[System.Serializable]
public abstract class CGuidePart
{
    public abstract string MenuName { get; }
}
