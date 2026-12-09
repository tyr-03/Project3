using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CSaveLoadControllerEquipment : CSaveLoadController<CEquipmentSaveData, CEquipmentSaveStorage>
{

    protected override void Start()
    {
        base.Start();
        CEquipmentManager.Instance.OnSaveRequested += () => { _saveData.RefreshData(); CSaveLoadManager.Instance.SaveData(_saveData); };
    }


    private void OnDestroy()
    {
        if(CEquipmentManager.Instance != null)
        {
            CEquipmentManager.Instance.OnSaveRequested -= () => { _saveData.RefreshData(); CSaveLoadManager.Instance.SaveData(_saveData); };
        }
    }
}
