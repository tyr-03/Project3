using UnityEngine;
using UnityEngine.InputSystem;

#region 상세 설명
/*
[CCampInputHandler의 역할]
전투의 CCombatInputHandler와 같은 부모(CGameplayInputHandler)를 쓰고, 캠프에서 게임 단축키(Gameplay 맵)를 C# 이벤트로 바꿔 알려 주기만 한다.
"눌렸을 때 무엇을 할까"는 구독한 화면이 정한다. 같은 키라도 화면마다 뜻이 다르다.

- Gameplay 맵은 게임 단축키 모음이다. 키 설정에서 바꾼 키가 전투와 캠프에 함께 적용된다.
  전투 → 캠프에서의 뜻
  Slot1~4   : 스킬 시전 → 편성 슬롯 고르기, 강화 탭 고르기, 레벨업 창의 최소·최대
  Auto      : AUTO 켜고 끄기 → 연구실 ⇄ 무기고, 동료 ⇄ 총기 소환 전환
  Target    : 대상 설정 창 → 정렬 목록 펼치기, 대상 설정 팝업의 다음 값
  Speed     : 배속 → 다음 탭(편성·강화 등), 소환 확률 정보
  NextFloor : 다음 층 → 스킬 편성, 스탯 비교, 강화 미리보기, 엘리베이터 출발
- NextFloor는 전투용으로 "길게 누르기(Hold)"가 걸려 있다. 캠프에서는 누르기 시작한 순간(started)을 읽어 짧게 눌러도 바로 반응한다.
  (액션 설정은 그대로 두어 전투의 길게 누르기는 바뀌지 않는다)
- 이 오브젝트가 켜져 있는 동안 액션을 켜고, 꺼지면 끈다. 캠프 씬에 두므로 씬을 나가면 함께 꺼진다.
- 창이 여러 개 겹칠 수 있으므로, 구독한 화면이 "내가 맨 위 창인가"(CBackKeyStack.IsTop)를 확인하고 처리한다.

구독하는 곳
- OnAuto      : CCampManageScreen (강화·편성 공통 화면), CGachaScreen
- OnSpeed     : CCampManageScreen, CGachaScreen, CGachaRatePopup (같은 입력으로 닫기)
- OnSlot      : CFormationPart, CUpgradePart (지금 켜진 쪽만), CLevelUpPopup, CTargetPriorityPopup
- OnTarget    : CUpgradeListPanel (정렬 목록), CTargetPriorityPopup
- OnNextFloor : CFormationPart, CUpgradePart, CElevatorScreen
*/
#endregion
/// <summary>
/// 캠프 씬에서 게임 단축키(Gameplay 맵)를 C# 이벤트로 알리는 용도
/// 사용 방법
///  - 캠프 씬의 오브젝트에 붙이고 액션 참조를 연결한다.
///  - 어디서든 CCampInputHandler.Instance로 접근해 OnSlot(번호) / OnAuto / OnTarget / OnSpeed / OnNextFloor를 구독한다.
/// </summary>
// 구독하는 UI가 OnEnable에서 바로 Instance를 찾을 수 있게 먼저 깨어난다
[DefaultExecutionOrder(-100)]
public class CCampInputHandler : CGameplayInputHandler
{
    #region 싱글톤
    // 값은 Awake에서 넣고, 파괴될 때 OnDestroy에서 비운다.
    public static CCampInputHandler Instance { get; private set; }
    #endregion

    #region 이벤트 함수
    protected override void Awake()
    {
        // 싱글톤
        if (Instance != null && Instance != this)
        {
            enabled = false;
            Destroy(gameObject);
            return;
        }

        Instance = this;
        base.Awake();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
    #endregion

    // started: 누르기 시작한 순간 (길게 누르기를 기다리지 않음)
    protected override void BindNextFloor(InputAction action, bool isBind)
    {
        if (isBind)
        {
            action.started += HandleNextFloorStarted;
        }
        else
        {
            action.started -= HandleNextFloorStarted;
        }
    }

    private void HandleNextFloorStarted(InputAction.CallbackContext context)
    {
        RaiseNextFloor();
    }
}
