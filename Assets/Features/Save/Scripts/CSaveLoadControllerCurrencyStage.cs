using System;
using UnityEngine;

public class CSaveLoadControllerCurrencyStage : CSaveLoadController<CCurrencyManager,CCurrencySaveData>
{  
    public Action SaveCurrency;

    private void Start()
    {
        if (CSaveLoadDatas.Instance == null || CSaveLoadManager.Instance == null)
        {
            Debug.LogWarning("CSaveLoadDatas 또는 CSaveLoadManager가 없어 재화 저장/로드를 건너뜁니다.");
            return;
        }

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
        if(_saveData == null || CSaveLoadManager.Instance == null || CCurrencyManager.Instance == null)
        {
            return;
        }

        _saveData.RefreshData();
        CSaveLoadManager.Instance.SaveData(_saveData); 
    }
}
