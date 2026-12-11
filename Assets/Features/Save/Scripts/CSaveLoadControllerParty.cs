using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CSaveLoadControllerParty : CSaveLoadController<CPartySaveData, CPartySaveStorage>
{
    [SerializeField] private CGachaManager _gacha;

    protected override void Start()
    { 
        base.Start();
        
        InitData(_saveData);

        if (_gacha == null)
        {
            Debug.Log("인스펙터 확인");
        }
         
    }

    private void OnEnable()
    {
        if (CPartyManager.Instance != null)
        {
            CPartyManager.Instance.OnSaveRequested += () =>
            { _saveData.RefreshData(); CSaveLoadManager.Instance.SaveData(_saveData); };
        }

        if (_gacha != null)
        {
            _gacha.OnCompanionGacha += () =>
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

        if (_gacha != null)
        {
            _gacha.OnCompanionGacha -= () =>
            { _saveData.RefreshData(); CSaveLoadManager.Instance.SaveData(_saveData); };
        }
    }

}
