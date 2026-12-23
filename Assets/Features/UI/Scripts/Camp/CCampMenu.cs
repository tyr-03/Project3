using UnityEngine;
using UnityEngine.UI;

#region 상세 설명
/*
[전투 일시정지 메뉴(CPauseMenu)와 다른 점]
캠프는 전투처럼 멈출 게임 진행이 없으므로 "일시정지"가 아니라 메뉴 창만 연다.
그래서 일시정지 상태(OnPauseChanged)·전투 입력 막기·전투 설정·캠프 복귀는 없다.
같은 것은 설정 화면이다. 게임 설정 · 키 설정은 공용 CSettingsMenu를 그대로 쓴다.

- 메뉴 입력(Menu/Pause)은 캠프에서 왼쪽 구역 목록(CSideMenu)을 접고 편다. 이 창은 목록의 "메뉴" 줄(_openButtons)로만 열린다.
  (전투의 메뉴 키 = 일시정지 창, 캠프의 메뉴 키 = 왼쪽 목록. 키 설정의 "메뉴" 한 줄이 둘 다 바꾼다)
- 화면은 닫힘 / 메뉴 / 설정 세 가지뿐이라 enum 대신 메뉴 패널과 설정 화면을 직접 켜고 끈다.
- 열려 있는 동안 CBackKeyStack에 올라가 뒤로가기를 받는다. 설정 화면과 확인 창은 그 위에 올라가 먼저 받는다.
- 메뉴가 열린 동안 캠프 화면 UI(왼쪽 구역 목록 등)를 _blockWhileOpen으로 막는다.
  막지 않으면 패드 방향키가 메뉴 밖의 목록으로 빠져나갈 수 있다. 닫을 때는 열기 전 선택으로 되돌려 패드 조작이 이어지게 한다.
- 3D 구역은 어두운 배경(_overlay)이 화면 전체를 덮어 마우스가 닿지 않는다.
*/
#endregion
/// <summary>
/// 캠프 화면 가운데에 뜨는 메뉴 창 (계속하기 · 설정 · 게임 종료). 게임을 멈추지는 않는다.
/// 사용 방법
///  - CampMenuUI 프리팹에 있다. _openButtons(구역 목록의 메뉴 줄, 씬에서 연결)로 열린다. 코드에서는 Open() / Close()
///  - 캠프 씬에서는 _blockWhileOpen에 캠프 화면 UI의 CUIBlocker를 연결한다. (없어도 동작)
/// </summary>
public class CCampMenu : CUIWindow
{
    #region 상수
    private const string QuitTitle = "게임 종료";
    private const string QuitMessage = "게임을 종료하시겠습니까?";
    private const string QuitConfirmText = "종료";
    private const string QuitCancelText = "취소";
    #endregion

    #region 인스펙터
    [Header("패널")]
    [SerializeField] private GameObject _overlay;          // 메뉴 뒤를 어둡게 덮는 배경
    [SerializeField] private GameObject _menuPanel;
    [SerializeField] private CSettingsMenu _settingsMenu;   // 게임 설정 · 키 설정 (전투와 공용)
    [SerializeField] private CConfirmDialog _confirmDialog;

    [Header("메뉴 버튼")]
    [Tooltip("메뉴를 여는 버튼들 (왼쪽 구역 목록의 메뉴 줄 등). 비어 있어도 된다")]
    [SerializeField] private Button[] _openButtons;
    [SerializeField] private Button _closeButton;
    [SerializeField] private Button _resumeButton;
    [SerializeField] private Button _settingsButton;
    [SerializeField] private Button _quitButton;

