/// <summary>
/// UI에서 쓰는 색의 이름. 실제 색 값은 CUIColors에 있다.
/// </summary>
// 주의: 값 순서가 프리팹에 정수로 저장됨. 새 색은 맨 아래에 추가하고 순서를 바꾸지 않는다
public enum EUIColor
{
    Body,           // 창과 칸의 몸통
    IconCell,       // 아이콘과 키 그림이 들어가는 칸
    Button,         // 고르지 않은 버튼
    ButtonOutline,  // 고르지 않은 버튼의 테두리
    Text,           // 기본 글자
    SubText,        // 보조 글자
    Focused,        // 지금 조작 중인 항목
    Selected,       // 골라 두었지만 지금 조작 중은 아닌 항목
    AccentLine,     // 강조하는 얇은 선
    Hp,             // 체력
    Shield,         // 보호막
    Progress,       // 스테이지 진행도
    Increase,       // 비교에서 오르는 값
    Decrease,       // 비교에서 내리는 값
    Highlight,      // 방금 바뀐 값
    TitleBand       // 창의 제목 줄, 누를 수 있는 실행 버튼의 몸통
}
