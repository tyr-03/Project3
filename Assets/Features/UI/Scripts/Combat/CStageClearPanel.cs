using System;
using UnityEngine;

/// <summary>
/// 승리했을 때 다음 스테이지로 갈지 반복할지 정한다. (전투 설정의 자동 진행 값을 따른다)
/// - 자동 진행 꺼짐: 창 없이 반복 (OnRepeatRequested)
/// - 대기 시간 즉시: 창 없이 다음 스테이지 (OnNextRequested)
/// - 대기 시간 5초 / 10초: 확인 창을 띄운다. 확인 또는 시간 끝 → 다음 스테이지, 취소 → 반복 모드
/// - 반복 모드에서는 이후 승리에도 창 없이 반복한다. 캠프로 돌아가면(씬이 바뀌거나 StopRepeat 호출) 풀린다.
/// TODO: 전투 담당이 승리 시 ShowVictory()를 부르고 OnNextRequested, OnRepeatRequested를 구독해 스테이지를 진행한다.
/// </summary>
public class CStageClearPanel : MonoBehaviour
{
    #region 상수
    private const string VictoryMessage = "승리했습니다!\n다음 스테이지로 이동하시겠습니까?";
    private const string NextText = "다음 스테이지";
    private const string RepeatText = "현재 스테이지 반복";
    #endregion

    #region 인스펙터
    [SerializeField] private CConfirmDialog _confirmDialog;
    #endregion

    #region 내부 변수
    private bool _isRepeating;
    private bool _isStarted;
    private int _pauseChangedFrame = -1;
    #endregion

    #region 프로퍼티
    public bool IsRepeating => _isRepeating;
    #endregion

    #region 이벤트
    public event Action OnNextRequested;
    public event Action OnRepeatRequested;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_confirmDialog == null)
        {
            Debug.LogError("[StageClearPanel] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion
    }

    private void Start()
    {
        _isStarted = true;
        Subscribe();
    }

    private void OnEnable()
    {
        if (_isStarted)
        {
            Subscribe();
        }
    }

    private void OnDisable()
    {
        Unsubscribe();
    }
    #endregion

    /// <summary>
    /// 승리했을 때 부른다. 설정과 반복 모드에 따라 바로 진행하거나 확인 창을 띄운다.
    /// </summary>
    public void ShowVictory()
    {
        if (_isRepeating || !CCombatSettings.AutoAdvance)
        {
            OnRepeatRequested?.Invoke();
            return;
        }

        int delay = CCombatSettings.AutoAdvanceDelay;

        if (delay <= 0)
        {
            OnNextRequested?.Invoke();
            return;
        }

        _confirmDialog.Open(VictoryMessage, NextText, RepeatText, OnNextConfirmed, OnRepeatSelected, delay, true);

        // 일시정지 중에 승리했다면 메뉴를 닫을 때까지 창을 멈춰 둔다.
        _confirmDialog.SetPaused(IsPaused());
    }

    /// <summary>
    /// 반복 모드를 끈다. (캠프로 돌아가거나 새로 진행을 시작할 때)
    /// </summary>
    public void StopRepeat()
    {
        _isRepeating = false;
    }

    private void OnNextConfirmed()
    {
        OnNextRequested?.Invoke();
    }

    private void OnRepeatSelected()
    {
        _isRepeating = true;
        OnRepeatRequested?.Invoke();
    }

    private void Subscribe()
    {
        var input = CMenuInputHandler.Instance;

        if (input != null)
        {
            input.OnBack -= OnBackInput;
            input.OnBack += OnBackInput;
        }

        var pauseMenu = CPauseMenu.Instance;

        if (pauseMenu != null)
        {
            pauseMenu.OnPauseChanged -= OnPauseChanged;
            pauseMenu.OnPauseChanged += OnPauseChanged;
        }
    }

    private void Unsubscribe()
    {
        var input = CMenuInputHandler.Instance;

        if (input != null)
        {
            input.OnBack -= OnBackInput;
        }

        var pauseMenu = CPauseMenu.Instance;

        if (pauseMenu != null)
        {
            pauseMenu.OnPauseChanged -= OnPauseChanged;
        }
    }

    // 일시정지 중에는 카운트다운을 멈추고 버튼을 막는다.
    private void OnPauseChanged(bool isPaused)
    {
        _pauseChangedFrame = Time.frameCount;

        if (_confirmDialog.IsOpen)
        {
            _confirmDialog.SetPaused(isPaused);
        }
    }

    // 뒤로가기는 취소(반복)로 처리한다. 일시정지 메뉴가 열려 있으면 메뉴가 먼저 처리한다.
    private void OnBackInput()
    {
        // 같은 입력으로 일시정지 메뉴를 닫은 경우 창까지 취소되지 않게 한다.
        if (!_confirmDialog.IsOpen || IsPaused() || _pauseChangedFrame == Time.frameCount)
        {
            return;
        }

        _confirmDialog.Cancel();
    }

    private bool IsPaused()
    {
        return CPauseMenu.Instance != null && CPauseMenu.Instance.IsPaused;
    }

    [ContextMenu("승리 테스트")]
    private void TestVictory()
    {
        ShowVictory();
    }
}
