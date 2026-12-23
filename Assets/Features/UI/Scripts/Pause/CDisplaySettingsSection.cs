using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
- 전체 화면: 켤 때는 바로 적용하고 확인 창을 띄우며, 끌 때는 해상도 선택 후 적용할 때 함께 반영한다.
- 프레임 제한: ‹ › 버튼(또는 값 버튼)으로 고르는 즉시 적용한다. (화면이 깨질 일이 없어서 확인하지 않는다)
- 방향 입력 이동: 토글은 줄 전체 너비라 버튼과 중심이 어긋나서, 자동 이동에 맡기면 토글 두 줄을 건너뛴다.
  그래서 줄 순서대로 직접 지정하고, 막힌 줄은 건너뛴다.
*/
#endregion
/// <summary>
/// 게임 설정의 화면 섹션(해상도, 전체 화면, 수직 동기화, 프레임 제한). 값은 CGameSettings로 바로 적용한다.
/// 사용 방법
///  - GameSettingsPanel 프리팹 안에 있고 확인 창(UIConfirmDialog)을 연결한다. 다른 코드에서 부를 것은 없다.
/// </summary>
public class CDisplaySettingsSection : MonoBehaviour
{
    #region 상수
    // 화면 문구
    private const string UnlimitedText = "무제한";
    private const string FrameRateFormat = "{0} FPS";
    private const string ResolutionFormat = "{0} × {1}";
    private const string VSyncText = "수직 동기화";
    private const string ApplyHintText = "  (눌러서 적용)";
    private const string ConfirmTitle = "화면 설정 변경";
    private const string ConfirmMessage = "변경한 화면 설정을 유지하시겠습니까?";
    private const string ConfirmSub = "<hl>{0}초</hl> 후 이전 설정으로 돌아갑니다.";    // {0} = 남은 초 (확인 창이 채움)
    private const string KeepText = "유지";
    private const string RevertText = "되돌리기";
    private const float ConfirmSeconds = 10.0f;     // 확인 창이 자동으로 되돌리기까지 시간(초)
    #endregion

    #region 인스펙터
    [Header("해상도")]
    [SerializeField] private Button _previousResolutionButton;
    [SerializeField] private Button _nextResolutionButton;
    [SerializeField] private Button _resolutionValueButton;     // 누르면 고른 해상도를 적용한다
    [SerializeField] private TMP_Text _resolutionValue;
    [SerializeField] private Toggle _fullscreenToggle;

    [Header("프레임")]
    [SerializeField] private Toggle _vSyncToggle;
    [SerializeField] private Button _previousFrameRateButton;
    [SerializeField] private Button _nextFrameRateButton;
    [SerializeField] private Button _frameRateValueButton;      // 누르면 다음 값으로 넘어간다
    [SerializeField] private TMP_Text _frameRateValue;

    [Header("이동")]
    [Tooltip("맨 위 줄에서 위로 이동할 때 선택할 버튼 (패널의 닫기 버튼)")]
    [SerializeField] private Button _headerButton;

    [Header("확인 창")]
    [SerializeField] private CConfirmDialog _confirmDialog;
    #endregion

    #region 내부 변수
    // 이 모니터에서 고를 수 있는 해상도 (재사용)
    private readonly List<Vector2Int> _resolutions = new List<Vector2Int>();
    private int _resolutionIndex;       // ‹ ›로 고르고 있는 해상도
    private int _appliedIndex;          // 지금 적용된 해상도
    private bool _pendingFullscreenOff; // 전체 화면 해제 후 해상도 적용 대기 여부

