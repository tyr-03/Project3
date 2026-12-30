using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 새 게임의 각성 연출을 재생한다. 종료 후 화면은 다음 씬이 열릴 때까지 가려 둔다.
/// </summary>
public class CAwakeningPlayer : CUIWindow
{
    #region 인스펙터
    [SerializeField] private RawImage _picture;
    [SerializeField] private Texture2D[] _cuts;
    [SerializeField] private AudioSource _sound;
    [SerializeField] private CanvasGroup _hint;
    [SerializeField] private CGuideSkipHold _skip;
    #endregion

    #region 내부 변수
    private const float Duration = 20f;
    private const float Intro = 0.3f;
    private const float SkipFade = 0.18f;
    private static readonly float[] CutTimes =
    {
        0f, 2f, 3.2f, 4.5f, 5.45f, 6.65f, 7.63f, 8.55f, 10f, 13.65f, 15.13f, 17.05f
    };

    private AudioSource _music;
    private CSoundManager _manager;
    private Material _vision;
    private Action _onFinished;
    private float _musicVolume;
    private float _time;
    private int _lastSample;
    private float _remaining;
    private float _hintUntil;
    private float _skipVolume;
    private bool _pausedMusic;
    private bool _focused = true;
    private bool _armed;
    private bool _skipping;
    private int _frame = -1;
    #endregion

    /// <summary>원화가 준비되면 창을 열고 완료 시 한 번만 알린다.</summary>
    public bool Play(Action onFinished)
    {
        if (_picture == null || _skip == null || _hint == null || _cuts == null
            || _cuts.Length != CutTimes.Length || Array.Exists(_cuts, cut => cut == null))
        {
            Debug.LogWarning("[Awakening] 연출 참조가 누락되어 건너뜁니다.", this);
            return false;
        }

        if (!OpenWindow(null))
        {
            return false;
        }

        _onFinished = onFinished;
        _time = -Intro;
        _hintUntil = 3.5f;
        _picture.enabled = false;
        _hint.alpha = 0f;
        _hint.blocksRaycasts = false;
        _skip.OnCompleted += BeginSkip;
        if (_picture.material.shader.isSupported && _picture.material.HasProperty("_Opening"))
        {
            _vision = new Material(_picture.material);
        }
        _picture.material = null;

        if (CSoundControllerBGM.Instance != null)
        {
            _music = CSoundControllerBGM.Instance.GetComponent<AudioSource>();
        }
        if (_music != null && _music.isPlaying)
        {
            _musicVolume = _music.volume;
            _pausedMusic = true;
        }

        _manager = CSoundManager.Instance;
        if (_sound != null && _manager != null)
        {
            _manager.MuteAudio += SetMute;
            _sound.mute = _music != null && _music.mute;
        }
        return true;
    }

    #region 이벤트 함수
    private void Update()
    {
        if (_onFinished == null || !_focused)
        {
            return;
        }

        float delta = Time.unscaledDeltaTime;
        if (_skipping)
        {
            _remaining -= delta;
            float ratio = Mathf.Clamp01(_remaining / SkipFade);
            _picture.color = new Color(1f, 1f, 1f, ratio);
            if (_sound != null)
            {
                _sound.volume = _skipVolume * ratio;
            }
            if (_remaining <= 0f)
            {
                Finish();
            }
            return;
        }

        if (_time < 0f)
        {
            _time += delta;
            if (_pausedMusic && _music != null)
            {
                _music.volume = _musicVolume * Mathf.Clamp01(-_time / Intro);
            }
            if (_time < 0f)
            {
                return;
            }
            StartPlayback();
        }
        else
        {
            _time += delta;
            // 음원이 멈추거나 없을 때도 화면은 끝까지 진행한다.
            if (_sound != null && _sound.isPlaying && _sound.clip != null)
            {
                int sample = _sound.timeSamples;
                if (sample > _lastSample)
                {
                    _lastSample = sample;
                    _time = Mathf.Max(_time - delta, (float)sample / _sound.clip.frequency);
                }
            }
        }

        if (_time >= Duration)
        {
            Finish();
            return;
        }

        Draw(_time);
        UpdateHint();
    }

    private void OnApplicationFocus(bool focused)
    {
        _focused = focused;
        if (_onFinished == null)
        {
            return;
        }
        if (!focused)
        {
            HideSkip();
            if (_sound != null)
            {
                _sound.Pause();
            }
        }
        else if (_sound != null && _time >= 0f)
        {
            _sound.UnPause();
        }
    }

