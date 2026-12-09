using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 게임 설정의 화면 섹션. 해상도, 전체 화면, 수직 동기화, 프레임 제한을 담당한다.
/// - 해상도: ‹ ›로 고르고 값 버튼을 눌러 적용한다. 적용 후 확인 창에서 유지하지 않으면(시간 초과 포함) 되돌린다.
/// - 전체 화면: 켤 때는 바로 적용하고 확인 창을 띄우며, 끌 때는 해상도 선택 후 적용할 때 함께 반영한다.
/// - 프레임 제한: ‹ › 버튼(또는 값 버튼)으로 고르는 즉시 적용한다. (화면이 깨질 일이 없어서 확인하지 않는다)
/// </summary>
public class CDisplaySettingsSection : MonoBehaviour
{
    #region 상수
    private const string UnlimitedText = "무제한";
    private const string VSyncText = "수직 동기화";
    private const string ApplyHintText = "  (눌러서 적용)";
    private const string ConfirmMessage = "변경한 화면 설정을 유지하시겠습니까?";
    private const string KeepText = "유지";
    private const string RevertText = "되돌리기";
    private const float ConfirmSeconds = 10.0f;
    #endregion

    #region 인스펙터
    [Header("해상도")]
    [SerializeField] private Button _previousResolutionButton;
    [SerializeField] private Button _nextResolutionButton;
    [SerializeField] private Button _resolutionValueButton;
    [SerializeField] private TMP_Text _resolutionValue;
    [SerializeField] private Toggle _fullscreenToggle;

    [Header("프레임")]
    [SerializeField] private Toggle _vSyncToggle;
    [SerializeField] private Button _previousFrameRateButton;
    [SerializeField] private Button _nextFrameRateButton;
    [SerializeField] private Button _frameRateValueButton;
    [SerializeField] private TMP_Text _frameRateValue;

    [Header("확인 창")]
    [SerializeField] private CConfirmDialog _confirmDialog;
    #endregion

    #region 내부 변수
    private readonly List<Vector2Int> _resolutions = new List<Vector2Int>();
    private int _resolutionIndex;       // ‹ ›로 고르고 있는 해상도
    private int _appliedIndex;          // 지금 적용된 해상도
    private bool _pendingFullscreenOff; // 전체 화면 해제 후 해상도 적용 대기 여부

