using System;
using UnityEngine;

public class CSaveLoadControllerCurrency : CSaveLoadController<CCurrencyManager, CCurrencySaveData>
{
    [SerializeField] CCurrencyControllerMain _currency;

    protected override void Start()
    {
        base.Start();

        InitData(_saveData, _gameData, _saveData);

        if (_currency == null )
        {
            Debug.Log("인스펙터 확인");
        }
        
    }

    private void OnEnable()
    {
        _currency.OnStageEnd += SaveData;
    }

    private void OnDisable()
    {
        _currency.OnStageEnd -= SaveData;
    }

    private void SaveData()
    {
        _saveData.RefreshData();
        CSaveLoadManager.Instance.SaveData(_saveData); 
    }
}
