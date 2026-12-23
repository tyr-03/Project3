using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

#region 상세 설명
/*
[화면 전환 구조]
일시정지 메뉴 안에는 여러 패널(메뉴, 게임 설정, 키 설정, 전투 설정, 캠프 확인)이 있다.
지금 어떤 화면인지는 _view(EPauseView) 하나로만 기억하고, 화면을 바꿀 때는 항상 ShowView()를 거친다.
이렇게 한곳에서만 켜고 끄면 "두 패널이 동시에 켜지는" 실수가 생기지 않는다.
패널들은 자기가 뒤로 가고 싶다는 사실만 이벤트(OnBackRequested 등)로 알리고,
어디로 갈지는 이 메뉴가 정한다. 그래서 패널은 서로를 몰라도 된다.

- 처음 선택할 버튼은 각 패널의 CSelectOnEnable이 정한다.
- 열려 있는 동안 CBackKeyStack에 올라가 뒤로가기를 받는다. 설정 화면(CSettingsMenu)과 확인 창은 그 위에 올라가 먼저 받는다.
- 게임 설정 · 키 설정 흐름은 캠프 일시정지와 같이 쓰도록 공용 CSettingsMenu가 맡는다. 이 메뉴는 Open()만 부른다.
- 열려 있는 동안 전투 키를 막는다. (CCombatInputHandler.AddInputBlock)
- 캠프 복귀는 일시정지를 풀고, 전투 이탈을 알린 뒤(이번 전투에서 번 재화 정산) CSceneManager로 Camp 씬을 불러온다.
  CSceneManager가 없으면 복귀 버튼이 막힌다.
- 캠프 확인 창의 획득 재화는 전투 흐름 채널이 알려 준 값을 기억해 두었다가 창을 열 때 넘긴다.
  물질은 적을 잡을 때마다, 코어는 클리어했을 때만 들어온다. 새 전투가 시작되면 둘 다 0으로 돌아간다.
- 게임 종료는 메뉴 위에 공용 확인 창(CConfirmDialog)을 띄워 한 번 더 묻는다. 확인하면 캠프 복귀와 같은 방법으로
  이번 전투에서 번 재화를 정산한 뒤 게임을 끈다. 전투 결과가 이미 나왔으면 정산이 끝난 상태라 안내 문구 없이 묻기만 한다.
*/
#endregion
/// <summary>
/// 전투 중 일시정지 메뉴. 일시정지 상태와 어떤 패널을 보여 줄지(화면 전환)를 맡는다.
/// 사용 방법
///  - CombatPauseUI 프리팹에 있다. 어디서든 CPauseMenu.Instance로 접근하고 OpenPause() / ClosePause()로 열고 닫는다.
///  - 일시정지 상태가 필요한 쪽은 IsPaused를 읽거나 OnPauseChanged(일시정지 여부)를 구독한다.
///  - 캠프 복귀는 씬 전환 매니저(CSceneManager, SceneLoadManager 프리팹)가 씬에 있어야 동작한다.
/// </summary>
public class CPauseMenu : CUIWindow
{
    /// <summary>
    /// 일시정지 메뉴에서 지금 보여 주는 화면
    /// </summary>
    private enum EPauseView
    {
        Closed,         // 메뉴가 닫혀 있음 (게임 진행 중)
        Menu,           // 첫 메뉴 (계속하기, 설정 등)
        Settings,       // 공용 설정 화면 (게임 설정 · 키 설정, CSettingsMenu)
        CombatSettings, // 전투 설정 (자동 진행)
        CampConfirm     // 캠프 복귀 확인 창
    }

    #region 상수
    private const string QuitTitle = "게임 종료";
    private const string QuitMessage = "게임을 종료하시겠습니까?";
    private const string QuitConfirmText = "종료";
    private const string QuitCancelText = "취소";
    private const string QuitEarnedName = "이번 전투에서 획득한 복제 물질";
    private const string QuitEarnedFormat = "<color=#79D9FF>{0:N0}개</color>";
    private const string QuitNoticeText = "획득한 재화는 저장됩니다. 이번 층은 클리어로 기록되지 않습니다.";
    #endregion

    #region 싱글톤
    public static CPauseMenu Instance { get; private set; }
    #endregion

    #region 인스펙터
    [Header("패널")]
    [SerializeField] private GameObject _pauseOverlay;     // 메뉴 뒤를 어둡게 덮는 배경
    [SerializeField] private GameObject _menuPanel;
    [SerializeField] private CSettingsMenu _settingsMenu;   // 게임 설정 · 키 설정 (캠프와 공용)
    [SerializeField] private CCombatSettingsPanel _combatSettingsPanel;
    [SerializeField] private CCampConfirmPanel _campConfirmPanel;
    [SerializeField] private CConfirmDialog _confirmDialog; // 게임 종료 확인 창 (설정 화면과 같은 창을 씀)

