using System;
using UnityEngine;
using UnityEngine.UI;

#region 상세 설명
/*
[설정 화면 흐름을 일시정지 메뉴에서 떼어 낸 이유]
오디오, 화면, 조작 설정은 전투 메뉴에서도, 캠프, 타이틀에서도 똑같이 열린다.
분류를 오가고 뒤로가기로 나가는 흐름을 메뉴마다 따로 쓰면 같은 코드가 복사되므로, 흐름만 이 부품에 모았다.

[분류 열]
- 캠프, 타이틀: 이 프리팹 안의 열(_ownColumn: 돌아가기 / 오디오 / 화면 / 조작)을 켠다. Open()으로 연다.
- 전투: 메뉴 열에 오디오, 화면, 조작이 이미 있다. 그 버튼들을 연결하고 _ownColumn과 _backButton은 비운다.
  버튼을 누르면 스스로 열리고, OnSectionOpened로 전투 메뉴에 알린다.

- 열려 있는 동안 CBackKeyStack에 올라가 뒤로가기를 받는다. (일시정지 메뉴보다 위)
  캠프, 타이틀은 고르고 있던 항목 → 분류 열 → 나가기(OnBackRequested) 순서. 우클릭은 바로 나간다.
  전투는 분류 열이 메뉴 쪽에 있어 바로 나간다. 메뉴가 들어갔던 줄을 다시 선택한다.
- 설정 패널의 확인 창(해상도 확인 등)은 열릴 때 그 위에 올라가 먼저 뒤로가기를 받는다.
- 튜토리얼 줄은 캠프와 전투에만 있다. 타이틀에서는 _tutorialButton을 비우고 줄을 꺼 둔다.
- 전투 설정(자동 진행)은 전투에서만 쓰므로 여기에 넣지 않고 CPauseMenu가 직접 연다.
*/
#endregion
/// <summary>
/// 오디오, 화면, 조작, 튜토리얼 설정 사이 이동과 뒤로가기를 맡는 공용 설정 화면 (전투 메뉴, 캠프, 타이틀에서 같이 사용)
/// 사용 방법
///  - UISettingsBundle 프리팹의 루트에 있다. 캠프, 타이틀은 Open()으로 열고 Close()로 닫는다.
///  - 설정에서 나가면 OnBackRequested, 분류 하나가 열리면 OnSectionOpened로 알린다.
/// </summary>
public class CSettingsMenu : CUIWindow
{
    #region 인스펙터
    [Header("오른쪽 패널")]
    [SerializeField] private CGameSettingsPanel _gameSettingsPanel;
    [SerializeField] private CKeyBindingPanel _keyBindingPanel;
    [SerializeField] private CGuideTopicPanel _tutorialPanel;
    [SerializeField] private CConfirmDialog _confirmDialog;     // 화면 설정 변경, 입력 초기화 확인 창

    [Header("분류 열 (전투는 메뉴 열의 것을 연결)")]
    [SerializeField] private CMenuColumn _column;
    [SerializeField] private Button _audioButton;
    [SerializeField] private Button _displayButton;
    [SerializeField] private Button _keyBindingButton;
    [Tooltip("타이틀에서는 비워 둔다")]
    [SerializeField] private Button _tutorialButton;

    [Header("이 프리팹의 열 (전투에서는 비워 둔다)")]
    [SerializeField] private GameObject _ownColumn;
    [SerializeField] private Button _backButton;    // 돌아가기 줄
    #endregion

