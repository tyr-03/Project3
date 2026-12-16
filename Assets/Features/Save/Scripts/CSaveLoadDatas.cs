using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CSaveLoadDatas : MonoBehaviour
{
    public static CSaveLoadDatas Instance { get; private set; }

    private CPlayerSaveData _playerSaveData = new();
    private CEquipmentSaveStorage _equipmentSaveStorage = new();
    private CStageSaveData  _stageSaveData = new();
    private CCurrencySaveData _currencySaveData = new();
    private CPartySaveStorage _partySaveStorage = new();
     
    public CPlayerSaveData playerSaveData => _playerSaveData;
    public CEquipmentSaveStorage EquimentSaveStorage => _equipmentSaveStorage;
    public CStageSaveData StageSaveData => _stageSaveData;
    public CCurrencySaveData CurrencySaveData => _currencySaveData;
    public CPartySaveStorage PartySaveStorage => _partySaveStorage;

    private void Awake()
    {
        if(Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        DontDestroyOnLoad(gameObject);
         
    }

    private void OnDestroy()
    {
        if(Instance != null && Instance == this)
        {
            Instance = null;
        }
    }
}
