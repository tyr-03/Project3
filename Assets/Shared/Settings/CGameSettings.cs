using System;
using System.Collections.Generic;
using UnityEngine;

#region 상세 설명
/*
PlayerPrefs.SetXxx()는 값을 메모리에 "기록"만 하고, 실제 디스크 저장은 PlayerPrefs.Save() 때 한다.
슬라이더를 움직일 때마다 디스크에 쓰면 느리므로, Set 메서드는 기록 + 즉시 적용만 하고
설정 패널이 닫힐 때 Save()로 한 번에 저장한다.
(static 클래스라 오브젝트 없이 CGameSettings.SetMasterVolume(0.5f)처럼 바로 부른다)

- 저장된 값이 없으면 프로젝트 기본 설정을 그대로 사용한다.
- 전체 음량은 AudioListener, 배경음과 효과음은 CSoundManager의 믹서에 적용한다. 믹서의 Master는 쓰지 않는다.
  (둘 다 줄이면 전체 음량이 두 번 적용된다)
*/
#endregion
/// <summary>
/// 게임 설정(오디오 음량, 해상도, 전체 화면, 수직 동기화, 프레임 제한) 값을 기록하고 게임에 적용한다.
/// 사용 방법
///  - 값 읽기는 프로퍼티(예: MasterVolume, Fullscreen), 값 바꾸기는 Set 메서드. Set은 기록과 동시에 바로 적용한다.
///  - 디스크 저장은 Save(). 게임 시작 때 ApplySavedSettings()로 저장값을 적용한다. (CSettingsLoader가 부름)
/// </summary>
public static class CGameSettings
{
    #region 상수
    public const int UnlimitedFrameRate = -1;   // -1 : 무제한 프레임

    private const float MinVolume = 0.0001f;    // 믹서 최솟값 -80dB에 해당하는 음량

    // 설정 창에서 고를 수 있는 최대 프레임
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

    // PlayerPrefs 저장 키 (다른 팀원 데이터와 겹치지 않게 UI_로 시작)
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
    // 매번 PlayerPrefs에서 읽고, 저장값이 없으면 기본값
    // 전체 볼륨 (0 ~ 1)
    public static float MasterVolume => PlayerPrefs.GetFloat(MasterVolumeKey, 1.0f);

    // 배경음 볼륨 (0 ~ 1)
    public static float BgmVolume => PlayerPrefs.GetFloat(BgmVolumeKey, 0.5f);

    // 효과음 볼륨 (0 ~ 1)
    public static float SfxVolume => PlayerPrefs.GetFloat(SfxVolumeKey, 0.5f);

    // 전체 화면이면 true. 저장값이 없으면 지금 화면 상태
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

    // 창 모드 해상도. 저장값이 없으면 지금 화면 크기
    public static Vector2Int CurrentResolution
    {
        get
        {
            // 가로, 세로 둘 다 저장돼 있을 때만 저장값 사용
            if (PlayerPrefs.HasKey(ResolutionWidthKey) && PlayerPrefs.HasKey(ResolutionHeightKey))
            {
                return new Vector2Int(PlayerPrefs.GetInt(ResolutionWidthKey), PlayerPrefs.GetInt(ResolutionHeightKey));
            }

            return new Vector2Int(Screen.width, Screen.height);
        }
    }

    // VSync 사용 여부. 저장값이 없으면 품질 설정 값
    public static bool VSync
    {
        get
        {
            int defaultValue = QualitySettings.vSyncCount > 0 ? 1 : 0;
            return PlayerPrefs.GetInt(VSyncKey, defaultValue) == 1;
        }
    }

    // VSync가 꺼져 있을 때의 최대 프레임. 목록에 없는 값이면 제한 없음
    public static int TargetFrameRate
    {
        get
        {
            int saved = PlayerPrefs.GetInt(FrameRateKey, Application.targetFrameRate);
            // 목록에 없는 값 방지
            return Array.IndexOf(FrameRates, saved) >= 0 ? saved : UnlimitedFrameRate;
        }
    }
    #endregion

    /// <summary>
    /// 전체 볼륨을 기록하고 바로 적용한다.
    /// </summary>
    /// <param name="volume">0 ~ 1 (벗어나면 Clamp01로 잘라낸다)</param>
    public static void SetMasterVolume(float volume)
    {
        PlayerPrefs.SetFloat(MasterVolumeKey, Mathf.Clamp01(volume));
        // AudioListener.volume: 게임 전체 소리 크기
        AudioListener.volume = MasterVolume;
    }

    /// <summary>배경음 볼륨을 기록하고 바로 적용한다.</summary>
    public static void SetBgmVolume(float volume)
    {
        PlayerPrefs.SetFloat(BgmVolumeKey, Mathf.Clamp01(volume));
        ApplyMixerVolumes();
    }

