using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//잘못 연결함
public class CSaveLoadControllerPlayer : CSaveLoadController<CPlayerStat, CPlayerSaveData>
{
    [SerializeField] CPlayerStat _player;
    private void Start()
    {
        _saveData = CSaveLoadDatas.Instance.playerSaveData;

        InitData(_saveData, _player, _saveData); 
    }
}
