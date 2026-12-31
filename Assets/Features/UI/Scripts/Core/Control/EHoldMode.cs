/// <summary>
/// 길게 누르는 버튼(CHoldButton)의 동작 방식. 인스펙터의 Mode에서 고른다.
/// </summary>
public enum EHoldMode
{
    Confirm,    // 끝까지 누르면 한 번 실행 (다음 층 도전, 캠프 복귀처럼 되돌리기 어려운 동작)
    Repeat      // 누르는 동안 계속 반복 실행 (강화 연속 누르기 등)
}
