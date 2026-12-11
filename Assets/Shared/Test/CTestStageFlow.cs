using UnityEngine;

#region 상세 설명
/*
- 층 데이터는 CCombatManager의 스테이지 목록(GetStageByFloor)을 그대로 쓴다. 이 스크립트에 따로 목록을 두지 않는다.
- 다음 스테이지: 한 층 위. 다음 층 데이터가 없으면 같은 층을 다시 시작한다.
- 반복·다시 도전: 같은 층.
- 이전 스테이지: 한 층 아래. 지하 0·1층에서는 더 내려가지 않는다.
- 자동 진행 판단·반복 모드를 스테이지 진행 담당이 맡으면 이 스크립트는 지운다. (CCombatUIBinder의 TODO 참고)
*/
#endregion
/// <summary>
/// [임시 테스트용] 전투 UI의 스테이지 요청(CCombatUIBinder)을 받아 CCombatManager로 실제 스테이지를 시작한다.
/// 사용 방법
///  - 테스트 씬에만 둔다. Binder와 Combat Manager를 연결한다.
/// </summary>
public class CTestStageFlow : MonoBehaviour
{
    #region 상수
    private const int LowestFloorToGoBack = 1;  // 이 층 이하에서는 이전 스테이지로 내려가지 않음 (지하 0·1층)
    #endregion

    #region 인스펙터
    [SerializeField] private CCombatUIBinder _binder;
    [SerializeField] private CCombatManager _combatManager;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_binder == null || _combatManager == null)
        {
            Debug.LogError("[TestStageFlow] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion
    }

    private void OnEnable()
    {
        _binder.OnNextStageRequested += StartNext;
        _binder.OnRepeatStageRequested += StartSame;
        _binder.OnRetryStageRequested += StartSame;
        _binder.OnPreviousStageRequested += StartPrevious;
    }

    private void OnDisable()
    {
        _binder.OnNextStageRequested -= StartNext;
        _binder.OnRepeatStageRequested -= StartSame;
        _binder.OnRetryStageRequested -= StartSame;
        _binder.OnPreviousStageRequested -= StartPrevious;
    }
    #endregion

    private void StartNext(CStageDataSO current)
    {
        StartFloor(current, current.FloorIndex + 1);
    }

    private void StartSame(CStageDataSO current)
    {
        StartFloor(current, current.FloorIndex);
    }

    private void StartPrevious(CStageDataSO current)
    {
        int floor = current.FloorIndex;

        // 지하 0·1층이면 그대로, 아니면 한 층 아래
        if (floor > LowestFloorToGoBack)
        {
            floor--;
        }

        StartFloor(current, floor);
    }

    // floor 층을 시작. 데이터가 없으면 지금 스테이지를 다시 시작
    private void StartFloor(CStageDataSO current, int floor)
    {
        if (current == null)
        {
            Debug.LogWarning("[TestStageFlow] 끝난 스테이지 정보가 없어 시작하지 않습니다.", this);
            return;
        }

        CStageDataSO stage = _combatManager.GetStageByFloor(floor);

        if (stage == null)
        {
            Debug.Log($"[TestStageFlow] B{floor}F 데이터가 없어 B{current.FloorIndex}F를 다시 시작합니다.");
            stage = current;
        }

        Debug.Log($"[TestStageFlow] B{stage.FloorIndex}F 시작");
        _combatManager.StartStage(stage);
    }
}
