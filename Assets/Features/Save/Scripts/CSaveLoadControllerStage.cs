using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class CSaveLoadControllerStage : CSaveLoadController<CCombatManager, CStageSaveData>
{
    [SerializeField] private CCombatManager _combatManager;

    private void Start()
    {
        //TODO
        //저장된 데이터 주입하기 필요

        _saveData = CSaveLoadDatas.Instance.StageSaveData;

        InitData(_saveData, _combatManager); 
    }


    private void OnEnable()
    {
        _combatManager.OnStageCleared += SaveStage;
    }

    private void OnDisable()
    {
        _combatManager.OnStageCleared -= SaveStage;
    }

    private void SaveStage(CStageDataSO stage, int earnedGold)
    {
        if(CSaveLoadManager.Instance == null)
        {
            return;
        }

        _saveData.RefreshData(stage);
        CSaveLoadManager.Instance.SaveData(_saveData);  
    }
}
