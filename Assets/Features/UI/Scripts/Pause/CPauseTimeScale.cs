using UnityEngine;

#region 상세 설명
/*
[CPauseMenu와 나눈 이유]
일시정지 메뉴는 "화면"만 맡고, 게임 시간을 실제로 멈추는 방법은 아직 정해지지 않았다.
(Time.timeScale로 멈출지, 전투 쪽 함수로 멈출지)
그래서 시간 정지는 이 작은 컴포넌트로 따로 떼어, 방식이 정해지면 이것만 바꾸거나 빼면 되게 했다.
TODO: [확인 · 전투 담당] 시간 정지 방식을 정한다. Time.timeScale이면 _applyTimeScale만 켠다.
      전투 쪽 함수로 하면 예: public void SetPaused(bool isPaused);  → 연결: _pauseMenu.OnPauseChanged += _combatManager.SetPaused;
*/
#endregion
/// <summary>
/// 일시정지 메뉴가 열리고 닫힐 때 게임 시간(Time.timeScale)을 멈추고 되돌린다.
/// 사용 방법
///  - CombatPauseUI 프리팹에 있고 CPauseMenu를 연결한다. _applyTimeScale을 끄면 시간을 건드리지 않는다.
/// </summary>
public class CPauseTimeScale : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private CPauseMenu _pauseMenu;
    [SerializeField] private bool _applyTimeScale;               // 끄면 아무 일도 하지 않는다 (방식 확정 전까지 기본 꺼짐)
    [SerializeField] private float _pausedTimeScale = 0.0f;      // 멈췄을 때의 timeScale (0 = 완전 정지)
    #endregion

    #region 내부 변수
    private float _savedTimeScale = 1.0f;   // 멈추기 전 timeScale. 배속(x2) 중이었다면 2가 저장된다.
    private bool _isApplied;                // 지금 내가 멈춰 둔 상태인지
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
        Restore();
    }
    #endregion

    /// <summary>
    /// 일시정지 상태가 바뀌면 호출 (CPauseMenu.OnPauseChanged)
    /// </summary>
    private void HandlePauseChanged(bool isPaused)
    {
        if (!_applyTimeScale)
        {
            return;
        }

        if (isPaused)
        {
            Stop();
        }
        else
        {
            Restore();
        }
    }

    /// <summary>
    /// 지금 timeScale을 저장하고 멈춘다. 이미 멈춰 있으면 다시 저장하지 않는다. (0이 저장되는 것 방지)
    /// </summary>
    private void Stop()
    {
        if (_isApplied)
        {
            return;
        }

        _savedTimeScale = Time.timeScale;
        Time.timeScale = _pausedTimeScale;
        _isApplied = true;
    }

    /// <summary>
    /// 저장해 둔 timeScale로 되돌린다. 멈춘 적이 없으면 건드리지 않는다.
    /// </summary>
    private void Restore()
    {
        if (!_isApplied)
        {
            return;
        }

        Time.timeScale = _savedTimeScale;
        _isApplied = false;
    }
}