    /// <summary>효과음 볼륨을 기록하고 바로 적용한다. (UI 소리 포함)</summary>
    public static void SetSfxVolume(float volume)
    {
        PlayerPrefs.SetFloat(SfxVolumeKey, Mathf.Clamp01(volume));
        ApplyMixerVolumes();
    }

    /// <summary>
    /// 기록된 배경음, 효과음 볼륨을 사운드 매니저에 적용한다. 매니저가 없으면 넘어간다.
    /// </summary>
    public static void ApplyMixerVolumes()
    {
        CSoundManager soundManager = CSoundManager.Instance;

        if (soundManager == null)
        {
            return;
        }

        soundManager.SetVolume(ESoundName.BGM, ToDecibel(BgmVolume));
        soundManager.SetVolume(ESoundName.Effect, ToDecibel(SfxVolume));
        soundManager.SetVolume(ESoundName.UI, ToDecibel(SfxVolume));
    }

    // 0 ~ 1 음량을 믹서 단위(dB)로 변환 (1 → 0dB, 0.5 → 약 -6dB, 0 → -80dB)
    private static float ToDecibel(float volume)
    {
        return Mathf.Log10(Mathf.Max(volume, MinVolume)) * 20.0f;
    }

    /// <summary>전체 화면 여부를 기록하고 화면에 바로 적용한다.</summary>
    public static void SetFullscreen(bool isOn)
    {
        PlayerPrefs.SetInt(FullscreenKey, isOn ? 1 : 0);
        ApplyDisplay();
    }

    /// <summary>창 모드 해상도를 기록하고 화면에 바로 적용한다.</summary>
    public static void SetResolution(Vector2Int resolution)
    {
        PlayerPrefs.SetInt(ResolutionWidthKey, resolution.x);
        PlayerPrefs.SetInt(ResolutionHeightKey, resolution.y);
        ApplyDisplay();
    }

    /// <summary>VSync 사용 여부를 기록하고 바로 적용한다.</summary>
    public static void SetVSync(bool isOn)
    {
        PlayerPrefs.SetInt(VSyncKey, isOn ? 1 : 0);
        ApplyFrameRate();
    }

    /// <summary>
    /// 최대 프레임을 기록하고 바로 적용한다. 목록에 없는 값이면 "제한 없음"으로 기록한다.
    /// </summary>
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
    /// 고를 수 있는 해상도. 정해 둔 목록 중 모니터 안에 창 전체가 들어가는 것만 담는다.
    /// 받은 List를 비우고 채운다. (설정 창을 열 때마다 new List를 만들지 않으려고)
    /// </summary>
    /// <param name="result">결과를 담을 리스트. 안을 비우고 다시 채운다.</param>
    public static void GetResolutions(List<Vector2Int> result)
    {
        result.Clear();

        Vector2Int monitor = GetMonitorResolution();

        for (int i = 0; i < Resolutions.Length; i++)
        {
            // 세로가 모니터와 같으면 제목 표시줄과 작업 표시줄에 화면이 가려지므로 더 작은 것만
            if (Resolutions[i].x <= monitor.x && Resolutions[i].y < monitor.y)
            {
                result.Add(Resolutions[i]);
            }
        }

        // 들어가는 것이 없는 작은 모니터면 가장 작은 해상도만 담는다
        if (result.Count == 0)
        {
            result.Add(Resolutions[0]);
        }
    }

    /// <summary>
    /// 목록에 없는 크기(예전에 저장한 값 등)일 때 넓이가 가장 가까운 해상도의 번호를 찾는다.
    /// </summary>
    /// <param name="list">GetResolutions로 만든 해상도 목록</param>
    /// <param name="size">찾고 싶은 크기</param>
    /// <returns>list 안에서 가장 가까운 항목의 번호</returns>
    public static int FindNearestResolution(List<Vector2Int> list, Vector2Int size)
    {
        int nearest = 0;
        int nearestDiff = int.MaxValue;
        int area = size.x * size.y;

        for (int i = 0; i < list.Count; i++)
        {
            // 넓이(가로×세로) 차이로 비교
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
        // 게임 창 크기와 상관없는 실제 모니터 크기
        Display display = Display.main;

        if (display != null && display.systemWidth > 0 && display.systemHeight > 0)
        {
            return new Vector2Int(display.systemWidth, display.systemHeight);
        }

        // 위 값을 못 얻을 때의 대안 (일부 에디터 상황)
        return new Vector2Int(Screen.currentResolution.width, Screen.currentResolution.height);
    }

    /// <summary>
    /// 저장된 설정을 게임에 적용한다. 저장값이 있는 항목만 적용한다.
    /// 게임 시작 때 CSettingsLoader가 한 번 부른다.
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

    // 전체 화면은 모니터 해상도(테두리 없는 전체 화면), 창 모드는 고른 해상도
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

    // VSync가 켜져 있으면 targetFrameRate가 무시되므로 제한 없음, 꺼져 있을 때만 고른 프레임 사용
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
