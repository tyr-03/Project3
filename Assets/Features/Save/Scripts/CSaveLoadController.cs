using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Playables;

/// <summary>
/// 세이브가 필요한 클래스마다 개별적으로 상속하여 사용한다
/// 기본적으로 게임이 끝날 때, 일시정지 됐을 때 저장한다
/// </summary> 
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

    /// <summary>
    /// 데이터 불러오기, 참조 가져오기, 게임 데이터 덮어씌우기
    /// </summary>
    /// <param name="data">불러올 데이터</param>
    /// <param name="gamedata">참조할 데이터</param>
    /// <param name="saveData">덮어씌울 데이터</param>
    protected void InitData(CDataStorage<TGameData, TSaveData> data, TGameData gamedata = null, TSaveData saveData = null)
    {
        CSaveLoadManager.Instance.LoadData(data);
        data.InjectReference(gamedata); 
        data.InjectData(saveData);
    } 
}
