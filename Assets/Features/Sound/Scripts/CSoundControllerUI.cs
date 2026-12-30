
using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public enum EUISound
{
    Hover,
    Click,
    Fail,
    WeaponChange,
    CompanionChange,
    Elevator,
    Reset,
    NewGameConfirm
}
public class CSoundControllerUI : CSoundController
{
    public static CSoundControllerUI Instance { get; private set; }

    #region 내부 변수
    private CPointerInputHandler _pointInstance;
    private Dictionary<EUISound, string> _uiSoundDi = new();
    #endregion
     
    #region 이벤트 함수 
    protected override void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        base.Awake();

        InitDi();
    }

    protected override void Start()
    {
        base.Start();

        TrybindPointer();

        FadeIn();
    }

    protected override void OnDestroy()
    {
        if (Instance != null && Instance == this)
        {
            Instance = null;
        }

        base.OnDestroy();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
         
        TrybindPointer();
         
    }

    protected override void OnDisable()
    {
        base.OnDisable();
         
        TryUnbindPointer();
    }
    #endregion

    #region 퍼블릭 함수
    
    public void PlayUISound(EUISound sound)
    {
        string name = _uiSoundDi[sound];

        if (!_soundClip.Clips.ContainsKey(name))
        {
            Debug.Log("잘못된 키 입력");
            return;
        }

        _source.PlayOneShot(_soundClip.Clips[name]);
    }
     
    /// <summary>
    /// 버튼에 String을 입력하여 연결
    /// </summary>
    /// <param name="name"></param>
    public void PlayUISound(string name)
    {
        if (!_soundClip.Clips.ContainsKey(name))
        {
            Debug.Log("잘못된 키 입력");
            return;

        }
        _source.PlayOneShot(_soundClip.Clips[name]);
    } 

    public void StopSound()
    {
        _source.Stop();
    }
    #endregion
 
    private void InitDi()
    {
        foreach (EUISound key in Enum.GetValues(typeof(EUISound)))
        {
            foreach (var clip in _soundClip.Clips)
            {
                if (clip.Key == key.ToString())
                {
                    _uiSoundDi.Add(key, clip.Key);

                    break;
                }
            }

        }
    }


    /// <summary>
    /// 포인터가 호버 대상 위로 들어갈때만 사운드 출력
    /// </summary> 
    private void PlayHoverSound(bool hoverChanged)
    {
        if (hoverChanged)
        {
            PlayUISound(EUISound.Hover);
        }
    }
    /// <summary>
    /// 클릭할때만 출력
    /// </summary> 
    private void PlayClickSound(bool onClicked)
    {
        if (onClicked)
        {
            PlayUISound(EUISound.Click); 
        }
    }

    private void TrybindPointer()
    {
        if(_pointInstance == null && CPointerInputHandler.Instance != null)
        {
            _pointInstance = CPointerInputHandler.Instance;

            CPointerInputHandler.Instance.OnHoverChanged += PlayHoverSound;
            CPointerInputHandler.Instance.OnPressed += PlayClickSound;
        } 
    }
    private void TryUnbindPointer()
    {
        if(CPointerInputHandler.Instance != null)
        { 
            CPointerInputHandler.Instance.OnHoverChanged -= PlayHoverSound;
            CPointerInputHandler.Instance.OnPressed -= PlayClickSound;
        } 
    }
}