    // 확인 창에서 되돌릴 때 쓸 이전 값
    private Vector2Int _previousResolution;
    private bool _previousFullscreen;
    private int _frameRateIndex;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_previousResolutionButton == null || _nextResolutionButton == null || _resolutionValueButton == null
            || _resolutionValue == null || _fullscreenToggle == null || _vSyncToggle == null
            || _previousFrameRateButton == null || _nextFrameRateButton == null || _frameRateValueButton == null || _frameRateValue == null
            || _confirmDialog == null)
        {
            Debug.LogError("[DisplaySettingsSection] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        _previousResolutionButton.onClick.AddListener(OnPreviousResolutionClicked);
        _nextResolutionButton.onClick.AddListener(OnNextResolutionClicked);
        _resolutionValueButton.onClick.AddListener(ApplyResolution);
        _fullscreenToggle.onValueChanged.AddListener(OnFullscreenChanged);
        _vSyncToggle.onValueChanged.AddListener(OnVSyncChanged);
        _previousFrameRateButton.onClick.AddListener(OnPreviousFrameRateClicked);
        _nextFrameRateButton.onClick.AddListener(OnNextFrameRateClicked);
        _frameRateValueButton.onClick.AddListener(OnNextFrameRateClicked);
        #endregion
    }

    private void OnEnable()
    {
        LoadValues();
    }
    #endregion

    // 저장된 값을 읽어 UI에 채운다.
    private void LoadValues()
    {
        _pendingFullscreenOff = false;
        _fullscreenToggle.SetIsOnWithoutNotify(CGameSettings.Fullscreen);
        _vSyncToggle.SetIsOnWithoutNotify(CGameSettings.VSync);

        // 저장해 둔 해상도부터 보여 준다 (목록에 없으면 넓이가 가장 가까운 것)
        CGameSettings.GetResolutions(_resolutions);
        _resolutionIndex = _resolutions.IndexOf(CGameSettings.CurrentResolution);

        if (_resolutionIndex < 0)
        {
            _resolutionIndex = CGameSettings.FindNearestResolution(_resolutions, CGameSettings.CurrentResolution);
        }

        _appliedIndex = _resolutionIndex;

        _frameRateIndex = Mathf.Max(0, Array.IndexOf(CGameSettings.FrameRates, CGameSettings.TargetFrameRate));

        RefreshResolutionRow();
        RefreshFrameRateRow();
    }

    private void OnFullscreenChanged(bool isOn)
    {
        // 전체 화면 해제는 즉시 반영하지 않고, 해상도를 고른 뒤 적용할 때 함께 반영한다.
        if (!isOn && CGameSettings.Fullscreen)
        {
            _pendingFullscreenOff = true;
            RefreshResolutionRow();
            return;
        }

        _pendingFullscreenOff = false;
        RememberDisplay();
        CGameSettings.SetFullscreen(isOn);
        RefreshResolutionRow();
        OpenConfirm();
    }

    private void OnVSyncChanged(bool isOn)
    {
        CGameSettings.SetVSync(isOn);
        RefreshFrameRateRow();
    }

    private void OnPreviousResolutionClicked()
    {
        SelectResolution(-1);
    }

    private void OnNextResolutionClicked()
    {
        SelectResolution(1);
    }

    private void OnPreviousFrameRateClicked()
    {
        SelectFrameRate(-1);
    }

    private void OnNextFrameRateClicked()
    {
        SelectFrameRate(1);
    }

    // 목록에서 앞뒤로 옮겨 고르기만 한다. (적용은 값 버튼) 끝에서 넘기면 처음으로 돌아간다.
    private void SelectResolution(int direction)
    {
        if (_resolutions.Count == 0)
        {
            return;
        }

        _resolutionIndex = (_resolutionIndex + direction + _resolutions.Count) % _resolutions.Count;
        RefreshResolutionRow();
    }

    // 고른 해상도를 적용하고 유지할지 묻는다.
    private void ApplyResolution()
    {
        bool hasResolutionChange = _resolutions.Count > 0 && _resolutionIndex != _appliedIndex;
        if (!hasResolutionChange && !_pendingFullscreenOff)
        {
            return;
        }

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

    private void RememberDisplay()
    {
        _previousResolution = CGameSettings.CurrentResolution;
        _previousFullscreen = CGameSettings.Fullscreen;
    }

    private void OpenConfirm()
    {
        // 시간이 끝나면 되돌린다. (화면이 깨져서 버튼을 누를 수 없는 경우를 대비)
        _confirmDialog.Open(ConfirmMessage, KeepText, RevertText, null, RevertDisplay, ConfirmSeconds, false);
    }

    // 확인 창에서 유지하지 않으면 이전 해상도와 화면 모드로 되돌린다.
    private void RevertDisplay()
    {
        _pendingFullscreenOff = false;
        CGameSettings.SetResolution(_previousResolution);
        CGameSettings.SetFullscreen(_previousFullscreen);
        CGameSettings.Save();

        // 섹션이 꺼지는 중(일시정지를 닫는 등)이면 UI는 다음에 켜질 때 다시 채워진다.
        if (!isActiveAndEnabled)
        {
            return;
        }

        LoadValues();
    }

    private void SelectFrameRate(int direction)
    {
        int count = CGameSettings.FrameRates.Length;
        _frameRateIndex = (_frameRateIndex + direction + count) % count;
        CGameSettings.SetTargetFrameRate(CGameSettings.FrameRates[_frameRateIndex]);
        RefreshFrameRateRow();
    }

    // 해상도 줄 전체(값 글자, 버튼 잠금)를 갱신한다. 전체 화면은 모니터 해상도를 쓰므로 고르는 버튼을 막는다.
    private void RefreshResolutionRow()
    {
        bool isEffectiveFullscreen = CGameSettings.Fullscreen && !_pendingFullscreenOff;

        _previousResolutionButton.interactable = !isEffectiveFullscreen;
        _nextResolutionButton.interactable = !isEffectiveFullscreen;
        _resolutionValueButton.interactable = !isEffectiveFullscreen;

        if (isEffectiveFullscreen)
        {
            _resolutionValue.text = FormatResolution(CGameSettings.GetMonitorResolution());
        }
        else if (_resolutions.Count > 0)
        {
            _resolutionValue.text = FormatResolution(_resolutions[_resolutionIndex]);

            // 고르기만 하고 아직 적용하지 않았으면 안내 문구를 붙인다.
            if (_resolutionIndex != _appliedIndex || _pendingFullscreenOff)
            {
                _resolutionValue.text += ApplyHintText;
            }
        }
    }

    // 프레임 줄 전체를 갱신한다. 수직 동기화가 켜져 있으면 프레임 제한이 적용되지 않으므로 고르는 버튼을 막는다.
    private void RefreshFrameRateRow()
    {
        bool isVSync = CGameSettings.VSync;

        _previousFrameRateButton.interactable = !isVSync;
        _nextFrameRateButton.interactable = !isVSync;
        _frameRateValueButton.interactable = !isVSync;

        if (isVSync)
        {
            _frameRateValue.text = VSyncText;
            return;
        }

        int frameRate = CGameSettings.FrameRates[_frameRateIndex];
        _frameRateValue.text = frameRate == CGameSettings.UnlimitedFrameRate ? UnlimitedText : frameRate + " FPS";
    }

    private static string FormatResolution(Vector2Int resolution)
    {
        return resolution.x + " × " + resolution.y;
    }
}
