using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Playables;

/// <summary>
/// 세이브가 필요한 클래스마다 개별적으로 상속하여 사용한다
/// </summary>
/// <typeparam name="TGameData"></typeparam>
/// <typeparam name="TSaveData"></typeparam>
public class CSaveLoadController<TGameData, TSaveData> : MonoBehaviour
    where TGameData : class where TSaveData : CDataStorage<TGameData, TSaveData>, new()
{
    //메인 씬에서 직접 참조하여 사용

    [SerializeField] protected TGameData _gameData;

    #region 내부 변수
    protected TSaveData _saveData = new(); 
    #endregion
     
    protected virtual void Start()
    {
        if (_gameData == null)
        {
            Debug.Log("인스펙터가 비어있다");
            return;
        } 
    }

    protected virtual void OnApplicationPause(bool pause)
    {  
        if(pause)
        {
            CSaveLoadManager.Instance.SaveData(_saveData);
        } 
    }

    protected virtual void OnApplicationQuit()
    {
        CSaveLoadManager.Instance.SaveData(_saveData);
    }

    protected void InitData(CDataStorage<TGameData, TSaveData> data, TGameData gamedata, TSaveData saveData = null)
    {
        CSaveLoadManager.Instance.LoadData(data);
        data.InjectReference(gamedata);

        if(saveData == null)
        {
            data.InjectData();
            return;
        }

        data.InjectData(saveData);
    }
    protected void InitData(CDataStorage<TGameData, TSaveData> data)
    {
        CSaveLoadManager.Instance.LoadData(data);
        data.InjectData();
    }

}
