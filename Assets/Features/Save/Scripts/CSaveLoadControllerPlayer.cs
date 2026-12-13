using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//잘못 연결함
public class CSaveLoadControllerPlayer : CSaveLoadController<CPlayerStat, CPlayerSaveData>
{
    [SerializeField] CPlayerStat _player;
    private void Start()
    {  
        InitData(_saveData, _player, _saveData); 
    }
}