    [Header("메뉴 버튼")]
    [SerializeField] private Button _pauseOpenButton;   // 화면의 일시정지 버튼 (없어도 된다)
    [SerializeField] private Button _pauseCloseButton;
    [SerializeField] private Button _resumeButton;
    [SerializeField] private Button _openGameSettingsButton;
    [SerializeField] private Button _openCombatSettingsButton;
    [SerializeField] private Button _openCampConfirmButton;
    [SerializeField] private Button _quitButton;

    [Header("전투 흐름")]
    [Tooltip("캠프 복귀 때 전투 이탈을 알리고, 이번 전투의 획득 재화를 받는 이벤트 채널 (EventChannel_StageFlow)")]
    [SerializeField] private CStageFlowEventChannelSO _flowEvents;
    #endregion

    #region 내부 변수
    private EPauseView _view = EPauseView.Closed;   // 지금 보여 주는 화면
    private bool _isPaused;                          // 일시정지 중인지
    private int _earnedMatter;                       // 이번 전투에서 획득한 복제 물질
    private int _earnedCore;                         // 이번 전투에서 획득한 복제 코어
    private bool _isBattleRunning;                   // 전투가 진행 중인지 (결과가 나오면 false)
    #endregion

    #region 프로퍼티
    public bool IsPaused => _isPaused;
    #endregion

