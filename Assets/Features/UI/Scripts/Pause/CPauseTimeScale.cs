using UnityEngine;

#region 상세 설명
/*
[CPauseMenu와 나눈 이유]
일시정지 메뉴는 "화면"만 맡고, 게임 시간을 멈추는 일은 이 컴포넌트가 맡는다.
멈춤은 CCombatTimeScale의 AddPause와 RemovePause로 알린다. 배속과 같은 곳에서 Time.timeScale을 정하므로, 풀면 멈추기 전 배속으로 돌아간다.
*/
#endregion
/// <summary>
/// 일시정지 메뉴가 열리고 닫힐 때 게임 시간을 멈추고 되돌린다.
/// 사용 방법
///  - CombatPauseUI 프리팹에 있고 CPauseMenu를 연결한다.
/// </summary>
public class CPauseTimeScale : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private CPauseMenu _pauseMenu;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_pauseMenu == null)
        {
            Debug.LogError("[PauseTimeScale] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion
    }

    private void OnEnable()
    {
        _pauseMenu.OnPauseChanged += HandlePauseChanged;

        // 켜지기 전에 이미 일시정지 중이었다면 바로 반영
        if (_pauseMenu.IsPaused)
        {
            HandlePauseChanged(true);
        }
    }

    private void OnDisable()
    {
        _pauseMenu.OnPauseChanged -= HandlePauseChanged;

        // 꺼질 때 멈춘 채로 두지 않게 되돌림
        CCombatTimeScale.RemovePause(this);
    }
    #endregion

    /// <summary>
    /// 일시정지 상태가 바뀌면 호출 (CPauseMenu.OnPauseChanged)
    /// </summary>
    private void HandlePauseChanged(bool isPaused)
    {
        if (isPaused)
        {
            CCombatTimeScale.AddPause(this);
        }
        else
        {
            CCombatTimeScale.RemovePause(this);
        }
    }
}
