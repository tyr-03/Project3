using System; 
using System.Collections.Generic;
using UnityEngine;

public class CSoundMiddleContoller<T> : CSoundController where T : Enum
{
    protected Dictionary<T, string> _soundDi;

    protected override void Awake()
    {
        base.Awake();

        _soundDi = InitDi(); 
    }
    public void PlaySound(T sound)
    {
        AudioClip clip;

        if (_soundClip.Clips.TryGetValue(_soundDi[sound], out clip))
        {
            _source.PlayOneShot(clip);
        }
    }

    protected Dictionary<T, string> InitDi()
    {
        Dictionary<T, string> temDi = new();

        foreach (T key in Enum.GetValues(typeof(T)))
        {
            string name = key.ToString();

            if(_soundClip.Clips.ContainsKey(name))
            {
                temDi.Add(key, name);
            } 
        }

        return temDi;
    }

}