    [Header("열린 동안 막을 캠프 화면 UI (없어도 된다)")]
    [SerializeField] private CUIBlocker _blockWhileOpen;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        // _openButtons, _blockWhileOpen은 없어도 되어 제외
        if (_overlay == null || _menuPanel == null || _settingsMenu == null || _confirmDialog == null
            || _closeButton == null || _resumeButton == null || _settingsButton == null || _quitButton == null)
        {
            Debug.LogError("[CampMenu] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        // 자식 버튼·패널이라 처음 한 번만 등록
        for (int i = 0; i < _openButtons.Length; i++)
        {
            if (_openButtons[i] != null)
            {
                _openButtons[i].onClick.AddListener(OnClickOpen);
            }
        }

        _closeButton.onClick.AddListener(OnClickClose);
        _resumeButton.onClick.AddListener(OnClickClose);
        _settingsButton.onClick.AddListener(OnClickSettings);
        _quitButton.onClick.AddListener(OnClickQuit);

        _settingsMenu.OnBackRequested += HandleBackRequested;
        _settingsMenu.OnCloseRequested += HandleCloseRequested;
        #endregion
    }

    private void OnEnable()
    {
        _overlay.SetActive(false);
    }

    private void OnDisable()
    {
        Close();
    }
    #endregion

    /// <summary>
    /// 메뉴를 연다. 이미 열려 있으면 아무것도 하지 않는다.
    /// </summary>
    public void Open()
    {
        // 닫을 때 되돌릴 선택(캠프 구역 목록 줄 등)을 기억하고 뒤로가기 목록에 올림. 첫 선택은 메뉴 패널의 CSelectOnEnable
        if (!OpenWindow(null))
        {
            return;
        }

        SetBlocked(true);
        ShowMenu();
    }

    // 버튼을 눌렀을 때
    private void OnClickClose()
    {
        Close();
    }

    // OnCloseRequested 이벤트를 받았을 때
    private void HandleCloseRequested()
    {
        Close();
    }

    /// <summary>
    /// 설정·확인 창까지 모두 닫는다. 열려 있지 않으면 아무것도 하지 않는다.
    /// </summary>
    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        // 종료 확인 창이 떠 있으면 취소로 닫음
        if (_confirmDialog.IsOpen)
        {
            _confirmDialog.Cancel();
        }

        _settingsMenu.Close();
        _menuPanel.SetActive(false);
        _overlay.SetActive(false);

        SetBlocked(false);

        // 패드로 계속 조작할 수 있게, 열기 전에 선택돼 있던 캠프 UI로 되돌림
        CloseWindow(true);
    }

    /// <summary>
    /// 뒤로가기. 메뉴에서 누르면 닫는다. (설정 화면·확인 창은 위에서 먼저 받음)
    /// </summary>
    public override bool HandleBack()
    {
        return CloseOnBack(Close);
    }

    // 메뉴 버튼 (구역 목록의 메뉴 줄)
    private void OnClickOpen()
    {
        if (IsOpen)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    // OnBackRequested 이벤트를 받았을 때
    private void HandleBackRequested()
    {
        ShowMenu();
    }

    private void ShowMenu()
    {
        _overlay.SetActive(true);
        _menuPanel.SetActive(true);
    }

    // 설정 화면은 메뉴 패널 자리에 뜸
    private void OnClickSettings()
    {
        _menuPanel.SetActive(false);
        _settingsMenu.Open();
    }

    private void OnClickQuit()
    {
        _confirmDialog.SetStyle(QuitTitle, EConfirmTone.Danger).Open(QuitMessage, QuitConfirmText, QuitCancelText, QuitGame, null);
    }

    private void QuitGame()
    {
        Debug.Log("[CampMenu] 게임 종료");
        Application.Quit();
    }

    /// <summary>
    /// 캠프 화면 UI 막기를 켜고 끈다. (뒤로가기 목록은 CUIWindow가 맡음)
    /// </summary>
    private void SetBlocked(bool isBlocked)
    {
        // 강화 화면 등 다른 창도 같은 목록을 막을 수 있어 막는 쪽 목록으로 관리 (CUIBlocker)
        if (_blockWhileOpen != null)
        {
            if (isBlocked)
            {
                _blockWhileOpen.AddBlock(this);
            }
            else
            {
                _blockWhileOpen.RemoveBlock(this);
            }
        }
    }
}
