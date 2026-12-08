using UnityEngine;

/// <summary>
/// 일시정지 메뉴가 열리고 닫힐 때 게임 시간(Time.timeScale)을 멈추고 되돌린다.
/// TODO: 전투 담당과 시간 정지 방식(timeScale 또는 전투 로직 API)을 정한 뒤 _applyTimeScale을 켠다.
/// </summary>
public class CPauseTimeScale : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private CPauseMenu _pauseMenu;
    [SerializeField] private bool _applyTimeScale;
    [SerializeField] private float _pausedTimeScale = 0.0f;
    #endregion

    #region 내부 변수
    private float _savedTimeScale = 1.0f;
    private bool _isApplied;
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

        if (_pauseMenu.IsPaused)
        {
            HandlePauseChanged(true);
        }
    }

    private void OnDisable()
    {
        _pauseMenu.OnPauseChanged -= HandlePauseChanged;
        Restore();
    }
    #endregion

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
