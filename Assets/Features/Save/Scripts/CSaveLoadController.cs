using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Playables;

public class CSaveLoadController : MonoBehaviour
{
    //메인 씬에서 직접 참조하여 사용

    [SerializeField] private CPlayerStat _player;

    #region 내부 변수
    private CPlayerData _playerData = new CPlayerData();
    private bool _firstPauseReturn = false;
    #endregion
 
    private void Start()
    { 
        if(_player == null)
        {
            Debug.Log("인스펙터가 비어있다");
            return;
        }

        InitData(_playerData, _player, _playerData);
    }
     
    private void OnApplicationPause(bool pause)
    {
        if(!_firstPauseReturn)
        {
            _firstPauseReturn = true;
            return;
        }
        CSaveLoadManager.Instance.SaveData(_playerData); 
    }
    private void OnApplicationQuit()
    { 
        CSaveLoadManager.Instance.SaveData(_playerData); 
    }

    private void InitData<TGameData, TSaveData>(CDataStorage<TGameData, TSaveData> data, TGameData gamedata, TSaveData savedata)
       where TGameData : class where TSaveData : class
    {
        CSaveLoadManager.Instance.LoadData(data);
        data.InjectReference(gamedata);
        data.InjectData(savedata); 
    }

}
