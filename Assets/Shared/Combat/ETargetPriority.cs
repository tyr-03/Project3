#region 상세 설명
/*
- 고르는 곳: 전투의 대상 설정 창(CTargetPriorityPanel), 캠프 편성 화면의 대상 설정 팝업(CTargetPriorityPopup)
- 쓰는 곳: 동료 대상 고르기(CCompanionTargetSelector), 편성 저장(CPartyManager, CPartySaveData)
*/
#endregion
/// <summary>
/// 대상 우선순위. 플레이어와 동료가 어떤 적을 먼저 노릴지 (CTargetPriorityPanel에서 고름)
/// </summary>
public enum ETargetPriority
{
    Close,   // 가까운 적
    Far,     // 먼 적
    Strong,  // 강한 적 (체력이 많은 적)
    Weak     // 약한 적 (체력이 적은 적)
}
