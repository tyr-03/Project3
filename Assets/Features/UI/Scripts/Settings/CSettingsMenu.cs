using System;
using UnityEngine;

#region 상세 설명
/*
[설정 화면 흐름을 일시정지 메뉴에서 떼어 낸 이유]
게임 설정(오디오·화면)과 키 설정은 전투 일시정지에서도, 캠프 일시정지에서도 똑같이 열린다.
"게임 설정 → 키 설정 → 뒤로 → 게임 설정 → 뒤로 → 나가기" 흐름을 일시정지 메뉴마다 따로 쓰면
같은 코드가 복사되므로, 흐름만 이 부품에 모았다.
그래서 일시정지 메뉴는 Open()으로 열고, 나갔다는 알림(OnBackRequested)만 받으면 된다.

- 열려 있는 동안 CBackKeyStack에 올라가 뒤로가기를 받는다. (일시정지 메뉴보다 위)
  키 설정 → 게임 설정, 게임 설정의 섹션 → 분류 화면, 분류 화면 → 나가기(OnBackRequested) 순서
- 설정 패널의 확인 창(해상도 확인 등)은 열릴 때 그 위에 올라가 먼저 뒤로가기를 받는다.
- 전투 설정(자동 진행)은 전투에서만 쓰므로 여기에 넣지 않고 CPauseMenu가 직접 연다.
*/
#endregion
/// <summary>
/// 게임 설정 · 키 설정 패널 사이 이동과 뒤로가기를 맡는 공용 설정 화면 (전투·캠프 일시정지에서 같이 사용)
/// 사용 방법
///  - 일시정지 UI에 붙이고 GameSettingsPanel, KeyBindingPanel 프리팹을 연결한다. (패널의 확인 창도 같은 UI 안에 둔다)
///  - Open()으로 열고 Close()로 닫는다. 설정에서 나가면 OnBackRequested, 닫기(X)를 누르면 OnCloseRequested로 알린다.
/// </summary>
public class CSettingsMenu : CUIWindow
{
    #region 인스펙터
    [SerializeField] private CGameSettingsPanel _gameSettingsPanel;
    [SerializeField] private CKeyBindingPanel _keyBindingPanel;
    #endregion

    #region 이벤트
    // 설정에서 나가 이전 메뉴로 돌아갈 때
    public event Action OnBackRequested;
    // 닫기(X)를 눌러 일시정지 전체를 닫을 때
    public event Action OnCloseRequested;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_gameSettingsPanel == null || _keyBindingPanel == null)
        {
            Debug.LogError("[SettingsMenu] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        // 자식 패널이라 한 번만 등록
        _gameSettingsPanel.OnBackRequested += HandleBackRequested;
        _gameSettingsPanel.OnCloseRequested += HandleCloseRequested;
        _gameSettingsPanel.OnKeyBindingRequested += HandleKeyBindingRequested;
        _keyBindingPanel.OnBackRequested += HandleKeyBindingBackRequested;
        #endregion
    }

    private void OnDisable()
    {
        // 열린 채로 꺼지면 뒤로가기 목록에서 빠지도록
        Close();
    }
    #endregion

    /// <summary>
    /// 설정 화면을 연다. 항상 게임 설정(분류 화면)부터 보여 준다.
    /// </summary>
    public void Open()
    {
        // 뒤로가기 목록에 올림. 첫 선택은 패널의 CSelectOnEnable, 닫은 뒤 선택은 부른 쪽(일시정지·캠프 메뉴)이 정함
        OpenWindow(null);
        ShowGameSettings();
    }

    /// <summary>
    /// 설정 화면을 닫는다. 알림은 보내지 않는다. (부른 쪽이 이미 다음 화면을 알고 있음)
    /// </summary>
    public void Close()
    {
        _keyBindingPanel.Close();
        _gameSettingsPanel.Close();
        CloseWindow(false);
    }

    /// <summary>
    /// 뒤로가기. 키 설정 → 게임 설정 → 분류 화면 → 나가기 순서로 한 단계 돌아간다.
    /// </summary>
    public override bool HandleBack()
    {
        if (!IsOpen)
        {
            return false;
        }

        // 1. 키 설정을 보고 있으면 게임 설정으로
        if (_keyBindingPanel.gameObject.activeSelf)
        {
            ShowGameSettings();
            return true;
        }

        // 2. 게임 설정의 섹션을 보고 있으면 분류 화면으로 (패널 안에서 처리하면 true)
        if (_gameSettingsPanel.Back())
        {
            return true;
        }

        // 3. 더 돌아갈 곳이 없으면 설정에서 나감
        ExitSettings();
        return true;
    }

    // OnBackRequested 이벤트를 받았을 때
    private void HandleBackRequested()
    {
        ExitSettings();
    }

    // 설정에서 나가고 이전 메뉴에 알림
    private void ExitSettings()
    {
        Close();
        OnBackRequested?.Invoke();
    }

    private void HandleCloseRequested()
    {
        OnCloseRequested?.Invoke();
    }

    // OnBackRequested 이벤트를 받았을 때
    private void HandleKeyBindingBackRequested()
    {
        ShowGameSettings();
    }

    // 지금 패널을 먼저 꺼야 새 패널의 CSelectOnEnable이 선택을 가져감
    private void ShowGameSettings()
    {
        _keyBindingPanel.Close();
        _gameSettingsPanel.Open();
    }

    private void HandleKeyBindingRequested()
    {
        _gameSettingsPanel.Close();
        _keyBindingPanel.Open();
    }
}
