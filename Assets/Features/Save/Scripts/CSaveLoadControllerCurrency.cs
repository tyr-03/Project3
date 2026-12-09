using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CSaveLoadControllerCurrency : CSaveLoadController<CCurrencyRepositoryBase, CCurrencySaveData>
{

    protected override void Start()
    {
        base.Start();

        InitData(_saveData, _gameData, _saveData);
    }

 
}
