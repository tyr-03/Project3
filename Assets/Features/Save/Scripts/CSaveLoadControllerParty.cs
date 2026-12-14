using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CSaveLoadControllerParty : CSaveLoadController<CPartyManager, CPartySaveStorage>
{
    [SerializeField] private CGachaManager _gacha;

    private void Start()
    {
        _saveData = CSaveLoadDatas.Instance.PartySaveStorage;

        InitData(_saveData, default, _saveData);

        if (_gacha == null)
        {
            Debug.Log("인스펙터 확인");
        }
         
    }

    private void OnEnable()
    {
        if (CPartyManager.Instance != null)
        {
            CPartyManager.Instance.OnSaveRequested += SaveData;
        }

        if (_gacha != null)
        {
            _gacha.OnCompanionGacha += SaveData;
        }
    }
    private void OnDisable()
    {
        if (CPartyManager.Instance != null)
        {
            CPartyManager.Instance.OnSaveRequested -= SaveData;
        }

        if (_gacha != null)
        {
            _gacha.OnCompanionGacha -= SaveData;
        }
    }
    
    private void SaveData()
    {
        _saveData.RefreshData();
        CSaveLoadManager.Instance.SaveData(_saveData);
    }
}
