using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CSaveLoadControllerPartyTest : CSaveLoadControllerTest<CPartySaveData, CPartyStorage>
{ 
    protected override void Start()
    {
        base.Start();

        CPartyManager.Instance.OnSaveRequested += () => { _saveData.RefreshData(); CSaveLoadManager.Instance.SaveData(_saveData); }; 
    }

}
