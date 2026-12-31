using UnityEngine;

/// <summary>
/// 전투를 끝내고 캠프로 돌아간다. 이번 전투에서 번 재화의 정산도 함께 요청한다.
/// 사용 방법
///  - CCampReturn.TryReturn(EventChannel_StageFlow)을 부른다. 일시정지 메뉴와 튜토리얼 안내가 함께 쓴다.
/// </summary>
public static class CCampReturn
{
    /// <summary>
    /// 캠프로 돌아가기 시작한다. 씬을 바꿀 수 없으면 아무것도 하지 않고 false
    /// </summary>
    /// <param name="flowEvents">전투 이탈을 알릴 이벤트 채널</param>
    public static bool TryReturn(CStageFlowEventChannelSO flowEvents)
    {
        if (CSceneManager.Instance == null)
        {
            Debug.LogWarning("[CampReturn] CSceneManager가 없어 캠프로 돌아가지 않습니다.");
            return false;
        }

        // 전투를 멈추고 이번 전투에서 번 재화를 정산하게 한다
        flowEvents.RaiseRetreatToCampRequested();

        // 멈춘 시간과 배속을 풀어야 씬 전환 페이드가 진행된다 (저장된 배속 설정은 그대로)
        CCombatTimeScale.Clear();
        CSceneManager.Instance.LoadScene(ESceneName.Camp);
        return true;
    }
}
