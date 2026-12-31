using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic; 
using UnityEngine;

/// <summary>
/// 여기는 이펙트 프리팹 스폰만한다 
/// </summary>
public class CSpawnSoundEffect<T> : MonoBehaviour where T : CSpawnSoundEffect<T>
{
    public static T Instance { get; private set;}

    #region 인스펙터 
    [SerializeField] protected CSoundControllerEffect _prefab;

    [SerializeField] 
    [Header("사운드 풀 숫자")] 
    [Range(1,15)] protected int _soundCount; 

    [SerializeField]
    [Header("중첩 방지 간격")]
    [Range(0.01f,0.2f)] protected float _timeInterval;
    [SerializeField]
    [Header("랜덤 음높이 범위")]
    [Range(0f,0.2f)] protected float _pitchInterval = 0;
    #endregion 

    #region 내부 변수
    protected CSoundPool<CSoundControllerEffect> _pool;
    protected CSoundManager _soundManager;
    protected Dictionary<string, float> _lastPlayTimes = new();
    protected bool _isMute = false; 
    protected int _index;
    #endregion
  
    #region 이벤트
    public Action<Transform,string> EffectAction;
    #endregion


    #region 이벤트 함수 
    protected virtual void Awake()
    {
        if(Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = (T)this;

        _pool = new(_prefab, _soundCount, transform);

        foreach(var clips in _prefab.SoundClip.Clips)
        {
            _lastPlayTimes.Add(clips.Key,0f);
        }
       
    }

    private void OnDestroy()
    {
        if (Instance != null && Instance == this)
        {
            Instance = null;
        }
    }
    protected virtual void Start()
    {
        TryBindSubscribe();
    }
    protected virtual void OnEnable()
    {
        TryBindSubscribe();

        EffectAction += Play; 
    }
    protected virtual void OnDisable()
    { 
        TryUnBindSubscribe();

        EffectAction -= Play;
    }
    #endregion

    #region 내부 함수 

    /// <summary>
    /// 감싸는 역할만 한다
    /// </summary> 
    /// /// <param name="transform">실행될 위치</param>
    /// <param name="name">실행될 클립 이름</param> 
    public void Play(Transform transform, string name)
    {
        PlayEffect(transform, name).Forget();
    }
     
    /// <summary>
    /// 실제로 소리가 나는 부분 
    /// </summary>
    /// <param name="transform">실행될 위치</param>
    /// <param name="name">실행될 클립 이름</param> 
    private async UniTask PlayEffect(Transform transform, string name)
    {
        //중복 소리일 시에 제한
        if(_lastPlayTimes.ContainsKey(name))
        {
            if(Time.time - _lastPlayTimes[name] < _timeInterval)
            {
                return;
            }

            _lastPlayTimes[name] = Time.time; 
        }
        
        CSoundControllerEffect effect = _pool.Get(transform.position, transform.rotation);

        if (effect == null)
        {
            _pool.ReturnFirst();
            effect = _pool.Get(transform.position, transform.rotation);
        }

        //번호가 다르면 누군가 ReturnFirst로 가져간 것
        int num = effect.Num = _index;

        _index++;

        if(_index > _soundCount)
        {
            _index = 0;
        }

        effect.Stop();

        //랜덤 피치 조절
        float ranAddPitch = UnityEngine.Random.Range(-_pitchInterval, _pitchInterval);

        effect.SetPitch(ranAddPitch);

        effect.SetVolume(_pool.GetActiveNum());

        effect.MuteVolume(_isMute);

        effect.PlayOneShot(name);
       
        while (effect.IsPlaying())
        {
            if (effect.Num != num)
            {
                return;
            }

            await UniTask.Yield(this.GetCancellationTokenOnDestroy());
        }

        if (effect.Num != num)
        {
            return;
        }
         
        _pool.Return(effect);

    }

    /// <summary>
    /// 뮤트 관련
    /// / 구독해서 사용한다
    /// </summary>
    /// <param name="mute"></param>
    private void MuteVolume(bool mute)
    {
        _isMute = mute;

        AllActiveMute();
    }

    private void AllActiveMute()
    {
        List<CSoundControllerEffect> pool = _pool.GetActiveList();

        for (int i = 0; i < pool.Count; i++)
        {
            pool[i].MuteVolume(_isMute);
        }
    }

    
    // 구독 관련

    private void TryBindSubscribe()
    { 
        if (CSoundManager.Instance == null || CSoundManager.Instance == _soundManager)
        { 
            return;
        }

        _soundManager = CSoundManager.Instance;
        _soundManager.MuteAudio += MuteVolume;
    }
    private void TryUnBindSubscribe()
    { 
        if (CSoundManager.Instance == null)
        { 
            return;
        }

        _soundManager.MuteAudio -= MuteVolume;
    } 
    #endregion

}
