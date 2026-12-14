using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CSaveLoadControllerCurrencyCamp : CSaveLoadController<CCurrencyManager, CCurrencySaveData>
{ 
    [SerializeField] CGachaManager _gacha;
     
    private void Start()
    {
        _saveData = CSaveLoadDatas.Instance.CurrencySaveData;

        InitData(_saveData, default, _saveData);
    }

    private void OnEnable()
    {
        _gacha.OnWeaponGacha += SaveData;
        _gacha.OnCompanionGacha += SaveData; 
    }

    private void OnDisable()
    {
        _gacha.OnWeaponGacha -= SaveData;
        _gacha.OnCompanionGacha -= SaveData;
       
    }

    private void SaveData()
    {
        _saveData.RefreshData();
        CSaveLoadManager.Instance.SaveData(_saveData);
    }

}