    private void OnDisable()
    {
        if (_sound != null)
        {
            _sound.Stop();
        }
        if (_onFinished != null)
        {
            RestoreMusic();
        }
        _onFinished = null;
        if (_manager != null)
        {
            _manager.MuteAudio -= SetMute;
        }
        if (_skip != null)
        {
            _skip.OnCompleted -= BeginSkip;
            _skip.Hide(this);
        }
        CloseWindow(false);
        if (_vision != null)
        {
            Destroy(_vision);
        }
    }
    #endregion

    private void SetMute(bool mute)
    {
        if (_sound != null)
        {
            _sound.mute = mute;
        }
    }

    private void StartPlayback()
    {
        _time = 0f;
        if (_pausedMusic && _music != null)
        {
            _music.Pause();
            _music.volume = _musicVolume;
        }
        if (_sound != null && _sound.clip != null)
        {
            _sound.Play();
        }
        else
        {
            Debug.LogWarning("[Awakening] 효과음 없이 재생합니다.", this);
        }
    }

    private void Draw(float time)
    {
        bool dark = time >= 12.6f && time < 13.65f;
        _picture.enabled = !dark;
        if (dark)
        {
            return;
        }

        int index = CutTimes.Length - 1;
        while (index > 0 && time < CutTimes[index])
        {
            index--;
        }
        bool waking = index == 9 || index == 10;
        if (_frame != index)
        {
            _frame = index;
            _picture.texture = _cuts[index];
            _picture.material = waking ? _vision : null;
        }

        if (waking)
        {
            float opening = index == 9
                ? Ease(time, 13.65f, 14.33f) * (1f - Ease(time, 14.73f, 14.98f))
                : Ease(time, 15.21f, 16.03f);
            _picture.enabled = opening > 0f;
            if (_vision != null)
            {
                _vision.SetFloat("_Opening", opening);
                _vision.SetFloat("_First", index == 9 ? 1f : 0f);
                _vision.SetFloat("_Focus", index == 9 ? 0.08f + opening * 0.27f : Ease(time, 15.5f, 16.36f));
            }
            else
            {
                _picture.color = new Color(1f, 1f, 1f, opening);
            }
            return;
        }
        _picture.color = new Color(1f, 1f, 1f, Mathf.Clamp01((Duration - time) / 0.64f));
    }

    private float Ease(float time, float start, float end)
    {
        return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, time));
    }

    #region 건너뛰기
    /// <summary>짧은 뒤로가기는 안내만 보이고 아래 메뉴로 전달하지 않는다.</summary>
    public override bool HandleBack()
    {
        _hintUntil = _time + 3f;
        return true;
    }

    private void UpdateHint()
    {
        bool held = CMenuInputHandler.Instance != null && CMenuInputHandler.Instance.IsBackHeld;
        Mouse mouse = Mouse.current;
        if (!_armed)
        {
            if (_time < 0.5f || held || (mouse != null && mouse.leftButton.isPressed))
            {
                return;
            }
            _armed = true;
            _skip.Show(this);
        }
        if (held || (mouse != null && (mouse.delta.ReadValue() != Vector2.zero || mouse.leftButton.isPressed)))
        {
            _hintUntil = _time + 3f;
        }
        bool visible = _time < _hintUntil && _time < 19.36f;
        _hint.alpha = visible ? 1f : 0f;
        _hint.blocksRaycasts = visible;
    }

    private void HideSkip()
    {
        _armed = false;
        _skip.Hide(this);
        _hint.alpha = 0f;
        _hint.blocksRaycasts = false;
    }

    private void BeginSkip()
    {
        if (!_armed || _skipping || _onFinished == null || _time >= 19.36f)
        {
            return;
        }
        HideSkip();
        _skipping = true;
        _remaining = SkipFade;
        _skipVolume = _sound != null ? _sound.volume : 0f;
    }
    #endregion

    private void Finish()
    {
        _picture.enabled = false;
        HideSkip();
        if (_sound != null)
        {
            _sound.Stop();
        }
        Action completed = _onFinished;
        _onFinished = null;
        completed?.Invoke();
    }

    /// <summary>새 게임 준비에 실패했을 때만 타이틀 음악을 되돌린다.</summary>
    public void RestoreMusic()
    {
        if (_pausedMusic && _music != null)
        {
            _music.volume = _musicVolume;
            _music.UnPause();
            _pausedMusic = false;
        }
    }
}
