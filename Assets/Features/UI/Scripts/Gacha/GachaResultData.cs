using UnityEngine;

/// <summary>
/// 소환 결과 한 장의 표시용 값. 가챠 매니저의 결과 알림을 받아 화면이 만든다.
/// 사용 방법
///  - CGachaScreen이 만들어 CGachaResultPanel에 목록으로 넘기고, CGachaCard가 그린다.
/// </summary>
public class GachaResultData
{
    public Sprite portrait;     // 카드 그림 (동료·총기 모두 목록 카드와 같은 그림)
    public string displayName;
    public Grade grade;
    public bool isNew;          // 처음 얻었으면 true, 중복이면 false
    public int pieces;          // 중복일 때 받은 강화 조각 수
}
