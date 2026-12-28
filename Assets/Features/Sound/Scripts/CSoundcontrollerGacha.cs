 
using UnityEngine;

/// <summary>
/// 프리팹을 Camp씬에 넣고 CGachaResultPanel에서 참조하여 사용한다
/// </summary>
public class CSoundcontrollerGacha : CSoundController
{
    public static CSoundcontrollerGacha Instance { get; private set; }

    [Header("재생 위치")]
    [SerializeField] private float _rTimeOffset;
    [SerializeField] private float _srTimeOffset;
    [SerializeField] private float _ssrTimeOffset;

    [Header("재생 딜레이")]
    [SerializeField] private float _rDelayOffset;
    [SerializeField] private float _srDelayOffset;
    [SerializeField] private float _ssrDelayOffset;
     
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

    protected override void OnDestroy()
    {  
        if (Instance != null && Instance == this)
        {
            Instance = null;
        }

        base.OnDestroy();
    }

    public void PlayGachaSound(Grade grade)
    {
        //C등급은 소리 안나오게
        if(grade == Grade.C)
        {
            return;
        }

        StopPlaying();

        switch (grade)
        {  
            case Grade.R:
                PlayGradeSound("R", _rTimeOffset, _rDelayOffset);
                break;
            case Grade.SR:
                PlayGradeSound("SR", _srTimeOffset, _srDelayOffset);
                break;
            case Grade.SSR:
                PlayOneShot("SSR1");
                PlayGradeSound("SSR2", _ssrTimeOffset, _ssrDelayOffset);
                break;
            default:
                break;
        }
     
    }
    public void StopPlaying()
    { 
        _source.Stop();
    }

    private void PlayGradeSound(string key, float time,float delay)
    {
        AudioClip clip = _soundClip.Clips[key];

        _source.clip = clip;
        _source.time = Mathf.Clamp(time, 0f, clip.length - 0.01f);
        _source.PlayDelayed(Mathf.Max(0f, delay));
    }

    private void PlayOneShot(string key)
    { 
        _source.PlayOneShot(_soundClip.Clips[key]);
    }
     
   
}
