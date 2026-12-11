using System;
using TMPro;
using UnityEngine;

#region 상세 설명
/*
- 내용: 제목 "패배"(프리팹 글자), "B3F에서 쓰러졌습니다", 이번 전투에서 획득한 복제 물질과 복제 코어
- 전투 설정의 자동 진행 값을 따른다.
  자동 진행 꺼짐: 카운트다운 없이 고를 때까지 기다린다.
  대기 시간 즉시: 창 없이 바로 이전 스테이지로.
  대기 시간 5초 / 10초: 시간이 끝나면 이전 스테이지로.
- 창이 떠 있는 동안 전투 키를 막고, 일시정지 중에는 카운트다운을 멈춘다. 뒤로가기는 "다시 도전"으로 처리한다.
*/
#endregion
/// <summary>
/// 패배했을 때 "다시 도전 / 이전 스테이지로"를 고르는 창. 승리 창과 같은 공용 확인 창(CConfirmDialog)을 쓴다.
/// 사용 방법
///  - StageClearUI 프리팹에 있다. 패배하면 ShowDefeat(층 번호, 복제 물질, 복제 코어)를 부른다. (CCombatUIBinder가 부름)
///  - 결과는 OnRetryRequested(지금 층 다시) / OnPreviousRequested(이전 층으로)로 알린다. 몇 층으로 갈지는 받는 쪽이 정한다.
/// </summary>
public class CStageFailPanel : MonoBehaviour
{
    #region 상수
    private const string MessageFormat = "B{0}F에서 쓰러졌습니다";   // {0}에 층 번호가 들어간다
    private const string PreviousText = "이전 스테이지로";
    private const string RetryText = "다시 도전";
    #endregion

    #region 인스펙터
    [SerializeField] private CConfirmDialog _confirmDialog;
    [SerializeField] private TMP_Text _matterAmountLabel;   // 획득한 복제 물질 수
    [SerializeField] private TMP_Text _coreAmountLabel;     // 획득한 복제 코어 수
    #endregion

    #region 내부 변수
    private bool _isStarted;                // Start가 불렸는지 (구독 시점 판단용)
    private int _pauseChangedFrame = -1;    // 일시정지 상태가 마지막으로 바뀐 프레임 번호
    #endregion

    #region 이벤트
    public event Action OnRetryRequested;
    public event Action OnPreviousRequested;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_confirmDialog == null || _matterAmountLabel == null || _coreAmountLabel == null)
        {
            Debug.LogError("[StageFailPanel] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion
    }

    private void Start()
    {
        // 싱글톤(메뉴 입력, 일시정지 메뉴)의 Awake가 끝난 뒤 첫 구독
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
        // 창이 열린 채로 꺼져도 전투 입력이 막힌 채로 남지 않게
        BlockCombatInput(false);
    }
    #endregion

    /// <summary>
    /// 패배했을 때 부른다. 설정에 따라 바로 이전 스테이지로 가거나 창을 띄운다.
    /// </summary>
    /// <param name="floorIndex">쓰러진 층 번호 (B3F면 3)</param>
    /// <param name="matter">이번 전투에서 획득한 복제 물질</param>
    /// <param name="core">이번 전투에서 획득한 복제 코어</param>
    public void ShowDefeat(int floorIndex, int matter, int core)
    {
        bool isAutoAdvance = CCombatSettings.AutoAdvance;
        int delay = CCombatSettings.AutoAdvanceDelay;

        // 1. 자동 진행이 켜져 있고 즉시면 창 없이 이전 스테이지로
        if (isAutoAdvance && delay <= 0)
        {
            OnPreviousRequested?.Invoke();
            return;
        }

        _matterAmountLabel.text = matter.ToString();
        _coreAmountLabel.text = core.ToString();

        // 2. 자동 진행이 꺼져 있으면 카운트다운 없이 대기 (0초 = 없음)
        float countdown = isAutoAdvance ? delay : 0.0f;
        string message = string.Format(MessageFormat, floorIndex);

        // 3. 확인 = 이전 스테이지로, 취소 = 다시 도전 (시간이 끝나면 이전 스테이지로)
        _confirmDialog.Open(message, PreviousText, RetryText, OnPreviousSelected, OnRetrySelected, countdown, true);

        // 창이 떠 있는 동안 전투 키를 막음 (닫히면 풂)
        BlockCombatInput(true);

        // 일시정지 중에 패배했다면 메뉴를 닫을 때까지 창을 멈춤
        _confirmDialog.SetPaused(IsPaused());
    }

    // 이전 스테이지로를 골랐거나 시간이 끝났을 때
    private void OnPreviousSelected()
    {
        BlockCombatInput(false);
        OnPreviousRequested?.Invoke();
    }

    // 다시 도전을 골랐을 때
    private void OnRetrySelected()
    {
        BlockCombatInput(false);
        OnRetryRequested?.Invoke();
    }

    /// <summary>
    /// 창이 떠 있는 동안 전투 입력을 막거나 푼다. (전투 씬이 아니면 핸들러가 없을 수 있음)
    /// </summary>
    private void BlockCombatInput(bool isBlocked)
    {
        var combatInput = CCombatInputHandler.Instance;

        if (combatInput == null)
        {
            return;
        }

        if (isBlocked)
        {
            combatInput.AddInputBlock(this);
        }
        else
        {
            combatInput.RemoveInputBlock(this);
        }
    }

    /// <summary>
    /// 뒤로가기 입력과 일시정지 변화를 구독한다. (중복 방지 -= 후 +=)
    /// </summary>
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

    // 일시정지 중에는 카운트다운을 멈추고 버튼을 막음
    private void OnPauseChanged(bool isPaused)
    {
        _pauseChangedFrame = Time.frameCount;

        if (_confirmDialog.IsOpen)
        {
            _confirmDialog.SetPaused(isPaused);
        }
    }

    // 뒤로가기는 취소(다시 도전). 일시정지 메뉴를 닫은 프레임은 무시 (CStageClearPanel과 같은 이유)
    private void OnBackInput()
    {
        if (!_confirmDialog.IsOpen || IsPaused() || _pauseChangedFrame == Time.frameCount)
        {
            return;
        }

        _confirmDialog.Cancel();
    }

    /// <summary>
    /// 일시정지 메뉴가 있고 일시정지 중이면 true
    /// </summary>
    private bool IsPaused()
    {
        return CPauseMenu.Instance != null && CPauseMenu.Instance.IsPaused;
    }

    // 인스펙터 ⋮ 메뉴에서 전투 없이 바로 실행 (에디터 전용)
#if UNITY_EDITOR
    [ContextMenu("패배 테스트")]
    private void TestDefeat()
    {
        ShowDefeat(3, 120, 0);
    }
#endif
}
