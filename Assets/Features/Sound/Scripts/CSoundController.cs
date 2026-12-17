using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static Unity.VisualScripting.Member;

public class CSoundController : MonoBehaviour
{ 
    [SerializeField] protected AudioSource _source;
    [SerializeField] protected CSoundClipSO _soundClip;

    private void Awake()
    {
        if( _source == null || _soundClip == null)
        {
            return;
        }

        _soundClip.InitDi();
    }
     
    public void PlayOneshot(CSoundClipSO soundClip)
    {

    }
     
}
