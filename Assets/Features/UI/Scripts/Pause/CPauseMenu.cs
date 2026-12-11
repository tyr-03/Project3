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
- 확인 창(_confirmDialog)이 열려 있으면 뒤로가기는 창의 취소로 처리한다.
- 열려 있는 동안 전투 키를 막는다. (CCombatInputHandler.AddInputBlock)
*/
#endregion
/// <summary>
/// 전투 중 일시정지 메뉴. 일시정지 상태와 어떤 패널을 보여 줄지(화면 전환)를 맡는다.
/// 사용 방법
///  - CombatPauseUI 프리팹에 있다. 어디서든 CPauseMenu.Instance로 접근하고 OpenPause() / ClosePause()로 열고 닫는다.
///  - 일시정지 상태가 필요한 쪽은 IsPaused를 읽거나 OnPauseChanged(일시정지 여부)를 구독한다.
///  - 캠프 복귀를 처리할 쪽은 OnCampReturnRequested를 구독한다. (구독자가 없으면 복귀 버튼이 막힌다)
/// </summary>
public class CPauseMenu : MonoBehaviour
{
    /// <summary>
    /// 일시정지 메뉴에서 지금 보여 주는 화면
    /// </summary>
    private enum EPauseView
    {
        Closed,         // 메뉴가 닫혀 있음 (게임 진행 중)
        Menu,           // 첫 메뉴 (계속하기, 설정 등)
        GameSettings,   // 게임 설정 (오디오·화면)
        KeyBinding,     // 키 설정
        CombatSettings, // 전투 설정 (자동 진행)
        CampConfirm     // 캠프 복귀 확인 창
    }

    #region 싱글톤
    public static CPauseMenu Instance { get; private set; }
    #endregion

    #region 인스펙터
    [Header("패널")]
    [SerializeField] private GameObject _pauseOverlay;     // 메뉴 뒤를 어둡게 덮는 배경
    [SerializeField] private GameObject _menuPanel;
    [SerializeField] private CGameSettingsPanel _gameSettingsPanel;
    [SerializeField] private CKeyBindingPanel _keyBindingPanel;
    [SerializeField] private CCombatSettingsPanel _combatSettingsPanel;
    [SerializeField] private CCampConfirmPanel _campConfirmPanel;
    [SerializeField] private CConfirmDialog _confirmDialog;   // 설정 패널이 쓰는 확인 창 (해상도 확인 등)

    [Header("메뉴 버튼")]
    [SerializeField] private Button _pauseOpenButton;   // 화면의 일시정지 버튼 (없어도 된다)
    [SerializeField] private Button _pauseCloseButton;
    [SerializeField] private Button _resumeButton;
    [SerializeField] private Button _openGameSettingsButton;
    [SerializeField] private Button _openCombatSettingsButton;
    [SerializeField] private Button _openCampConfirmButton;
    #endregion

    #region 내부 변수
    private EPauseView _view = EPauseView.Closed;   // 지금 보여 주는 화면
    private bool _isPaused;                          // 일시정지 중인지
    private bool _isStarted;                         // Start가 한 번 불렸는지 (입력 구독 시점 판단용)
    #endregion

    #region 프로퍼티
    public bool IsPaused => _isPaused;
    #endregion

