using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CSaveLoadControllerEquipment : CSaveLoadController<CEquipmentSaveData, CEquipmentSaveStorage>
{
    [SerializeField] private CGachaManager _gacha;
    protected override void Start()
    {
        base.Start();

        if (_gacha == null)
        {
            Debug.Log("인스펙터 확인");
        }

    }

    private void OnEnable()
    {
        if(CEquipmentManager.Instance != null)
        {
            CEquipmentManager.Instance.OnSaveRequested += () => 
            { _saveData.RefreshData(); CSaveLoadManager.Instance.SaveData(_saveData); };
        }

        if (_gacha != null)
        {
            _gacha.OnWeaponGacha += () =>
            { _saveData.RefreshData(); CSaveLoadManager.Instance.SaveData(_saveData); };
        }

    }


    private void OnDestroy()
    {
        if(CEquipmentManager.Instance != null)
        {
            CEquipmentManager.Instance.OnSaveRequested -= () => 
            { _saveData.RefreshData(); CSaveLoadManager.Instance.SaveData(_saveData); };
        }

        if (_gacha != null)
        {
            _gacha.OnWeaponGacha -= () =>
            { _saveData.RefreshData(); CSaveLoadManager.Instance.SaveData(_saveData); };
        }
    } 
}
