 using UnityEngine;

public class CSaveLoadControllerCurrency : CSaveLoadController<CCurrencyManager, CCurrencySaveData>
{

    protected override void Start()
    {
        base.Start();
         
        InitData(_saveData, _gameData, _saveData);
    }
     
}
