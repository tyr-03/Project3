using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CSaveLoadControllerCurrencyVillage : CSaveLoadController<CCurrencyManager, CCurrencySaveData>
{ 
    public Action SaveCurrency;

    private void Start()
    {
        _saveData = CSaveLoadDatas.Instance.CurrencySaveData;

        InitData(_saveData, default, _saveData);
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
