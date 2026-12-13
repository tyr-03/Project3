using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CSaveLoadControllerEquipment : CSaveLoadController<CEquipmentManager, CEquipmentSaveStorage>
{
    [SerializeField] private CGachaManager _gacha;

    private void Start()
    {
        _saveData = CSaveLoadDatas.Instance.EquimentSaveStorage;

        InitData(_saveData, default, _saveData);

        if (_gacha == null)
        {
            Debug.Log("인스펙터 확인");
        }

    }

    private void OnEnable()
    {
        if (CEquipmentManager.Instance != null)
        {
            CEquipmentManager.Instance.OnSaveRequested += SaveData;
        }

        if (_gacha != null)
        {
            _gacha.OnWeaponGacha += SaveData;
        }

    }

    private void OnDisable()
    {
        if (CEquipmentManager.Instance != null)
        {
            CEquipmentManager.Instance.OnSaveRequested -= SaveData;
        }

        if (_gacha != null)
        {
            _gacha.OnWeaponGacha -= SaveData;

        }
    }
     
    private void SaveData()
    {
        _saveData.RefreshData(); 
        CSaveLoadManager.Instance.SaveData(_saveData);
    }
}
