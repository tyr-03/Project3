/// <summary>
/// 공용 확인 창(CConfirmDialog)의 색조. 머리 띠, 확인 버튼, 강조 글자 색이 함께 바뀐다.
/// </summary>
public enum EConfirmTone
{
    Info,       // 안내 (하늘색): 편성, 소환, 장착 변경 등 일반 확인
    Caution,    // 주의 (주황색): 전체 해제, 초기화처럼 되돌리기 번거로운 일
    Danger      // 위험 (붉은색): 게임 종료, 패배
}
