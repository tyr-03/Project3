using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;


public enum ESoundName
{
    Master,
    BGM,
    Effect,
    UI
}
/// <summary>
/// 사운드 조절 UI와 믹서를 연결한다
/// </summary>
public class CSoundManager : MonoBehaviour
{ 
    [SerializeField] private AudioMixer _mixer;
 
    public static CSoundManager Instance {get; private set;}

    public AudioMixer Mixer => _mixer;

    //오디오 소스를 가진 곳에서 구독
    public Action<bool> MuteAudio;

    private Dictionary<ESoundName, string> _soundNameDi = new();
    private bool _isMute;

    private void Awake()
    {
        if(Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
         
        Instance = this;

        DontDestroyOnLoad(gameObject);

        InitSoundDi();
    }
     
    private void OnDestroy()
    {
        if (Instance != null && Instance == this)
        {
            Instance = null;
        }
    }
 
    private void OnEnable()
    {
        SceneManager.sceneLoaded += InitPosition;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= InitPosition;
    }
    private void Start()
    {
        InitPosition();
    }

    private void InitSoundDi()
    {
        foreach (ESoundName key in Enum.GetValues(typeof(ESoundName)))
        {
            _soundNameDi.Add(key, key.ToString());
        }
    }

    /// <summary>
    /// 씬이 시작할 때 프리팹의 오디오 소스 위치를 listener에게로 옮긴다
    /// </summary> 
    private void InitPosition(Scene scene = default, LoadSceneMode mode = default)
    {
        if(Camera.main == null)
        {
            return;
        }

        transform.position = Camera.main.transform.position;
    }
     
    public void SetVolume(ESoundName name, float amount)
    {
        _mixer.SetFloat(_soundNameDi[name], amount); 
    }

    public float GetVolume(ESoundName name)
    {
        float amount = 0;
        _mixer.GetFloat(_soundNameDi[name], out amount);

        return amount;
    }

    /// <summary>
    /// 이 함수를 호출하면 모든 사운드가 Mute된다
    /// </summary>
    public void MuteVolume()
    {
        _isMute = !_isMute;

        MuteAudio?.Invoke(_isMute); 
    }
     
}
