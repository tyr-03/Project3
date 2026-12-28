
using System; 
using UnityEngine;
using UnityEngine.SceneManagement;

public class CSoundControllerBGM : CSoundController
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
    protected override void OnEnable()
    {
        base.OnEnable();

        SceneManager.sceneLoaded += SceneChanged;
    }

    protected override void OnDisable()
    {
        base.OnDisable();

        SceneManager.sceneLoaded -= SceneChanged;
    }

    public void SceneChanged(Scene scene, LoadSceneMode loadSceneMode)
    {
        foreach(ESceneName name in Enum.GetValues(typeof(ESceneName)))
        {
            if(scene.name == name.ToString())
            {
                PlayOtherBackGround(scene.name);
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
