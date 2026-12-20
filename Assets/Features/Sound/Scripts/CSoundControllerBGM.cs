
using System; 
using UnityEngine;
using UnityEngine.SceneManagement;

public class CSoundControllerBGM : CSoundController
{
   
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


}
