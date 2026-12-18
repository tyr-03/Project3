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

    //true일 때 음소거
    protected bool _isMute = false;
    
    private void Awake()
    {
        if( _source == null || _soundClip == null)
        {
            Debug.Log("인스펙터 확인");
            return;
        }

        _soundClip.InitDi();  
    }
     
    protected virtual void OnEnable()
    {
        if (CSoundManager.Instance == null)
        {
            return;
        }

        CSoundManager.Instance.MuteAudio += MuteVolume;
    }
    protected virtual void OnDisable()
    {
        if (CSoundManager.Instance == null)
        {
            return;
        }

        CSoundManager.Instance.MuteAudio -= MuteVolume;
    }
    
    public void MuteVolume(bool mute)
    { 
        _source.mute = mute;
    }

}
