using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using static Unity.VisualScripting.Member;

/// <summary>
/// 클립을 참조하여 사운드를 내보내는 역할을 한다
/// </summary>
public class CSoundController : MonoBehaviour 
{
    [SerializeField] protected AudioSource _source;
    [SerializeField] protected CSoundClipSO _soundClip;

    #region 내부 변수
    private CSoundManager _instnace;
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
    }

    protected virtual void OnEnable()
    { 
        BindMute(); 
    }
    protected virtual void OnDisable()
    { 
        UnBindMute();
    }
    #endregion
    
    public void MuteVolume(bool mute)
    { 
        _source.mute = mute;
    }
    private void BindMute()
    {
        if (CSoundManager.Instance == null || _instnace != null)
        {
            return;
        }

        _instnace = CSoundManager.Instance;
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

}
