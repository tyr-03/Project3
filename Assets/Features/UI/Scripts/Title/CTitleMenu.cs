using System;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 타이틀 메뉴. 메뉴 선택, 하위 창(설정, 크레딧, 확인 창) 전환, 캠프 이동을 맡는다.
/// 사용 방법
///  - 타이틀 씬의 메뉴 오브젝트에 붙이고 버튼과 하위 창을 인스펙터로 연결한다.
///  - 다른 코드에서 부를 일은 없다. 뒤로가기는 CUIWindow로 받는다.
/// </summary>
public class CTitleMenu : CUIWindow
{
    #region 상수
    private const string QuitMessage = "게임을 종료하시겠습니까?";
    private const string CancelText = "취소";
    private const string CampLoadFailedText = "캠프를 불러올 수 없습니다.";
    private const string NewGameFailedText = "새 게임을 시작할 수 없습니다. 저장 공간과 접근 권한을 확인하세요.";
    #endregion

    #region 인스펙터
    [SerializeField] private CanvasGroup _menuGroup;
    [SerializeField] private Button _resumeButton;
    [SerializeField] private Button _startButton;
    [SerializeField] private Button _settingsButton;
    [SerializeField] private Button _creditsButton;
    [SerializeField] private Button _quitButton;
    [SerializeField] private CSettingsMenu _settingsMenu;
    [SerializeField] private CConfirmDialog _confirmDialog;
    [SerializeField] private CNewGameDialog _newGameDialog;
    [SerializeField] private CCreditsPanel _creditsPanel;
    [SerializeField] private TMP_Text _statusLabel;
    #endregion