    #region 이벤트
    // 일시정지 상태가 바뀔 때 호출 (true = 멈춤). CPauseTimeScale, 승리·패배 창이 구독
    public event Action<bool> OnPauseChanged;
    // TODO: [요청 · 게임 진행 담당] 이 이벤트를 구독하면 캠프 복귀가 동작한다. 구독자가 없으면 복귀 버튼을 막는다.
    //       예: CPauseMenu.Instance.OnCampReturnRequested += ReturnToCamp; / -= ReturnToCamp;
    public event Action OnCampReturnRequested;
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
        if (_pauseOverlay == null || _menuPanel == null || _gameSettingsPanel == null || _keyBindingPanel == null
            || _combatSettingsPanel == null || _campConfirmPanel == null || _confirmDialog == null || _pauseCloseButton == null || _resumeButton == null
            || _openGameSettingsButton == null || _openCombatSettingsButton == null || _openCampConfirmButton == null)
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
            _pauseOpenButton.onClick.AddListener(TogglePause);
        }

        _pauseCloseButton.onClick.AddListener(ClosePause);
        _resumeButton.onClick.AddListener(ClosePause);
        _openGameSettingsButton.onClick.AddListener(OnOpenGameSettingsClicked);
        _openCombatSettingsButton.onClick.AddListener(OnOpenCombatSettingsClicked);
        _openCampConfirmButton.onClick.AddListener(OnOpenCampConfirmClicked);

        // 패널 요청을 어떤 화면 전환으로 처리할지 정함
        _gameSettingsPanel.OnBackRequested += ShowMenu;
        _gameSettingsPanel.OnCloseRequested += ClosePause;
        _gameSettingsPanel.OnKeyBindingRequested += ShowKeyBinding;
        _keyBindingPanel.OnBackRequested += ShowGameSettings;
        _combatSettingsPanel.OnBackRequested += ShowMenu;
        _combatSettingsPanel.OnCloseRequested += ClosePause;
        _campConfirmPanel.OnCancelRequested += ShowMenu;
        _campConfirmPanel.OnContinueRequested += ClosePause;
        _campConfirmPanel.OnReturnRequested += OnCampReturn;
        #endregion
    }

    private void Start()
    {
        // 처음 켜질 때는 OnEnable이 Start보다 먼저라 구독을 건너뛰므로 여기서 구독
        _isStarted = true;
        SubscribeInput();
    }

    private void OnEnable()
    {
        // 입력 핸들러의 Awake 전일 수 있어 Start 이후에만 구독
        if (_isStarted)
        {
            SubscribeInput();
        }

        ShowView(EPauseView.Closed);
    }

    private void OnDisable()
    {
        UnsubscribeInput();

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

    /// <summary>
    /// 모든 패널을 닫고 일시정지를 푼다. 일시정지 중이 아니면 아무것도 하지 않는다.
    /// </summary>
    public void ClosePause()
    {
        if (!_isPaused)
        {
            return;
        }

        ShowView(EPauseView.Closed);

        // 해제 이벤트를 받은 쪽(승리 창 등)이 자기 버튼을 선택할 수 있게 선택을 먼저 비움
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

        SetPaused(false);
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
        input.OnPause -= TogglePause;
        input.OnPause += TogglePause;
        input.OnBack -= OnBackInput;
        input.OnBack += OnBackInput;
    }

    private void UnsubscribeInput()
    {
        var input = CMenuInputHandler.Instance;

        if (input == null)
        {
            return;
        }

        input.OnPause -= TogglePause;
        input.OnBack -= OnBackInput;
    }

    // 메뉴 안에서만 뒤로가기로 처리 (닫혀 있으면 어느 case에도 걸리지 않음)
    private void OnBackInput()
    {
        // 확인 창이 열려 있으면 창을 먼저 취소
        if (_confirmDialog.IsOpen)
        {
            _confirmDialog.Cancel();
            return;
        }

        switch (_view)
        {
            case EPauseView.Menu:
                ClosePause();
                break;
            case EPauseView.GameSettings:
                // 섹션을 보고 있으면 분류 화면으로, 이미 분류 화면(false)이면 메뉴로
                if (!_gameSettingsPanel.Back())
                {
                    ShowMenu();
                }
                break;
            case EPauseView.KeyBinding:
                ShowGameSettings();
                break;
            case EPauseView.CombatSettings:
            case EPauseView.CampConfirm:
                ShowMenu();
                break;
        }
    }

    // 버튼·패널 이벤트 등록용 (매개변수 없는 함수가 필요해 ShowView를 감쌈)
    private void OnOpenGameSettingsClicked()
    {
        ShowGameSettings();
    }

    private void OnOpenCombatSettingsClicked()
    {
        ShowView(EPauseView.CombatSettings);
    }

    private void OnOpenCampConfirmClicked()
    {
        ShowView(EPauseView.CampConfirm);
    }

    private void ShowMenu()
    {
        ShowView(EPauseView.Menu);
    }

    private void ShowGameSettings()
    {
        ShowView(EPauseView.GameSettings);
    }

    private void ShowKeyBinding()
    {
        ShowView(EPauseView.KeyBinding);
    }

    /// <summary>
    /// 캠프 복귀 요청을 알리고 메뉴를 닫는다.
    /// </summary>
    private void OnCampReturn()
    {
        OnCampReturnRequested?.Invoke();
        ClosePause();
    }

    // 패널 표시는 여기서만 바꾼다. 지금 패널을 먼저 끄고 새 패널을 켠다.
    private void ShowView(EPauseView view)
    {
        _view = view;

        // 1. 새 화면이 아닌 패널은 모두 끔
        if (view != EPauseView.GameSettings)
        {
            _gameSettingsPanel.Close();
        }

        if (view != EPauseView.KeyBinding)
        {
            _keyBindingPanel.Close();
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
            case EPauseView.GameSettings:
                _gameSettingsPanel.Open();
                break;
            case EPauseView.KeyBinding:
                _keyBindingPanel.Open();
                break;
            case EPauseView.CombatSettings:
                _combatSettingsPanel.gameObject.SetActive(true);
                break;
            case EPauseView.CampConfirm:
                // 구독자가 있으면 캠프 복귀 가능
                _campConfirmPanel.Open(OnCampReturnRequested != null);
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
