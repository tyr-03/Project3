using Cysharp.Threading.Tasks;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SceneManagement;
using static Unity.VisualScripting.Member;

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
    }
    private void Start()
    {
        BindMute();
        BindFade();
    }

    protected virtual void OnEnable()
    { 
        BindMute();
        BindFade();
        SceneManager.sceneLoaded += FadeIn; 
       
    }
    protected virtual void OnDisable()
    { 
        UnBindMute();
        UnBindFade();
        SceneManager.sceneLoaded -= FadeIn;
    }
    #endregion
    
    public void MuteVolume(bool mute)
    { 
        _source.mute = mute;
    }
     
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

        
    }

    private void BindFade()
    {
        if (CSceneManager.Instance == null || _sceneInstance != null)
        {
            return;
        }

        _sceneInstance = CSceneManager.Instance;
        
        CSceneManager.Instance.IsSceneChanged += () => FadeOut().Forget(); 
    }
    private void UnBindFade()
    {
        if (CSceneManager.Instance == null)
        {
            return;
        }

        CSceneManager.Instance.IsSceneChanged -= () => FadeOut().Forget(); 
    }
     
    private async UniTask FadeOut()
    {  
        float minVol = 0f; 

        float time = CSceneManager.Instance.FadeInterval;
        float interval = CSceneManager.Instance.FadeInterval;
         
        while (time > minVol)
        {
            time -= Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            if(!_source.IsDestroyed())
            {
                _source.volume = (time / interval);
            }
             
            await UniTask.Yield(this.destroyCancellationToken);
        }

        _source.volume = minVol;
    }
  

    private void FadeIn(Scene s, LoadSceneMode m)
    {
        FadeIn().Forget();
    }
    private async UniTask FadeIn()
    { 

        float maxVol = 1f;

        float interval = CSceneManager.Instance.FadeInterval;

        float time = 0;

        while (time < interval)
        {
            time += Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            if (!_source.IsDestroyed())
            {
                _source.volume = (time / interval);
            }
                 
            await UniTask.Yield(this.destroyCancellationToken);
        }
         
        _source.volume = maxVol;
         
    }





}