    #region 내부 변수
    private const string AwakeningPath = "GL/Awakening";
    private CAwakeningPlayer _awakening;
    private bool _loading;      // 캠프 씬을 불러오는 중인지
    private bool _started;      // Start가 한 번 불렸는지
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_menuGroup == null || _resumeButton == null || _startButton == null || _settingsButton == null
            || _creditsButton == null || _quitButton == null || _settingsMenu == null
            || _confirmDialog == null || _newGameDialog == null || _creditsPanel == null
            || _statusLabel == null)
        {
            Debug.LogError("[TitleMenu] 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        _resumeButton.onClick.AddListener(OnClickResume);
        _startButton.onClick.AddListener(OnClickStart);
        _settingsButton.onClick.AddListener(OnClickSettings);
        _creditsButton.onClick.AddListener(OnClickCredits);
        _quitButton.onClick.AddListener(OnClickQuit);
        #endregion
    }

    private void OnEnable()
    {
        _settingsMenu.OnBackRequested += HandleSettingsClosed;
        _newGameDialog.OnConfirmed += HandleNewGameConfirmed;
        _newGameDialog.OnCancelled += HandleNewGameCancelled;
        _creditsPanel.OnClosed += HandleCreditsClosed;

        if (_started)
        {
            ShowTitle();
        }
    }

    private void Start()
    {
        _started = true;
        ShowTitle();
    }

    private void OnDisable()
    {
        if (_settingsMenu != null)
        {
            _settingsMenu.OnBackRequested -= HandleSettingsClosed;
        }

        if (_newGameDialog != null)
        {
            _newGameDialog.OnConfirmed -= HandleNewGameConfirmed;
            _newGameDialog.OnCancelled -= HandleNewGameCancelled;
        }

        if (_creditsPanel != null)
        {
            _creditsPanel.OnClosed -= HandleCreditsClosed;
        }

        CloseWindow(false);
    }
    #endregion

    /// <summary>
    /// 종료 확인 창을 연다. 캠프로 가는 중이면 아무것도 하지 않는다.
    /// </summary>
    public override bool HandleBack()
    {
        if (!_loading)
        {
            OnClickQuit();
        }

        return true;
    }

    #region 화면 표시
    private void ShowTitle()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SetMenu(true);
        RefreshProgress();
        OpenWindow(_resumeButton.gameObject.activeSelf ? _resumeButton.gameObject : _startButton.gameObject);
    }

    /// <summary>
    /// 진행 기록이 있는지 다시 읽어 [이어하기]를 바꾸고, 기록이 있는지 돌려준다.
    /// </summary>
    private bool RefreshProgress()
    {
        bool hasProgress = false;

        if (CSaveLoadManager.Instance != null)
        {
            hasProgress = CSaveLoadManager.Instance.HasProgress();
        }
        else
        {
            Debug.LogWarning("[TitleMenu] CSaveLoadManager가 없어 진행 기록을 확인할 수 없습니다.", this);
        }

        _resumeButton.gameObject.SetActive(hasProgress);
        _statusLabel.text = string.Empty;
        return hasProgress;
    }

    private void SetMenu(bool visible)
    {
        _menuGroup.alpha = visible ? 1f : 0f;
        _menuGroup.interactable = visible;
        _menuGroup.blocksRaycasts = visible;
    }

    // 하위 창이 닫힌 뒤 메뉴를 다시 보이고 focus 버튼을 선택한다.
    private void Restore(Button focus)
    {
        SetMenu(true);
        SelectNow(focus.gameObject);
    }
    #endregion

    #region 버튼
    private void OnClickResume()
    {
        if (RefreshProgress())
        {
            EnterCamp(false);
        }
        else
        {
            Restore(_startButton);
        }
    }

    private void OnClickStart()
    {
        if (!RefreshProgress())
        {
            EnterCamp(true);
            return;
        }

        _menuGroup.interactable = false;
        _newGameDialog.Open();
    }

    private void OnClickSettings()
    {
        SetMenu(false);
        _settingsMenu.Open();
    }

    private void OnClickCredits()
    {
        SetMenu(false);
        _creditsPanel.Open();
    }

    private void OnClickQuit()
    {
        _menuGroup.interactable = false;
        _confirmDialog.SetTitle(CGameQuit.Title)
            .Open(QuitMessage, CGameQuit.ConfirmText, CGameQuit.CancelText, HandleQuitConfirmed, HandleQuitCancelled);
    }
    #endregion

    #region 하위 창 결과
    private void HandleSettingsClosed()
    {
        _settingsMenu.Close();
        Restore(_settingsButton);
    }

    private void HandleCreditsClosed()
    {
        Restore(_creditsButton);
    }

    private void HandleNewGameCancelled()
    {
        Restore(_startButton);
    }

    private void HandleNewGameConfirmed()
    {
        Restore(_startButton);
        EnterCamp(true);
    }

    private void HandleQuitConfirmed()
    {
        Restore(_quitButton);
        CGameQuit.Quit();
    }

    private void HandleQuitCancelled()
    {
        Restore(_quitButton);
    }
    #endregion

    /// <summary>
    /// 캠프 씬으로 간다. isNewGame이 true면 먼저 저장된 진행 기록을 지운다.
    /// 씬을 불러올 수 없으면 진행 기록은 지우지 않는다.
    /// </summary>
    private void EnterCamp(bool isNewGame)
    {
        if (_loading)
        {
            return;
        }

        // CanStreamedLevelBeLoaded: 빌드 설정에 그 씬이 들어 있는지 확인한다.
        if (CSceneManager.Instance == null || !Application.CanStreamedLevelBeLoaded(ESceneName.Camp.ToString()))
        {
            Debug.LogWarning("[TitleMenu] 캠프 씬을 불러올 수 없습니다. CSceneManager와 빌드 설정을 확인하세요.", this);
            _statusLabel.text = CampLoadFailedText;
            return;
        }

        if (isNewGame)
        {
            _loading = true;
            _menuGroup.interactable = false;
            PlayAwakening().Forget();
            return;
        }

        LoadCamp();
    }

    /// <summary>새 게임에서만 연출 리소스를 준비한다. 이어하기는 바로 캠프로 간다.</summary>
    private async UniTask PlayAwakening()
    {
        ResourceRequest request = Resources.LoadAsync<GameObject>(AwakeningPath);
        await request.WithCancellation(this.GetCancellationTokenOnDestroy());
        if (!isActiveAndEnabled)
        {
            _loading = false;
            return;
        }

        GameObject prefab = request.asset as GameObject;
        if (prefab != null)
        {
            GameObject window = Instantiate(prefab);
            _awakening = window.GetComponent<CAwakeningPlayer>();
            if (_awakening != null && _awakening.Play(CompleteNewGame))
            {
                return;
            }
            Destroy(window);
            _awakening = null;
        }
        Debug.LogWarning("[TitleMenu] 각성 연출을 불러오지 못했습니다.", this);
        CompleteNewGame();
    }

    private void CompleteNewGame()
    {
        bool canLoad = CSceneManager.Instance != null && Application.CanStreamedLevelBeLoaded(ESceneName.Camp.ToString());
        if (!canLoad || !TryDeleteProgress())
        {
            if (_awakening != null)
            {
                _awakening.RestoreMusic();
                _awakening.gameObject.SetActive(false);
                Destroy(_awakening.gameObject);
                _awakening = null;
            }
            _loading = false;
            Restore(_startButton);
            _statusLabel.text = canLoad ? NewGameFailedText : CampLoadFailedText;
            return;
        }

        LoadCamp();
    }

    private void LoadCamp()
    {
        _loading = true;
        _menuGroup.interactable = false;
        CSceneManager.Instance.LoadScene(ESceneName.Camp);
    }

    // 저장 폴더를 지우고 튜토리얼 기록과 전투 설정을 되돌린다. 저장 매니저가 없거나 폴더를 지우지 못하면 false
    private bool TryDeleteProgress()
    {
        if (CSaveLoadManager.Instance == null)
        {
            return false;
        }

        try
        {
            CSaveLoadManager.Instance.DeleteData();
            // 새 게임에서는 튜토리얼과 전투 설정도 처음부터
            CGuideRecord.Clear();
            CCombatSettings.ResetAll();
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[TitleMenu] 저장 폴더 삭제 실패: " + e.Message, this);
            return false;
        }
    }
}
