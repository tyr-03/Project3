using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Playables;

public class CSaveLoadControllerTest<TGameData, TSaveData> : MonoBehaviour
    where TGameData : class where TSaveData : CDataStorage<TGameData, TSaveData>, new()
{
    //메인 씬에서 직접 참조하여 사용

    [SerializeField] private TGameData _gameData;

    #region 내부 변수
    private TSaveData _saveData = new();
    private bool _firstPauseReturn = false;
    #endregion


    private void Start()
    {
        if (_gameData == null)
        {
            Debug.Log("인스펙터가 비어있다");
            return;
        }

        InitData(_saveData, _gameData, _saveData);
    }

    protected virtual void OnApplicationPause(bool pause)
    {
        if (!_firstPauseReturn)
        {
            _firstPauseReturn = true;
            return;
        }
        CSaveLoadManager.Instance.SaveData(_saveData);
    }
    protected virtual void OnApplicationQuit()
    {
        CSaveLoadManager.Instance.SaveData(_saveData);
    }

    private void InitData(CDataStorage<TGameData, TSaveData> data, TGameData gamedata, TSaveData savedata)
    {
        CSaveLoadManager.Instance.LoadData(data);
        data.InjectReference(gamedata);
        data.InjectData(savedata);
    }

}
