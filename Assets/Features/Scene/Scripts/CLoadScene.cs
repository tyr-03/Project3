using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CLoadScene : MonoBehaviour
{ 
    public void LoadStage()
    {
        CSceneManager.Instance.LoadScene(ESceneName.Stage);
    }
    public void LoadCamp()
    {
        CSceneManager.Instance.LoadScene(ESceneName.Camp);
    }
    public void LoadMain()
    {
        CSceneManager.Instance.LoadScene(ESceneName.Main);
    }
}
