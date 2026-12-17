/// <summary>
/// 엘리베이터 층 목록에서 한 층의 상태. 줄 모양과 출현 적 공개 여부가 이 값으로 정해진다.
/// </summary>
public enum EElevatorFloorState
{
    Next,       // 다음에 도전할 층 (아직 클리어하지 않음)
    Top,        // 클리어한 층 중 가장 깊은 층
    Cleared     // 클리어한 층
}
