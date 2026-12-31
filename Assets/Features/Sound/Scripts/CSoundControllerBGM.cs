using UnityEngine;
using UnityEngine.SceneManagement;

public class CSoundControllerBGM : CSoundMiddleContoller<ESceneName>
{
    private AudioClip preClip;

    public static CSoundControllerBGM Instance { get; private set; }
     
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

    protected override void Start()
    {
        base.Start();

        FadeIn();
    }

    protected override void OnDestroy()
    {
        if (Instance != null && Instance == this)
        {
            Instance = null;
        }

        base.OnDestroy();
    }
    private void OnEnable()
    {
        
        SceneManager.sceneLoaded += SceneChanged;
    }

    private void OnDisable()
    {
        
        SceneManager.sceneLoaded -= SceneChanged;
    }

    public void SceneChanged(Scene scene, LoadSceneMode loadSceneMode)
    {
        foreach(var val in _soundDi)
        {
            if(scene.name == val.Value)
            { 
                PlayOtherBackGround(val.Value);
                return;
            }
        }

        Debug.Log("맞는 씬 이름이 없다");
    }
     
    public void PlayOtherBackGround(string name)
    {
        _source.clip = _soundClip.Clips[name];
        
        _source.Play();
    }

    public void PlayTemBackGround(string name)
    {
        preClip = _source.clip;

        PlayOtherBackGround(name); 
    }

    public void PlayPreBackGround()
    {
        if(preClip == null)
        {
            return;
        }

        _source.clip = preClip;

        _source.Play();
    }

}
