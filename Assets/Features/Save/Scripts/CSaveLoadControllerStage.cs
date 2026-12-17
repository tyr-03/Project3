using UnityEngine;

public class CSaveLoadControllerStage : CSaveLoadController<CCombatManager, CStageSaveData>
{
    [SerializeField] private CCombatManager _combatManager;

    private void Start()
    {
        if (CSaveLoadDatas.Instance == null || CSaveLoadManager.Instance == null)
        {
            Debug.LogWarning("CSaveLoadDatas 또는 CSaveLoadManager가 없어 스테이지 저장/로드를 건너뜁니다.");
            return;
        }

        _saveData = CSaveLoadDatas.Instance.StageSaveData;
        InitData(_saveData, _combatManager, _saveData); 
    }


    private void OnEnable()
    {
        if (_combatManager == null)
        {
            return;
        }

        _combatManager.OnStageCleared += SaveStage;
    }

    private void OnDisable()
    {
        if (_combatManager == null)
        {
            return;
        }
        _combatManager.OnStageCleared -= SaveStage;
    }

    private void SaveStage(CStageDataSO stage, int earnedGold)
    {
        if(_saveData == null || CSaveLoadManager.Instance == null)
        {
            return;
        }

        _saveData.RefreshData(stage);
        CSaveLoadManager.Instance.SaveData(_saveData);  
    }
}
