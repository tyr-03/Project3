using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//잘못 연결함
public class CSaveLoadControllerPlayer : CSaveLoadController<CPlayerStat, CPlayerSaveData>
{
    [SerializeField] CPlayerStat _player;
    private void Start()
    {
        if (CSaveLoadDatas.Instance == null || _player == null)
        {
            Debug.Log("인스펙터 확인");
            return;
        }

        _saveData = CSaveLoadDatas.Instance.playerSaveData;

        InitData(_saveData, _player, _saveData); 
    }
}
