using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Playables;

public class CSaveLoadController : MonoBehaviour
{
    //메인 씬에서 직접 참조

    [SerializeField] private CTestPlayer player;

    #region 내부 변수
    private CPlayerData _playerData = new CPlayerData();
    private bool _firstPauseReturn = false;
    #endregion
     
    private void Start()
    {
        CSaveLoadManager.Instance.LoadData(_playerData);
        _playerData.InjectReference(player);
        _playerData.InjectData(_playerData);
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
    
}
