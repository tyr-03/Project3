using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static Unity.VisualScripting.Member;

public class CSoundControllerBackGround : CSoundController
{ 
    public void PlayOtherBackGround(string name)
    {
        _source.clip = _soundClip.Clips[name];
        
        _source.Play();
    }
}
