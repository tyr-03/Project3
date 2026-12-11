using System;
using UnityEngine;

public class CSaveLoadControllerCurrency : CSaveLoadController<CCurrencyManager, CCurrencySaveData>
{ 
    public Action SaveCurrency;

    protected override void Start()
    {
        base.Start(); 
        
        InitData(_saveData, _gameData, _saveData); 
    }

    private void OnEnable()
    {
        SaveCurrency += SaveData; 
    }

    private void OnDisable()
    {
        SaveCurrency -= SaveData; 
    }

    private void SaveData()
    {
        _saveData.RefreshData();
        CSaveLoadManager.Instance.SaveData(_saveData); 
    }
}