    // 확인 창에서 되돌릴 때 쓸 이전 값
    private Vector2Int _previousResolution;
    private bool _previousFullscreen;
    private int _frameRateIndex;        // CGameSettings.FrameRates 배열에서 지금 고른 번호
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_previousResolutionButton == null || _nextResolutionButton == null || _resolutionValueButton == null
            || _resolutionValue == null || _fullscreenToggle == null || _vSyncToggle == null
            || _previousFrameRateButton == null || _nextFrameRateButton == null || _frameRateValueButton == null || _frameRateValue == null
            || _headerButton == null || _confirmDialog == null)
        {
            Debug.LogError("[DisplaySettingsSection] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        // 자식 UI라 한 번만 등록
        _previousResolutionButton.onClick.AddListener(OnClickPreviousResolution);
        _nextResolutionButton.onClick.AddListener(OnClickNextResolution);
        _resolutionValueButton.onClick.AddListener(OnClickResolutionValue);
        _fullscreenToggle.onValueChanged.AddListener(OnFullscreenChanged);
        _vSyncToggle.onValueChanged.AddListener(OnVSyncChanged);
        _previousFrameRateButton.onClick.AddListener(OnClickPreviousFrameRate);
        _nextFrameRateButton.onClick.AddListener(OnClickNextFrameRate);
        _frameRateValueButton.onClick.AddListener(OnClickNextFrameRate);
        #endregion
    }

    private void OnEnable()
    {
        // 보일 때마다 저장값으로 다시 채움
        LoadValues();
    }
    #endregion

    // 저장값을 UI에 채움
    private void LoadValues()
    {
        _pendingFullscreenOff = false;
        // WithoutNotify: 변경 이벤트 없이 값만 (이벤트가 불리면 확인 창이 뜸)
        _fullscreenToggle.SetIsOnWithoutNotify(CGameSettings.Fullscreen);
        _vSyncToggle.SetIsOnWithoutNotify(CGameSettings.VSync);

        // 저장된 해상도부터 (목록에 없으면 넓이가 가장 가까운 것)
        CGameSettings.GetResolutions(_resolutions);
        _resolutionIndex = _resolutions.IndexOf(CGameSettings.CurrentResolution);

        if (_resolutionIndex < 0)
        {
            _resolutionIndex = CGameSettings.FindNearestResolution(_resolutions, CGameSettings.CurrentResolution);
        }

        // 처음엔 고른 것 = 적용된 것
        _appliedIndex = _resolutionIndex;

        // 저장된 프레임의 배열 번호 (못 찾으면 0번째)
        _frameRateIndex = Mathf.Max(0, Array.IndexOf(CGameSettings.FrameRates, CGameSettings.TargetFrameRate));

        RefreshResolutionRow();
        RefreshFrameRateRow();
    }

    /// <summary>
    /// 전체 화면 토글 변경
    /// </summary>
    private void OnFullscreenChanged(bool isOn)
    {
        // 전체 화면 해제는 해상도를 고른 뒤 적용할 때 함께 반영 (창 크기를 고를 기회를 주려고)
        if (!isOn && CGameSettings.Fullscreen)
        {
            _pendingFullscreenOff = true;
            RefreshResolutionRow();
            return;
        }

        _pendingFullscreenOff = false;

        // 해제를 적용하기 전에 다시 켬: 바뀐 것이 없으므로 대기 표시만 지움
        if (isOn && CGameSettings.Fullscreen)
        {
            RefreshResolutionRow();
            return;
        }

        // 전체 화면 켜기: 되돌릴 값을 기억하고 바로 적용 후 확인 창
        RememberDisplay();
        CGameSettings.SetFullscreen(isOn);
        RefreshResolutionRow();
        OpenConfirm();
    }

    /// <summary>
    /// 수직 동기화 토글 변경. 바로 적용하고 프레임 줄 갱신
    /// </summary>
    private void OnVSyncChanged(bool isOn)
    {
        CGameSettings.SetVSync(isOn);
        RefreshFrameRateRow();
    }

    // 버튼 등록용 (방향 -1 / +1)
    private void OnClickPreviousResolution()
    {
        SelectResolution(-1);
    }

    private void OnClickNextResolution()
    {
        SelectResolution(1);
    }

    private void OnClickPreviousFrameRate()
    {
        SelectFrameRate(-1);
    }

    private void OnClickNextFrameRate()
    {
        SelectFrameRate(1);
    }

    // 앞뒤로 순환하며 고르기만 함 (적용은 값 버튼)
    private void SelectResolution(int direction)
    {
        if (_resolutions.Count == 0)
        {
            return;
        }

        _resolutionIndex = (_resolutionIndex + direction + _resolutions.Count) % _resolutions.Count;
        RefreshResolutionRow();
    }

    // 고른 해상도를 적용하고 유지할지 물음
    private void OnClickResolutionValue()
    {
        // 바뀐 게 없으면 무시
        bool hasResolutionChange = _resolutions.Count > 0 && _resolutionIndex != _appliedIndex;
        if (!hasResolutionChange && !_pendingFullscreenOff)
        {
            return;
        }

        // 되돌리기용으로 지금 값 기억
        RememberDisplay();

        if (_pendingFullscreenOff)
        {
            _pendingFullscreenOff = false;
            CGameSettings.SetFullscreen(false);
        }

        if (_resolutions.Count > 0)
        {
            CGameSettings.SetResolution(_resolutions[_resolutionIndex]);
            _appliedIndex = _resolutionIndex;
        }

        RefreshResolutionRow();
        OpenConfirm();
    }

    /// <summary>
    /// 되돌릴 때 쓸 지금 해상도와 전체 화면 여부를 기억한다.
    /// </summary>
    private void RememberDisplay()
    {
        _previousResolution = CGameSettings.CurrentResolution;
        _previousFullscreen = CGameSettings.Fullscreen;
    }

    /// <summary>
    /// "유지 / 되돌리기" 확인 창을 연다. 시간이 끝나면 되돌린다. (화면이 깨져 버튼을 못 누르는 경우 대비)
    /// </summary>
    private void OpenConfirm()
    {
        _confirmDialog.SetStyle(ConfirmTitle, EConfirmTone.Info).SetSubText(ConfirmSub).Open(ConfirmMessage, KeepText, RevertText, null, RevertDisplay, ConfirmSeconds, false);
    }

    // 이전 해상도와 화면 모드로 되돌림
    private void RevertDisplay()
    {
        _pendingFullscreenOff = false;
        CGameSettings.SetResolution(_previousResolution);
        CGameSettings.SetFullscreen(_previousFullscreen);
        // 패널이 닫혀 있을 수 있어 바로 저장
        CGameSettings.Save();

        // 꺼지는 중이면 UI는 다음에 켜질 때 채움
        if (!isActiveAndEnabled)
        {
            return;
        }

        LoadValues();
    }

    /// <summary>
    /// 프레임 제한을 앞뒤로 옮겨 고르고 바로 적용한다.
    /// </summary>
    private void SelectFrameRate(int direction)
    {
        int count = CGameSettings.FrameRates.Length;
        _frameRateIndex = (_frameRateIndex + direction + count) % count;
        CGameSettings.SetTargetFrameRate(CGameSettings.FrameRates[_frameRateIndex]);
        RefreshFrameRateRow();
    }

    // 해상도 줄 갱신. 전체 화면이면 모니터 해상도를 쓰므로 고르기 버튼을 막음
    private void RefreshResolutionRow()
    {
        // 해제 대기 중이면 창 모드로 봄
        bool isEffectiveFullscreen = CGameSettings.Fullscreen && !_pendingFullscreenOff;

        _previousResolutionButton.interactable = !isEffectiveFullscreen;
        _nextResolutionButton.interactable = !isEffectiveFullscreen;
        _resolutionValueButton.interactable = !isEffectiveFullscreen;
        RefreshNavigation();

        if (isEffectiveFullscreen)
        {
            _resolutionValue.text = FormatResolution(CGameSettings.GetMonitorResolution());
        }
        else if (_resolutions.Count > 0)
        {
            _resolutionValue.text = FormatResolution(_resolutions[_resolutionIndex]);

            // 적용 전이면 안내 문구
            if (_resolutionIndex != _appliedIndex || _pendingFullscreenOff)
            {
                _resolutionValue.text += ApplyHintText;
            }
        }
    }

    // 프레임 줄 갱신. 수직 동기화가 켜져 있으면 프레임 제한을 막음
    private void RefreshFrameRateRow()
    {
        bool isVSync = CGameSettings.VSync;

        _previousFrameRateButton.interactable = !isVSync;
        _nextFrameRateButton.interactable = !isVSync;
        _frameRateValueButton.interactable = !isVSync;
        RefreshNavigation();

        if (isVSync)
        {
            _frameRateValue.text = VSyncText;
            return;
        }

        int frameRate = CGameSettings.FrameRates[_frameRateIndex];
        _frameRateValue.text = frameRate == CGameSettings.UnlimitedFrameRate ? UnlimitedText : string.Format(FrameRateFormat, frameRate);
    }

    /// <summary>
    /// 방향 입력 이동을 줄 순서(해상도, 전체 화면, 수직 동기화, 프레임 제한)대로 지정. 막힌 줄은 건너뜀
    /// </summary>
    private void RefreshNavigation()
    {
        Selectable aboveFullscreen = _resolutionValueButton.interactable ? _resolutionValueButton : _headerButton;
        Selectable belowVSync = _frameRateValueButton.interactable ? _frameRateValueButton : null;

        _previousResolutionButton.navigation = MakeNavigation(_headerButton, _fullscreenToggle, null, _resolutionValueButton);
        _resolutionValueButton.navigation = MakeNavigation(_headerButton, _fullscreenToggle, _previousResolutionButton, _nextResolutionButton);
        _nextResolutionButton.navigation = MakeNavigation(_headerButton, _fullscreenToggle, _resolutionValueButton, null);

        _fullscreenToggle.navigation = MakeNavigation(aboveFullscreen, _vSyncToggle, null, null);
        _vSyncToggle.navigation = MakeNavigation(_fullscreenToggle, belowVSync, null, null);

        _previousFrameRateButton.navigation = MakeNavigation(_vSyncToggle, null, null, _frameRateValueButton);
        _frameRateValueButton.navigation = MakeNavigation(_vSyncToggle, null, _previousFrameRateButton, _nextFrameRateButton);
        _nextFrameRateButton.navigation = MakeNavigation(_vSyncToggle, null, _frameRateValueButton, null);
    }

    private static Navigation MakeNavigation(Selectable up, Selectable down, Selectable left, Selectable right)
    {
        Navigation navigation = new Navigation();
        navigation.mode = Navigation.Mode.Explicit;
        navigation.selectOnUp = up;
        navigation.selectOnDown = down;
        navigation.selectOnLeft = left;
        navigation.selectOnRight = right;
        return navigation;
    }

    /// <summary>
    /// 해상도를 "1920 × 1080" 형태로
    /// </summary>
    private static string FormatResolution(Vector2Int resolution)
    {
        return string.Format(ResolutionFormat, resolution.x, resolution.y);
    }
}