    #region 이벤트
    // 일시정지 상태가 바뀔 때 호출 (true = 멈춤). CPauseTimeScale, 승리·패배 창이 구독
    public event Action<bool> OnPauseChanged;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        // 싱글톤
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[PauseMenu] 일시정지 메뉴가 이미 있어 중복된 오브젝트를 제거합니다.", this);
            enabled = false;
            Destroy(gameObject);
            return;
        }

        Instance = this;

        #region NullCheck
        // _pauseOpenButton은 없어도 되는 버튼이라 제외
        if (_pauseOverlay == null || _menuPanel == null || _settingsMenu == null
            || _combatSettingsPanel == null || _campConfirmPanel == null || _pauseCloseButton == null || _resumeButton == null
            || _openGameSettingsButton == null || _openCombatSettingsButton == null || _openCampConfirmButton == null
            || _confirmDialog == null || _quitButton == null || _flowEvents == null)
        {
            Debug.LogError("[PauseMenu] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        // 자식 버튼·패널이라 처음 한 번만 등록
        if (_pauseOpenButton != null)
        {
            _pauseOpenButton.onClick.AddListener(OnClickPause);
        }

        _pauseCloseButton.onClick.AddListener(OnClickClose);
        _resumeButton.onClick.AddListener(OnClickClose);
        _openGameSettingsButton.onClick.AddListener(OnClickOpenGameSettings);
        _openCombatSettingsButton.onClick.AddListener(OnClickOpenCombatSettings);
        _openCampConfirmButton.onClick.AddListener(OnClickOpenCampConfirm);
        _quitButton.onClick.AddListener(OnClickQuit);

        // 패널 요청을 어떤 화면 전환으로 처리할지 정함
        _settingsMenu.OnBackRequested += HandleBackRequested;
        _settingsMenu.OnCloseRequested += HandleCloseRequested;
        _combatSettingsPanel.OnBackRequested += HandleBackRequested;
        _combatSettingsPanel.OnCloseRequested += HandleCloseRequested;
        _campConfirmPanel.OnCancelRequested += HandleBackRequested;
        _campConfirmPanel.OnContinueRequested += HandleCloseRequested;
        _campConfirmPanel.OnReturnRequested += HandleCampReturnRequested;
        #endregion
    }

    private void OnEnable()
    {
        // 입력 처리기는 실행 순서가 앞서 있어 OnEnable에서 바로 구독할 수 있다
        SubscribeInput();
        SubscribeFlowEvents();
        ShowView(EPauseView.Closed);
    }

    private void OnDisable()
    {
        UnsubscribeInput();
        UnsubscribeFlowEvents();

        // 일시정지 중에 꺼지면 일시정지 해제
        ClosePause();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
    #endregion

    /// <summary>
    /// 일시정지하고 첫 메뉴를 연다. 이미 일시정지 중이면 아무것도 하지 않는다.
    /// </summary>
    public void OpenPause()
    {
        if (_isPaused)
        {
            return;
        }

        SetPaused(true);
        ShowView(EPauseView.Menu);
    }

    // 버튼을 눌렀을 때
    private void OnClickClose()
    {
        ClosePause();
    }

    // OnCloseRequested 이벤트를 받았을 때
    private void HandleCloseRequested()
    {
        ClosePause();
    }

    /// <summary>
    /// 모든 패널을 닫고 일시정지를 푼다. 일시정지 중이 아니면 아무것도 하지 않는다.
    /// </summary>
    public void ClosePause()
    {
        if (!_isPaused)
        {
            return;
        }

        // 종료 확인 창이 떠 있으면 취소로 닫음 (열린 채로 부모가 꺼지면 다음에 메뉴를 열 때 다시 보임)
        if (_view == EPauseView.Menu && _confirmDialog.IsOpen)
        {
            _confirmDialog.Cancel();
        }

        ShowView(EPauseView.Closed);

        // 해제 이벤트를 받은 쪽(승리 창 등)이 자기 버튼을 선택할 수 있게 선택을 먼저 비움
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

        SetPaused(false);
    }

    // 버튼을 눌렀을 때
    private void OnClickPause()
    {
        TogglePause();
    }

    // OnPause 이벤트를 받았을 때
    private void HandlePause()
    {
        TogglePause();
    }

    /// <summary>
    /// 열려 있으면 닫고, 닫혀 있으면 연다. (일시정지 키·버튼)
    /// </summary>
    private void TogglePause()
    {
        if (_isPaused)
        {
            ClosePause();
        }
        else
        {
            OpenPause();
        }
    }

    private void SubscribeInput()
    {
        var input = CMenuInputHandler.Instance;

        if (input == null)
        {
            Debug.LogWarning("[PauseMenu] CMenuInputHandler가 씬에 없습니다. UISystems 프리팹을 확인하세요.", this);
            return;
        }

        // Start와 OnEnable 양쪽에서 불릴 수 있어 -= 후 +=
        input.OnPause -= HandlePause;
        input.OnPause += HandlePause;
    }

    private void UnsubscribeInput()
    {
        var input = CMenuInputHandler.Instance;

        if (input == null)
        {
            return;
        }

        input.OnPause -= HandlePause;
    }

    private void SubscribeFlowEvents()
    {
        // 참조가 없으면 Awake에서 이미 오류를 알림
        if (_flowEvents == null)
        {
            return;
        }

        _flowEvents.OnStageStarted += HandleStageStarted;
        _flowEvents.OnSessionGoldChanged += HandleSessionGoldChanged;
        _flowEvents.OnStageResult += HandleStageResult;
    }

    private void UnsubscribeFlowEvents()
    {
        if (_flowEvents == null)
        {
            return;
        }

        _flowEvents.OnStageStarted -= HandleStageStarted;
        _flowEvents.OnSessionGoldChanged -= HandleSessionGoldChanged;
        _flowEvents.OnStageResult -= HandleStageResult;
    }

    // 새 전투가 시작되면 획득 재화를 비움
    private void HandleStageStarted(CStageDataSO stage, bool hasNextStage)
    {
        _earnedMatter = 0;
        _earnedCore = 0;
        _isBattleRunning = true;
    }

    private void HandleSessionGoldChanged(int gold)
    {
        _earnedMatter = gold;
    }

    // 코어는 클리어했을 때만 0보다 큰 값이 들어온다
    private void HandleStageResult(StageResultData result)
    {
        _earnedMatter = result.EarnedGold;
        _earnedCore = result.ClearCoreReward;
        _isBattleRunning = false;
    }

    /// <summary>
    /// 뒤로가기. 지금 화면에서 한 단계 돌아간다. 메뉴가 닫혀 있으면 처리하지 않는다.
    /// </summary>
    public override bool HandleBack()
    {
        if (!_isPaused)
        {
            return false;
        }

        switch (_view)
        {
            case EPauseView.Menu:
                ClosePause();
                break;

            // 설정 화면은 CSettingsMenu가 위에서 먼저 뒤로가기를 받으므로 여기 오는 일은 거의 없음
            case EPauseView.Settings:
            case EPauseView.CombatSettings:
            case EPauseView.CampConfirm:
                ShowMenu();
                break;
        }

        return true;
    }

    // 버튼·패널 이벤트 등록용 (매개변수 없는 함수가 필요해 ShowView를 감쌈)
    private void OnClickOpenGameSettings()
    {
        ShowView(EPauseView.Settings);
    }

    private void OnClickOpenCombatSettings()
    {
        ShowView(EPauseView.CombatSettings);
    }

    private void OnClickOpenCampConfirm()
    {
        ShowView(EPauseView.CampConfirm);
    }

    // 메뉴 위에 확인 창을 띄운다. 취소하면 확인 창이 스스로 닫히고 선택이 종료 버튼으로 돌아온다
    private void OnClickQuit()
    {
        _confirmDialog.SetStyle(QuitTitle, EConfirmTone.Danger);

        // 전투 중일 때만 획득 재화와 층 기록 안내를 보여 줌
        if (_isBattleRunning)
        {
            _confirmDialog.SetDetail(QuitEarnedName, string.Format(QuitEarnedFormat, _earnedMatter)).SetSubText(QuitNoticeText);
        }

        _confirmDialog.Open(QuitMessage, QuitConfirmText, QuitCancelText, QuitGame, null);
    }

    // OnBackRequested 이벤트를 받았을 때
    private void HandleBackRequested()
    {
        ShowMenu();
    }

    private void ShowMenu()
    {
        ShowView(EPauseView.Menu);
    }

    /// <summary>
    /// 메뉴를 닫고 캠프 씬으로 돌아간다.
    /// </summary>
    private void HandleCampReturnRequested()
    {
        // 멈춘 시간을 먼저 되돌려야 씬 전환 페이드가 진행된다
        ClosePause();

        if (CSceneManager.Instance == null)
        {
            Debug.LogWarning("[PauseMenu] CSceneManager가 없어 캠프로 돌아가지 않습니다.", this);
            return;
        }

        // 전투를 멈추고 이번 전투에서 번 재화를 정산하게 한다
        _flowEvents.RaiseRetreatToCampRequested();

        // 씬 전환 페이드가 배속 영향 없이 진행되도록 보통 속도로 되돌린다 (저장된 배속 설정은 그대로)
        CCombatTimeScale.Clear();
        CSceneManager.Instance.LoadScene(ESceneName.Camp);
    }

    /// <summary>
    /// 이번 전투에서 번 재화를 정산하고 게임을 끈다. (정산은 캠프 복귀와 같은 알림을 쓴다)
    /// </summary>
    private void QuitGame()
    {
        ClosePause();
        _flowEvents.RaiseRetreatToCampRequested();
        CGameQuit.Quit();
    }

    // 패널 표시는 여기서만 바꾼다. 지금 패널을 먼저 끄고 새 패널을 켠다.
    private void ShowView(EPauseView view)
    {
        _view = view;

        // 1. 새 화면이 아닌 패널은 모두 끔
        if (view != EPauseView.Settings)
        {
            _settingsMenu.Close();
        }

        if (view != EPauseView.CombatSettings)
        {
            _combatSettingsPanel.gameObject.SetActive(false);
        }

        if (view != EPauseView.CampConfirm)
        {
            _campConfirmPanel.Close();
        }

        // 캠프 확인 창은 메뉴 위에 뜨므로 메뉴도 표시
        _menuPanel.SetActive(view == EPauseView.Menu || view == EPauseView.CampConfirm);
        _pauseOverlay.SetActive(view != EPauseView.Closed);

        // 2. 새 화면 패널 켬
        switch (view)
        {
            case EPauseView.Settings:
                _settingsMenu.Open();
                break;

            case EPauseView.CombatSettings:
                _combatSettingsPanel.gameObject.SetActive(true);
                break;

            case EPauseView.CampConfirm:
                // 씬 전환 매니저가 있으면 캠프 복귀 가능
                _campConfirmPanel.Open(CSceneManager.Instance != null, _earnedMatter, _earnedCore);
                break;
        }
    }

    /// <summary>
    /// 일시정지 상태를 바꾸고, 전투 입력을 막거나 풀고, 상태 변화를 알린다.
    /// </summary>
    private void SetPaused(bool isPaused)
    {
        // 같은 상태면 무시
        if (_isPaused == isPaused)
        {
            return;
        }

        _isPaused = isPaused;

        // 열려 있는 동안 뒤로가기를 받음
        if (isPaused)
        {
            OpenWindow(null);
        }
        else
        {
            CloseWindow(false);
        }

        // 메뉴가 열려 있는 동안 전투 입력을 막음 (전투 씬이 아니면 핸들러가 없을 수 있음)
        var combatInput = CCombatInputHandler.Instance;

        if (combatInput != null)
        {
            if (isPaused)
            {
                combatInput.AddInputBlock(this);
            }
            else
            {
                combatInput.RemoveInputBlock(this);
            }
        }

        OnPauseChanged?.Invoke(isPaused);
    }
}
