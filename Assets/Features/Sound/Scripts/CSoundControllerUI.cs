
using Cysharp.Threading.Tasks;
using System;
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
    NewGameConfirm,
    Horde,
    Clear,
    Defeat
}
public class CSoundControllerUI : CSoundController
{
    public static CSoundControllerUI Instance { get; private set; }
      
    [SerializeField] private float _fadeSpeed = 1f;

    private CPointerInputHandler _pointInstance; 
    private CancellationTokenSource _cts;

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
        string name = sound.ToString();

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

    /// <summary>
    /// 재생하던 음원을 페이드 아웃하면서 멈추는 것
    /// </summary> 
    public async UniTask PlayingSoundFadeOut()
    {
        if (_cts != null)
        {
            _cts.Cancel();
            _cts.Dispose();
            _cts = null;
        }

        _cts = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());

        CancellationToken token = _cts.Token;

        await FadeOutSound(token);

        _source.Stop();

        _source.volume = _bassVol;
    }
    #endregion


    private async UniTask FadeOutSound(CancellationToken token)
    {

        while (_source.volume > 0f)
        {
            _source.volume -= Time.deltaTime * _fadeSpeed;

            await UniTask.Yield(token);
        }
    }
    /// <summary>
    /// 포인터가 호버 대상 위로 들어갈때만 사운드 출력
    /// </summary> 
    private void PlayHoverSound(bool hoverChanged)
    {
        if (hoverChanged)
        {
            _source.PlayOneShot(_soundClip.Clips[EUISound.Hover.ToString()]);
        }
    }
    /// <summary>
    /// 클릭할때만 출력
    /// </summary> 
    private void PlayClickSound(bool onClicked)
    {
        if (onClicked)
        {
            _source.PlayOneShot(_soundClip.Clips[EUISound.Click.ToString()]);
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
