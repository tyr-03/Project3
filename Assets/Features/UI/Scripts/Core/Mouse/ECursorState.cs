/// <summary>
/// 마우스 커서의 모습 (CCursorView가 상태에 맞는 이미지로 바꿈)
/// </summary>
public enum ECursorState
{
    Default,    // 기본
    Hover,      // 누를 수 있는 대상 위
    Pressed,    // 누를 수 있는 대상을 누르는 중
    Drag        // 카드나 슬롯을 끄는 중
}
