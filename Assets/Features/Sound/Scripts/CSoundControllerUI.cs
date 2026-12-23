
using UnityEngine;

public class CSoundControllerUI : CSoundController
{
    public static CSoundControllerUI Instance { get; private set; }
     
    protected override void Awake()
    { 
        if(Instance != null && Instance != this)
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

    /// <summary>
    /// 버튼에 String을 입력하여 연결
    /// </summary>
    /// <param name="name"></param>
    public void PlayUISound(string name)
    {
        if(!_soundClip.Clips.ContainsKey(name))
        { 
            Debug.Log("잘못된 키 입력");
            return; 
        }

        _source.PlayOneShot(_soundClip.Clips[name]);
    }
}
