using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 게임 설정(오디오, 화면) 값을 PlayerPrefs에 기록하고 게임에 적용한다.
/// - 값 읽기는 프로퍼티, 값 바꾸기는 Set 메서드 (Set은 기록과 동시에 게임에 바로 적용한다)
/// - 디스크 저장은 Save()로 한 번에 한다. 설정 패널이 닫힐 때 부른다.
/// 저장된 값이 없으면 프로젝트 기본 설정을 그대로 사용한다.
/// </summary>
public static class CGameSettings
{
    #region 상수
    public const int UnlimitedFrameRate = -1;
    public static readonly int[] FrameRates = { 30, 60, 120, 144, 240, UnlimitedFrameRate };

    // 설정 창에서 고를 수 있는 해상도 (16:9, 작은 것부터)
    public static readonly Vector2Int[] Resolutions =
    {
        new Vector2Int(1280, 720),
        new Vector2Int(1600, 900),
        new Vector2Int(1920, 1080),
        new Vector2Int(2560, 1440),
        new Vector2Int(3840, 2160)
    };

    private const string MasterVolumeKey = "UI_MasterVolume";
    private const string BgmVolumeKey = "UI_BgmVolume";
    private const string SfxVolumeKey = "UI_SfxVolume";
    private const string FullscreenKey = "UI_Fullscreen";
    private const string ResolutionWidthKey = "UI_ResolutionWidth";
    private const string ResolutionHeightKey = "UI_ResolutionHeight";
    private const string VSyncKey = "UI_VSync";
    private const string FrameRateKey = "UI_TargetFrameRate";
    #endregion

    #region 프로퍼티
    public static float MasterVolume => PlayerPrefs.GetFloat(MasterVolumeKey, 1.0f);

    // TODO: 오디오 시스템이 생기면 BGM/SFX 볼륨을 적용한다. 지금은 값만 기록한다.
    public static float BgmVolume => PlayerPrefs.GetFloat(BgmVolumeKey, 0.5f);
    public static float SfxVolume => PlayerPrefs.GetFloat(SfxVolumeKey, 0.5f);

    public static bool Fullscreen
    {
        get
        {
            if (PlayerPrefs.HasKey(FullscreenKey))
            {
                return PlayerPrefs.GetInt(FullscreenKey) == 1;
            }

            return Screen.fullScreenMode != FullScreenMode.Windowed;
        }
    }

    // 창 모드에서 쓸 해상도. 저장값이 없으면 지금 화면 크기 (에디터는 Game 창 크기가 그대로라 저장값을 믿는다)
    public static Vector2Int CurrentResolution
    {
        get
        {
            if (PlayerPrefs.HasKey(ResolutionWidthKey) && PlayerPrefs.HasKey(ResolutionHeightKey))
            {
                return new Vector2Int(PlayerPrefs.GetInt(ResolutionWidthKey), PlayerPrefs.GetInt(ResolutionHeightKey));
            }

            return new Vector2Int(Screen.width, Screen.height);
        }
    }

    public static bool VSync
    {
        get
        {
            int defaultValue = QualitySettings.vSyncCount > 0 ? 1 : 0;
            return PlayerPrefs.GetInt(VSyncKey, defaultValue) == 1;
        }
    }

    public static int TargetFrameRate
    {
        get
        {
            int saved = PlayerPrefs.GetInt(FrameRateKey, Application.targetFrameRate);
            return Array.IndexOf(FrameRates, saved) >= 0 ? saved : UnlimitedFrameRate;
        }
    }
    #endregion

    public static void SetMasterVolume(float volume)
    {
        PlayerPrefs.SetFloat(MasterVolumeKey, Mathf.Clamp01(volume));
        AudioListener.volume = MasterVolume;
    }

    public static void SetBgmVolume(float volume)
    {
        PlayerPrefs.SetFloat(BgmVolumeKey, Mathf.Clamp01(volume));
    }

    public static void SetSfxVolume(float volume)
    {
        PlayerPrefs.SetFloat(SfxVolumeKey, Mathf.Clamp01(volume));
    }

    public static void SetFullscreen(bool isOn)
    {
        PlayerPrefs.SetInt(FullscreenKey, isOn ? 1 : 0);
        ApplyDisplay();
    }

