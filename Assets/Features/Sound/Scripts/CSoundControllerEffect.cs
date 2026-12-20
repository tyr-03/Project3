using Cysharp.Threading.Tasks;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class CSoundControllerEffect : CSoundController
{
    public void PlayOneShot(string name)
    {
        _source.PlayOneShot(_soundClip.Clips[name]);
    }

    public bool IsPlaying()
    {
        return _source.isPlaying;
    }
     
}
