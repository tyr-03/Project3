using Cysharp.Threading.Tasks;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Mathematics;
using UnityEngine;

public class CSoundControllerEffect : CSoundController
{
    [NonSerialized] public int Num;

    [SerializeField]
    [Header("중첩시 소리 스케일 조절")]
    [Tooltip("높을 수록 소리가 빨리 줄어든다")] 
    [Range(0.001f,0.4f)] private float volScale = 0.05f;

    [SerializeField]
    [Header("기본 음량")]
    [Tooltip("이 프리팹 소리의 기본 크기. AudioSource의 Volume은 재생할 때마다 덮어쓰므로 여기서 조절한다")]
    [Range(0f, 1f)] private float _baseVolume = 1f;

    private float _basePitch = 1f;

    public void PlayOneShot(string name)
    {
        _source.PlayOneShot(_soundClip.Clips[name]);
    }

    public bool IsPlaying()
    {
        return _source.isPlaying;
    }

    public void Stop()
    {
        _source.Stop();
    }

    public void SetPitch(float amount)
    {
        _source.pitch = _basePitch + amount;
    }
    /// <summary>
    /// 재생중인 소리가 많아지면 소리를 작게 만듦
    /// </summary>
    /// <param name="activeCount">실행중인 소리 숫자</param>
    public void SetVolume(float activeCount)
    {
        _source.volume = _baseVolume * Mathf.Clamp(Mathf.Exp(-(activeCount - 1)* volScale),0.1f,1f);
    }
  
}