    public static void SetResolution(Vector2Int resolution)
    {
        PlayerPrefs.SetInt(ResolutionWidthKey, resolution.x);
        PlayerPrefs.SetInt(ResolutionHeightKey, resolution.y);
        ApplyDisplay();
    }

    public static void SetVSync(bool isOn)
    {
        PlayerPrefs.SetInt(VSyncKey, isOn ? 1 : 0);
        ApplyFrameRate();
    }

    public static void SetTargetFrameRate(int frameRate)
    {
        int rate = Array.IndexOf(FrameRates, frameRate) >= 0 ? frameRate : UnlimitedFrameRate;
        PlayerPrefs.SetInt(FrameRateKey, rate);
        ApplyFrameRate();
    }

    /// <summary>
    /// 기록해 둔 값을 디스크에 저장한다.
    /// </summary>
    public static void Save()
    {
        PlayerPrefs.Save();
    }

    /// <summary>
    /// 고를 수 있는 해상도. 정해 둔 목록 중 모니터보다 크지 않은 것만 담는다.
    /// </summary>
    public static void GetResolutions(List<Vector2Int> result)
    {
        result.Clear();

        Vector2Int monitor = GetMonitorResolution();

        for (int i = 0; i < Resolutions.Length; i++)
        {
            if (Resolutions[i].x <= monitor.x && Resolutions[i].y <= monitor.y)
            {
                result.Add(Resolutions[i]);
            }
        }

        // 모니터가 목록의 가장 작은 해상도보다도 작으면 목록을 그대로 쓴다
        if (result.Count == 0)
        {
            result.AddRange(Resolutions);
        }
    }

    /// <summary>
    /// 목록에 없는 크기(예전에 저장한 값 등)일 때 넓이가 가장 가까운 해상도의 번호를 찾는다.
    /// </summary>
    public static int FindNearestResolution(List<Vector2Int> list, Vector2Int size)
    {
        int nearest = 0;
        int nearestDiff = int.MaxValue;
        int area = size.x * size.y;

        for (int i = 0; i < list.Count; i++)
        {
            int diff = Mathf.Abs(list[i].x * list[i].y - area);

            if (diff < nearestDiff)
            {
                nearestDiff = diff;
                nearest = i;
            }
        }

        return nearest;
    }

    /// <summary>
    /// 모니터 해상도. 전체 화면은 이 크기를 쓴다.
    /// </summary>
    public static Vector2Int GetMonitorResolution()
    {
        Display display = Display.main;

        if (display != null && display.systemWidth > 0 && display.systemHeight > 0)
        {
            return new Vector2Int(display.systemWidth, display.systemHeight);
        }

        return new Vector2Int(Screen.currentResolution.width, Screen.currentResolution.height);
    }

    /// <summary>
    /// 저장된 설정을 게임에 적용한다. 저장된 값이 있는 항목만 적용해서 처음 실행할 때는 프로젝트 설정을 덮어쓰지 않는다.
    /// </summary>
    public static void ApplySavedSettings()
    {
        AudioListener.volume = MasterVolume;

        if (PlayerPrefs.HasKey(FullscreenKey) || PlayerPrefs.HasKey(ResolutionWidthKey))
        {
            ApplyDisplay();
        }

        if (PlayerPrefs.HasKey(VSyncKey) || PlayerPrefs.HasKey(FrameRateKey))
        {
            ApplyFrameRate();
        }
    }

    // 전체 화면은 모니터 해상도로, 창 모드는 고른 해상도로 바꾼다
    private static void ApplyDisplay()
    {
        if (Fullscreen)
        {
            Vector2Int monitor = GetMonitorResolution();
            Screen.SetResolution(monitor.x, monitor.y, FullScreenMode.FullScreenWindow);
        }
        else
        {
            Vector2Int resolution = CurrentResolution;
            Screen.SetResolution(resolution.x, resolution.y, FullScreenMode.Windowed);
        }
    }

    private static void ApplyFrameRate()
    {
        if (VSync)
        {
            QualitySettings.vSyncCount = 1;
            Application.targetFrameRate = UnlimitedFrameRate;
        }
        else
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = TargetFrameRate;
        }
    }
}
