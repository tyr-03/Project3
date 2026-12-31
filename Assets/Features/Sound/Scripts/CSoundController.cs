using Cysharp.Threading.Tasks; 
using System.Threading;
using Unity.VisualScripting;
using UnityEngine; 

/// <summary>
/// 클립을 참조하여 사운드를 내보내는 역할을 한다
/// </summary>
public class CSoundController : MonoBehaviour 
{
    [SerializeField] protected AudioSource _source;
    [SerializeField] protected CSoundClipSO _soundClip;

    #region 내부 변수
    private CSoundManager _soundInstnace; 
    private CSceneManager _sceneInstance;
    private CancellationTokenSource _token;
    protected float _bassVol;
    #endregion

    public CSoundClipSO SoundClip => _soundClip;

    #region 이벤트 함수 
    protected virtual void Awake()
    { 
        if( _source == null || _soundClip == null)
        {
            Debug.Log("인스펙터 확인");
            return;
        }

        _soundClip.InitDi();

        _bassVol = _source.volume;
    }
    protected virtual void Start()
    {
        BindFade();
        BindMute(); 
    }
     
    protected virtual void OnDestroy()
    {
        UnBindFade();
        UnBindMute();
        TokenCancel();
    }
    #endregion

    #region 퍼블릭 함수
    public void MuteVolume(bool mute)
    {
        _source.mute = mute;
    }
    public void StopSound()
    {
        _source.Stop();
    }
    #endregion

    #region 내부 함수
    
    /// <summary>
    /// 토큰 취소
    /// </summary>
    private void TokenCancel()
    {
        if (_token != null)
        {
            _token.Cancel();
            _token.Dispose();
            _token = null;
        }
    }

    // 뮤트 관련
   

    //바인드
    private void BindMute()
    {
        if (CSoundManager.Instance == null || _soundInstnace != null)
        {
            return;
        }

        _soundInstnace = CSoundManager.Instance;
        CSoundManager.Instance.MuteAudio += MuteVolume; 
    }
    
    private void UnBindMute()
    {
        if (CSoundManager.Instance == null)
        {
            return;
        }
         
        CSoundManager.Instance.MuteAudio -= MuteVolume;
        _soundInstnace = null;
    }

    //페이드 관련
    protected void FadeOut()
    {
        UniFadeOut().Forget();
    }
    private async UniTask UniFadeOut()
    {
        TokenCancel();

        _token = new CancellationTokenSource();

        CancellationToken token = _token.Token;
 
        float minVol = 0f; 

        float time = CSceneManager.Instance.FadeInterval;
        float interval = CSceneManager.Instance.FadeInterval;
         
        while (time > minVol)
        {
            time -= Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            if(!_source.IsDestroyed())
            {
                _source.volume = (time / interval)* _bassVol;
            }
            
            await UniTask.Yield(token);
        }

        _source.volume = minVol; 
    }
     
    protected void FadeIn()
    {
        UniFadeIn().Forget();
    }
     
    private async UniTask UniFadeIn()
    {
        TokenCancel();

        _token = new CancellationTokenSource();

        CancellationToken token = _token.Token;
 
        float interval = CSceneManager.Instance.FadeInterval;

        float time = 0;

        while (time < interval)
        {
            time += Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            if (!_source.IsDestroyed())
            {
                _source.volume = (time / interval) * _bassVol;
            }
           
            await UniTask.Yield(token);
        }
         
        _source.volume = _bassVol;
         
    }

    //바인드
    private void BindFade()
    {
        if (CSceneManager.Instance == null || _sceneInstance != null)
        {
            return;
        }

        _sceneInstance = CSceneManager.Instance;
        CSceneManager.Instance.IsSceneFadeOut += FadeOut;
        CSceneManager.Instance.IsSceneFadeIn += FadeIn;
    }
    private void UnBindFade()
    {
        if (CSceneManager.Instance == null)
        {
            return;
        }

        CSceneManager.Instance.IsSceneFadeOut -= FadeOut;
        CSceneManager.Instance.IsSceneFadeIn -= FadeIn;
        _sceneInstance = null;
    }
    #endregion
}
