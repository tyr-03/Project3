using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEditor.Experimental.GraphView.GraphView;

public class CSaveLoadControllerCurrencyCamp : CSaveLoadController<CCurrencyManager, CCurrencySaveData>
{ 
    [SerializeField] private CGachaManager _gacha;
     
    private void Start()
    {
        if (CSaveLoadDatas.Instance == null || _gacha == null)
        {
            Debug.Log("인스펙터 확인");
            return;
        }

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
}
