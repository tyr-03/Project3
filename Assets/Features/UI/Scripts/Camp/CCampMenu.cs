using UnityEngine;
using UnityEngine.UI;

#region 상세 설명
/*
[전투 일시정지 메뉴(CPauseMenu)와 다른 점]
캠프는 전투처럼 멈출 게임 진행이 없으므로 "일시정지"도, 가운데 메뉴 창도 없다.
왼쪽 구역 목록(CSideMenu, 메뉴 키로 접고 폄)의 맨 아래 두 줄이 메뉴 역할을 한다.
같은 것은 설정 화면이다. 게임 설정 · 키 설정은 공용 CSettingsMenu를 그대로 쓴다.

- [게임 설정] 줄 → 설정 화면, [게임 종료] 줄 → 확인 창. 둘 다 닫히면 바로 목록으로 돌아온다.
- 열려 있는 동안 CBackKeyStack에 올라간다. 설정 화면과 확인 창은 그 위에 올라가 뒤로가기를 먼저 받는다.
- 열린 동안 캠프 화면 UI(왼쪽 구역 목록 등)를 _blockWhileOpen으로 막는다.
  막지 않으면 패드 방향키가 창 밖의 목록으로 빠져나갈 수 있다. 닫을 때는 열기 전 선택(누른 줄)으로 되돌려 패드 조작이 이어지게 한다.
- 3D 구역은 어두운 배경(_overlay)이 화면 전체를 덮어 마우스가 닿지 않는다.
  설정 화면과 확인 창은 _overlay의 자식이라, 둘 중 하나를 열 때 _overlay를 먼저 켠다.
*/
#endregion
/// <summary>
/// 캠프 구역 목록의 [게임 설정] · [게임 종료] 줄을 눌렀을 때 설정 화면과 종료 확인 창을 연다. 게임을 멈추지는 않는다.
/// 사용 방법
///  - CampMenuUI 프리팹에 있다. _settingsButton과 _quitButton은 구역 목록의 줄이라 CampUI 프리팹에서 연결한다.
///  - 캠프 화면 UI의 CUIBlocker를 _blockWhileOpen에 연결한다. (없어도 동작)
/// </summary>
public class CCampMenu : CUIWindow
{
    #region 인스펙터
    [Header("창")]
    [SerializeField] private GameObject _overlay;          // 창 뒤를 어둡게 덮는 배경 (설정 화면·확인 창의 부모)
    [SerializeField] private CSettingsMenu _settingsMenu;   // 게임 설정 · 키 설정 (전투와 공용)
    [SerializeField] private CConfirmDialog _confirmDialog;

    [Header("구역 목록의 줄")]
    [SerializeField] private Button _settingsButton;
    [SerializeField] private Button _quitButton;

    [Header("열린 동안 막을 캠프 화면 UI (없어도 된다)")]
    [SerializeField] private CUIBlocker _blockWhileOpen;
    [Tooltip("설정을 보는 동안 감출 캠프 화면 UI. 없어도 된다")]
    [SerializeField] private CanvasGroup _hubGroup;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        // _blockWhileOpen, _hubGroup은 없어도 되어 제외
        if (_overlay == null || _settingsMenu == null || _confirmDialog == null
            || _settingsButton == null || _quitButton == null)
        {
            Debug.LogError("[CampMenu] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        // 같은 캠프 UI 안의 버튼·창이라 처음 한 번만 등록
        _settingsButton.onClick.AddListener(OnClickSettings);
        _quitButton.onClick.AddListener(OnClickQuit);

        _settingsMenu.OnBackRequested += HandleBackRequested;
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

    // [게임 설정] 줄을 눌렀을 때
    private void OnClickSettings()
    {
        if (Open())
        {
            SetHubVisible(false);
            _settingsMenu.Open();
        }
    }

    // [게임 종료] 줄을 눌렀을 때
    private void OnClickQuit()
    {
        if (Open())
        {
            _confirmDialog.SetStyle(CGameQuit.Title, EConfirmTone.Danger)
                .Open(string.Empty, CGameQuit.ConfirmText, CGameQuit.CancelText, CGameQuit.Quit, Close);
        }
    }

    /// <summary>
    /// 설정 화면이나 확인 창을 띄울 준비를 한다. (선택 기억, 목록 막기, 어두운 배경 켜기)
    /// </summary>
    /// <returns>새로 열렸으면 true, 이미 열려 있었으면 false</returns>
    private bool Open()
    {
        // 닫을 때 되돌릴 선택(누른 줄)을 기억하고 뒤로가기 목록에 올림. 첫 선택은 설정 화면·확인 창이 정함
        if (!OpenWindow(null))
        {
            return false;
        }

        SetBlocked(true);
        _overlay.SetActive(true);
        return true;
    }

    // OnBackRequested 이벤트를 받았을 때
    private void HandleBackRequested()
    {
        Close();
    }

    /// <summary>
    /// 설정·확인 창을 닫고 목록으로 돌아간다. 열려 있지 않으면 아무것도 하지 않는다.
    /// </summary>
    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        // 확인 창이 떠 있으면 취소로 닫음. 종료 확인 창의 취소는 이 함수를 다시 부르므로 거기서 끝난다
        if (_confirmDialog.IsOpen)
        {
            _confirmDialog.Cancel();

            if (!IsOpen)
            {
                return;
            }
        }

        _settingsMenu.Close();
        _overlay.SetActive(false);

        SetBlocked(false);
        SetHubVisible(true);

        // 패드로 계속 조작할 수 있게, 열기 전에 선택돼 있던 줄로 되돌림
        CloseWindow(true);
    }

    /// <summary>
    /// 뒤로가기. 창을 닫고 목록으로 돌아간다. (설정 화면·확인 창은 위에서 먼저 받음)
    /// </summary>
    public override bool HandleBack()
    {
        return CloseOnBack(Close);
    }

    // 설정 화면 뒤로 캠프 화면 UI가 겹쳐 보이지 않게 감춤
    private void SetHubVisible(bool isVisible)
    {
        if (_hubGroup != null)
        {
            _hubGroup.alpha = isVisible ? 1.0f : 0.0f;
        }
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