    #region 이벤트
    // 설정에서 나가 이전 메뉴로 돌아갈 때
    public event Action OnBackRequested;
    // 분류 하나가 열릴 때 (전투 메뉴가 다른 화면을 닫음)
    public event Action OnSectionOpened;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        // _ownColumn, _backButton은 전투에서, _tutorialButton은 타이틀에서 비워 두어 제외
        if (_gameSettingsPanel == null || _keyBindingPanel == null || _tutorialPanel == null || _confirmDialog == null || _column == null
            || _audioButton == null || _displayButton == null || _keyBindingButton == null)
        {
            Debug.LogError("[SettingsMenu] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        // 같은 UI 안의 버튼이라 한 번만 등록
        _audioButton.onClick.AddListener(OnClickAudio);
        _displayButton.onClick.AddListener(OnClickDisplay);
        _keyBindingButton.onClick.AddListener(OnClickKeyBinding);

        if (_tutorialButton != null)
        {
            _tutorialButton.onClick.AddListener(OnClickTutorial);
        }

        if (_backButton != null)
        {
            _backButton.onClick.AddListener(OnClickBack);
        }
        #endregion
    }

    private void OnDisable()
    {
        // 열린 채로 꺼지면 뒤로가기 목록에서 빠지도록
        Close();
    }
    #endregion

    /// <summary>
    /// 설정 화면을 연다. 항상 오디오부터 보여 준다.
    /// </summary>
    public void Open()
    {
        OnClickAudio();
    }

    /// <summary>
    /// 설정 화면을 닫는다. 알림은 보내지 않는다. (부른 쪽이 이미 다음 화면을 알고 있음)
    /// </summary>
    public void Close()
    {
        // 확인 창이 떠 있으면 취소로 닫음 (열린 채로 부모가 꺼지면 다음에 열 때 다시 보임)
        if (_confirmDialog.IsOpen)
        {
            _confirmDialog.Cancel();
        }

        CloseSections();

        if (_ownColumn != null)
        {
            _ownColumn.SetActive(false);
        }

        CloseWindow(false);
    }

    /// <summary>
    /// 뒤로가기. 분류 열이 이 화면에 있으면 열로 먼저 돌아가고, 아니면 설정에서 나간다.
    /// </summary>
    public override bool HandleBack()
    {
        if (!IsOpen)
        {
            return false;
        }

        // 1. 항목을 고르고 있으면 분류 열로
        // 전투의 분류 열은 이 창 밖이라 선택을 옮겨도 CSelectOnNavigate가 되돌리므로 건너뛴다
        if (_ownColumn != null && _column.StepBack())
        {
            return true;
        }

        // 2. 더 돌아갈 곳이 없으면 설정에서 나감
        ExitSettings();
        return true;
    }

    // 돌아가기 줄은 바로 나감
    private void OnClickBack()
    {
        ExitSettings();
    }

    // 설정에서 나가고 이전 메뉴에 알림
    private void ExitSettings()
    {
        Close();
        OnBackRequested?.Invoke();
    }

    private void OnClickAudio()
    {
        BeginSection(_audioButton);
        CloseSections();
        _gameSettingsPanel.OpenAudio();
    }

    private void OnClickDisplay()
    {
        BeginSection(_displayButton);
        CloseSections();
        _gameSettingsPanel.OpenDisplay();
    }

    private void OnClickKeyBinding()
    {
        BeginSection(_keyBindingButton);
        CloseSections();
        _keyBindingPanel.Open();
    }

    private void OnClickTutorial()
    {
        BeginSection(_tutorialButton);
        CloseSections();
        _tutorialPanel.Open();
    }

    // 오른쪽 패널을 모두 끈다. 같은 분류를 다시 열 때도 껐다 켜야 패널의 CSelectOnEnable이 첫 버튼을 다시 선택함
    private void CloseSections()
    {
        _gameSettingsPanel.Close();
        _keyBindingPanel.Close();
        _tutorialPanel.Close();
    }

    // 분류를 열기 전에 공통으로 할 일
    private void BeginSection(Button button)
    {
        // 뒤로가기 목록에 올림. 이미 열려 있으면 아무 일도 없음
        // 첫 선택은 각 패널의 CSelectOnEnable, 닫은 뒤 선택은 부른 쪽이 정함
        OpenWindow(null);

        if (_ownColumn != null)
        {
            _ownColumn.SetActive(true);
        }

        // 전투 메뉴가 다른 화면을 먼저 닫은 뒤 들어간 줄을 표시
        OnSectionOpened?.Invoke();
        _column.SetCurrent(button);
    }
}
