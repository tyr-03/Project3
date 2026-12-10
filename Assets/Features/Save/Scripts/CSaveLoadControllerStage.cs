using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class CSaveLoadControllerStage : CSaveLoadController<CCombatManager, CStageSaveData>
{
    private void OnEnable()
    {
        _gameData.OnStageCleared += SaveStage;
    }

    private void OnDisable()
    {
        _gameData.OnStageCleared -= SaveStage;
    }

    private void SaveStage(CStageDataSO stage, int earnedGold)
    {
        _saveData.RefreshData(stage);
        CSaveLoadManager.Instance.SaveData(_saveData);  
    }
}
