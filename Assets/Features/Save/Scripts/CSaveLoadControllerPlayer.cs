using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//잘못 연결함
public class CSaveLoadControllerPlayer : CSaveLoadController<CPlayerStat, CPlayerSaveData>
{

    protected override void Start()
    {
        base.Start();

        InitData(_saveData, _gameData, _saveData);
         
    }
}
