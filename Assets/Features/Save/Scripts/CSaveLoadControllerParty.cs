using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CSaveLoadControllerParty : CSaveLoadController<CPartySaveData, CPartySaveStorage>
{ 
    protected override void Start()
    { 
        base.Start();
        
        InitData(_saveData);
         
        if(CPartyManager.Instance != null)
        {
            CPartyManager.Instance.OnSaveRequested += () =>
            { _saveData.RefreshData(); CSaveLoadManager.Instance.SaveData(_saveData); };
        }
        
    }

    private void OnDestroy()
    {
        if(CPartyManager.Instance != null)
        {
            CPartyManager.Instance.OnSaveRequested -= () =>
            { _saveData.RefreshData(); CSaveLoadManager.Instance.SaveData(_saveData); };
        }
    }

}
