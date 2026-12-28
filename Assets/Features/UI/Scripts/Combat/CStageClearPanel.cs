using System;
using UnityEngine;

#region 상세 설명
/*
- 승리 후 어떻게 할지(자동 진행 꺼짐·즉시·반복 모드)는 전투 쪽 CCombatManager가 정한다.
  확인 창이 필요할 때만 OnVictoryConfirmRequested(대기 초)를 보내고, CCombatUIBinder가 받아 ShowVictory(전투 결과, 다음 층이 있는지, 대기 초)를 부른다.
- 내용: 제목 "승리"와 이번 전투에서 획득한 복제 물질, 복제 코어
- 확인 또는 시간 끝 → 다음 스테이지(OnNextRequested), 취소(뒤로가기) → 현재 스테이지 반복(OnRepeatRequested)
- 다음 층이 없으면(마지막 층) "현재 층 반복"만 보여 주고, 시간이 끝나도 반복한다.
- 반복 모드 여부도 전투 쪽이 갖는다. (CCombatManager.IsRepeating / OnRepeatModeChanged)
- 확인 창의 전투 키 막기·일시정지 처리는 부모 CCombatResultPanel이 맡는다.
*/
#endregion
/// <summary>
/// 승리했을 때 "현재 층 반복 / 다음 층"을 묻는 확인 창
/// 사용 방법
///  - StageClearUI 프리팹에 있다. CCombatUIBinder가 전투 쪽의 확인 요청을 받아 ShowVictory(전투 결과, 다음 층이 있는지, 대기 초)를 부른다.
///  - 결과는 OnNextRequested / OnRepeatRequested로 알린다.
/// </summary>
public class CStageClearPanel : CCombatResultPanel
{
    #region 상수
    private const string VictoryTitle = "승리";
    private const string NextText = "다음 층으로";
    private const string RepeatText = "현재 층 반복";
    #endregion

    #region 이벤트
    public event Action OnNextRequested;
    public event Action OnRepeatRequested;
    #endregion

    /// <summary>
    /// 승리 확인 창을 연다. 시간이 끝나면 다음 스테이지로 간다. (다음 층이 없으면 현재 층 반복)
    /// </summary>
    /// <param name="result">전투 쪽이 보낸 결과 (획득한 복제 물질과 복제 코어가 들어 있음)</param>
    /// <param name="hasNextFloor">다음 층이 있는지</param>
    /// <param name="delaySeconds">카운트다운 초 (전투 설정의 대기 시간)</param>
    public void ShowVictory(StageResultData result, bool hasNextFloor, int delaySeconds)
    {
        SetRewards(result.EarnedGold, result.ClearCoreReward);
        Dialog.SetStyle(VictoryTitle, EConfirmTone.Info);
        OpenDialog(hasNextFloor ? NextText : null, RepeatText, OnNextConfirmed, OnRepeatSelected, delaySeconds);
    }

    // 다음 스테이지를 골랐거나 시간이 끝났을 때
    private void OnNextConfirmed()
    {
        OnNextRequested?.Invoke();
    }

    // 현재 스테이지 반복을 골랐을 때 (전투 쪽이 반복 모드를 켠다)
    private void OnRepeatSelected()
    {
        OnRepeatRequested?.Invoke();
    }

    // 에디터 전용 (빌드에서 제외)
#if UNITY_EDITOR
    // 인스펙터 ⋮ 메뉴에서 전투 없이 바로 실행
    // 플레이 중에만 동작한다. 편집 중에 열면 창이 켜진 채로 씬에 저장된다.
    // 창 모양 확인용이라, 버튼을 눌러도 전투가 승리 상태가 아니면 전투 쪽은 아무 일도 하지 않는다.
    [ContextMenu("승리 테스트")]
    private void TestVictory()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("[StageClearPanel] 승리 테스트는 플레이 중에만 쓸 수 있습니다.", this);
            return;
        }

        // 창 모양만 보려는 가짜 결과. 실제 전투에서는 CCombatUIBinder가 전투 결과를 넘긴다
        StageResultData testResult = new StageResultData { EarnedGold = 1240, ClearCoreReward = 12 };
        ShowVictory(testResult, true, CCombatSettings.AutoAdvanceDelay);
    }
#endif
}
