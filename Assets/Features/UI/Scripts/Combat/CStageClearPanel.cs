using System;
using UnityEngine;

#region 상세 설명
/*
- 자동 진행 꺼짐: 창 없이 반복 (OnRepeatRequested)
- 대기 시간 즉시: 창 없이 다음 스테이지 (OnNextRequested)
- 대기 시간 5초 / 10초: 확인 창을 띄운다. 확인 또는 시간 끝 → 다음 스테이지, 취소 → 반복 모드
- 반복 모드에서는 이후 승리에도 창 없이 반복한다. 캠프로 돌아가면(씬이 바뀌거나 StopRepeat 호출) 풀린다.
- 확인 창이 떠 있는 동안은 전투 키(AUTO, 배속, 대상, 다음 층, 스킬)를 막는다. (CCombatInputHandler.AddInputBlock)
*/
#endregion
/// <summary>
/// 승리했을 때 다음 스테이지로 갈지 반복할지 정한다. 전투 설정의 자동 진행 값에 따라 바로 정하거나 확인 창을 띄운다.
/// 사용 방법
///  - StageClearUI 프리팹에 있다. 승리하면 ShowVictory()를 부른다. (CCombatUIBinder가 부름)
///  - 결과는 OnNextRequested / OnRepeatRequested로 알린다. 반복 모드는 IsRepeating으로 읽고 StartRepeat() / StopRepeat()로 바꾼다.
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
    private bool _isRepeating;              // 반복 모드인지
    private bool _isStarted;                // Start가 불렸는지 (구독 시점 판단용)
    private int _pauseChangedFrame = -1;    // 일시정지 상태가 마지막으로 바뀐 프레임 번호
    #endregion

    #region 프로퍼티
    // 반복 모드면 true (CNextFloorPanel이 이 값을 보고 보임)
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
        // 싱글톤(입력 핸들러, 일시정지 메뉴)의 Awake가 끝난 뒤 첫 구독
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
    /// 승리했을 때 부른다. 설정과 반복 모드에 따라 바로 진행하거나 확인 창을 띄운다.
    /// </summary>
    public void ShowVictory()
    {
        // 1. 반복 모드이거나 자동 진행이 꺼져 있으면 창 없이 반복
        if (_isRepeating || !CCombatSettings.AutoAdvance)
        {
            OnRepeatRequested?.Invoke();
            return;
        }

        int delay = CCombatSettings.AutoAdvanceDelay;

        // 2. 대기 시간이 즉시면 창 없이 다음 스테이지
        if (delay <= 0)
        {
            OnNextRequested?.Invoke();
            return;
        }

        // 3. 카운트다운 확인 창 (시간이 끝나면 다음 스테이지)
        _confirmDialog.Open(VictoryMessage, NextText, RepeatText, OnNextConfirmed, OnRepeatSelected, delay, true);

        // 창이 떠 있는 동안 전투 키를 막음 (닫히면 풂)
        BlockCombatInput(true);

        // 일시정지 중에 승리했다면 메뉴를 닫을 때까지 창을 멈춤
        _confirmDialog.SetPaused(IsPaused());
    }

    /// <summary>
    /// 반복 모드를 끈다. (다시 도전, 다음 층 도전)
    /// </summary>
    public void StopRepeat()
    {
        _isRepeating = false;
    }

    /// <summary>
    /// 반복 모드를 켠다. (패배 후 이전 스테이지로 내려갔을 때)
    /// </summary>
    public void StartRepeat()
    {
        _isRepeating = true;
    }

    // 다음 스테이지를 골랐거나 시간이 끝났을 때
    private void OnNextConfirmed()
    {
        BlockCombatInput(false);
        OnNextRequested?.Invoke();
    }

    // 현재 스테이지 반복을 골랐을 때 (반복 모드로)
    private void OnRepeatSelected()
    {
        BlockCombatInput(false);
        _isRepeating = true;
        OnRepeatRequested?.Invoke();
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
        // 같은 프레임에 들어온 뒤로가기 구분용
        _pauseChangedFrame = Time.frameCount;

        if (_confirmDialog.IsOpen)
        {
            _confirmDialog.SetPaused(isPaused);
        }
    }

    // 뒤로가기는 취소(반복). 일시정지 메뉴가 열려 있으면 메뉴가 먼저 처리
    private void OnBackInput()
    {
        /*
        ESC 한 번에 일시정지 메뉴와 이 창이 둘 다 OnBack을 받는다.
        메뉴가 먼저 닫혀 일시정지가 풀리면 이 창은 일시정지 아님으로 보이므로,
        이번 프레임에 일시정지 상태가 바뀌었는지로 한 번 더 걸러 낸다.
        */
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

    // 에디터 전용 (빌드에서 제외)
#if UNITY_EDITOR
    // 인스펙터 ⋮ 메뉴에서 전투 없이 바로 실행
    [ContextMenu("승리 테스트")]
    private void TestVictory()
    {
        ShowVictory();
    }
#endif
}
