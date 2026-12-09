using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 전투 중 일시정지 메뉴. 일시정지 상태와 어떤 패널을 보여 줄지(화면 전환)만 담당한다.
/// - 각 패널은 자기 버튼과 값 처리를 맡고, 뒤로가기·닫기 같은 요청을 이벤트로 알린다.
/// - 처음 선택할 버튼은 각 패널의 CSelectOnEnable이 정한다.
/// - 확인 창(_confirmDialog)이 열려 있으면 뒤로가기는 창의 취소로 처리한다.
/// </summary>
public class CPauseMenu : MonoBehaviour
{
    private enum EPauseView
    {
        Closed,
        Menu,
        GameSettings,
        KeyBinding,
        CombatSettings,
        CampConfirm
    }

    #region 싱글톤
    public static CPauseMenu Instance { get; private set; }
    #endregion

    #region 인스펙터
    [Header("패널")]
    [SerializeField] private GameObject _pauseOverlay;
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
    private EPauseView _view = EPauseView.Closed;
    private bool _isPaused;
    private bool _isStarted;
    #endregion

    #region 프로퍼티
    public bool IsPaused => _isPaused;
    #endregion

    #region 이벤트
    public event Action<bool> OnPauseChanged;

    /// <summary>
    /// TODO: 게임 진행 시스템이 이 이벤트를 구독하면 캠프 복귀가 동작한다. 구독자가 없으면 복귀 버튼을 막는다.
    /// </summary>
    public event Action OnCampReturnRequested;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Debug.LogWarning("[PauseMenu] 일시정지 메뉴가 이미 있어 중복된 오브젝트를 제거합니다.", this);
            enabled = false;
            Destroy(gameObject);
            return;
        }

        Instance = this;

        #region NullCheck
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
        // 메뉴 버튼과 자식 패널은 이 메뉴와 수명이 같으므로 처음 한 번만 등록한다.
        if (_pauseOpenButton != null)
        {
            _pauseOpenButton.onClick.AddListener(TogglePause);
        }

        _pauseCloseButton.onClick.AddListener(ClosePause);
        _resumeButton.onClick.AddListener(ClosePause);
        _openGameSettingsButton.onClick.AddListener(OnOpenGameSettingsClicked);
        _openCombatSettingsButton.onClick.AddListener(OnOpenCombatSettingsClicked);
        _openCampConfirmButton.onClick.AddListener(OnOpenCampConfirmClicked);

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
        _isStarted = true;
        SubscribeInput();
    }

    private void OnEnable()
    {
        // 입력 핸들러의 Awake보다 먼저 호출될 수 있으므로 Start 이후에만 구독한다.
        if (_isStarted)
        {
            SubscribeInput();
        }

        ShowView(EPauseView.Closed);
    }

    private void OnDisable()
    {
        UnsubscribeInput();

        // 일시정지 중에 비활성화되면 일시정지를 풀어 게임이 멈춰 있지 않게 한다.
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

    public void OpenPause()
    {
        if (_isPaused)
        {
            return;
        }

        SetPaused(true);
        ShowView(EPauseView.Menu);
    }

    public void ClosePause()
    {
        if (!_isPaused)
        {
            return;
        }

        ShowView(EPauseView.Closed);

        // 선택을 먼저 비운다. 일시정지 해제 이벤트를 받은 쪽(예: 승리 확인 창)이 자기 버튼을 선택할 수 있게 한다.
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

        SetPaused(false);
    }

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

    // Back 입력은 메뉴 안에서만 뒤로가기로 쓴다. 메뉴가 닫혀 있으면 무시한다.
    private void OnBackInput()
    {
        // 확인 창이 열려 있으면 창을 먼저 취소한다.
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
                // 섹션을 보고 있으면 패널 안에서 분류 화면으로 돌아간다.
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

    private void OnCampReturn()
    {
        OnCampReturnRequested?.Invoke();
        ClosePause();
    }

    // 패널의 표시 여부는 여기서만 바꾼다. 일시정지 상태는 바꾸지 않는다.
    // 선택이 자연스럽게 넘어가도록 지금 패널을 먼저 끄고 새 패널을 켠다.
    private void ShowView(EPauseView view)
    {
        _view = view;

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

        // 캠프 확인 창은 메뉴 위에 뜨므로 메뉴를 함께 보여 준다.
        _menuPanel.SetActive(view == EPauseView.Menu || view == EPauseView.CampConfirm);
        _pauseOverlay.SetActive(view != EPauseView.Closed);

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
                _campConfirmPanel.Open(OnCampReturnRequested != null);
                break;
        }
    }

    private void SetPaused(bool isPaused)
    {
        if (_isPaused == isPaused)
        {
            return;
        }

        _isPaused = isPaused;

        // 메뉴가 열려 있는 동안에는 전투 입력(AUTO, 배속, 스킬 등)을 꺼서 메뉴 조작과 겹치지 않게 한다.
        var combatInput = CCombatInputHandler.Instance;

        if (combatInput != null)
        {
            combatInput.SetInputEnabled(!isPaused);
        }

        OnPauseChanged?.Invoke(isPaused);
    }
}
