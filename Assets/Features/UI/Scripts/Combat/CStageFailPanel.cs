using System;
using UnityEngine;

#region 상세 설명
/*
- 내용: 제목 "패배"와 이번 전투에서 획득한 복제 물질, 복제 코어
- 창을 띄울지는 전투 쪽 CCombatManager가 정한다. (자동 진행 + 즉시면 창 없이 바로 이전 스테이지로 간다)
  창이 필요할 때 OnDefeatConfirmRequested(층, 물질, 코어, 대기 초)를 보내고, CCombatUIBinder가 받아 ShowDefeat를 부른다.
  대기 초가 0이면(자동 진행 꺼짐) 카운트다운 없이 고를 때까지 기다리고, 아니면 시간이 끝날 때 이전 스테이지로.
- 이전 층이 없으면(첫 층) "다시 도전"만 보여 주고, 시간이 끝나도 다시 도전한다.
- 뒤로가기는 "다시 도전"으로 처리한다. 전투 키 막기·일시정지 처리는 부모 CCombatResultPanel이 맡는다.
*/
#endregion
/// <summary>
/// 패배했을 때 "다시 도전 / 이전 층"을 고르는 창. 승리 창과 같은 공용 확인 창(CConfirmDialog)을 쓴다.
/// 사용 방법
///  - StageClearUI 프리팹에 있다. CCombatUIBinder가 전투 쪽의 확인 요청을 받아 ShowDefeat(복제 물질, 복제 코어, 이전 층이 있는지, 대기 초)를 부른다.
///  - 결과는 OnRetryRequested(지금 층 다시) / OnPreviousRequested(이전 층으로)로 알린다. 몇 층으로 갈지는 받는 쪽이 정한다.
/// </summary>
public class CStageFailPanel : CCombatResultPanel
{
    #region 상수
    private const string DefeatTitle = "패배";
    private const string PreviousText = "이전 층으로";
    private const string RetryText = "다시 도전";
    #endregion

    #region 이벤트
    public event Action OnRetryRequested;
    public event Action OnPreviousRequested;
    #endregion

    /// <summary>
    /// 패배 확인 창을 연다.
    /// </summary>
    /// <param name="matter">이번 전투에서 획득한 복제 물질</param>
    /// <param name="core">이번 전투에서 획득한 복제 코어</param>
    /// <param name="hasPreviousFloor">이전 층이 있는지</param>
    /// <param name="delaySeconds">카운트다운 초. 0이면 카운트다운 없이 기다림</param>
    public void ShowDefeat(int matter, int core, bool hasPreviousFloor, int delaySeconds)
    {
        SetRewards(matter, core);

        // 확인 = 이전 층, 취소 = 다시 도전 (시간이 끝나면 이전 층으로)
        Dialog.SetStyle(DefeatTitle, EConfirmTone.Danger);
        OpenDialog(hasPreviousFloor ? PreviousText : null, RetryText, OnPreviousSelected, OnRetrySelected, delaySeconds);
    }

    // 이전 층을 골랐거나 시간이 끝났을 때
    private void OnPreviousSelected()
    {
        OnPreviousRequested?.Invoke();
    }

    // 다시 도전을 골랐을 때 (뒤로가기 포함)
    private void OnRetrySelected()
    {
        OnRetryRequested?.Invoke();
    }

    // 인스펙터 ⋮ 메뉴에서 전투 없이 바로 실행 (에디터 전용)
    // 플레이 중에만 동작한다. 편집 중에 열면 창이 켜진 채로 씬에 저장된다.
    // 창 모양 확인용이라, 버튼을 눌러도 전투가 패배 상태가 아니면 전투 쪽은 아무 일도 하지 않는다.
#if UNITY_EDITOR
    [ContextMenu("패배 테스트")]
    private void TestDefeat()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("[StageFailPanel] 패배 테스트는 플레이 중에만 쓸 수 있습니다.", this);
            return;
        }

        ShowDefeat(120, 0, true, CCombatSettings.AutoAdvanceDelay);
    }
#endif
}
