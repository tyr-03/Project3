using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
 /// <summary>
 /// 저장할 데이터 묶음
 /// </summary>
 /// <typeparam name="TGameData"></typeparam>
 /// <typeparam name="TSaveData"></typeparam>
public abstract class CDataStorage<TGameData, TSaveData>
    where TGameData : class where TSaveData : class
{
    //저장될 이름
    protected string _name;
    protected TGameData _gameData;

    public string Name => _name;
    public TGameData GameData => _gameData;
     
    public void InjectReference(TGameData data)
    {
        _gameData = data;
    }
    public void InitializeData()
    {
        if (CSaveLoadManager.Instance == null)
        {
            return;
        }

        CSaveLoadManager.Instance.LoadInitalData(this);
    }

    protected abstract void InitData(); 
    public abstract void RefreshData();  
    
    public virtual void InjectData(TSaveData data = null)
    {
         
    }
   
}

[Serializable]
public class CPlayerSaveData : CDataStorage<CPlayerStat, CPlayerSaveData>
{ 
    //최종 스텟이 아니라 강화 정도를 저장해야 한다
    [SerializeField] private CombatStatData _statData = new CombatStatData();
     
    public CombatStatData StatData => _statData;
     
    public CPlayerSaveData()
    {
        InitData();
    }

    protected override void InitData()
    {
        _name = "PlayerData";
    }

    public override void RefreshData()
    {
        if (_gameData == null)
        {
            return;
        }
        _statData = _gameData.FinalStat; 
    }
    
    public override void InjectData(CPlayerSaveData data)
    { 
        //_data.ApplyData(_statData);
    }
}
 
[Serializable]
public class CInventorySaveData
{

}
[Serializable]
public class CEquipmentSaveStorage : CDataStorage<CEquipmentSaveData, CEquipmentSaveStorage>
{
    [SerializeField] CEquipmentSaveData _equipmentData;

    public CEquipmentSaveData EquipmentSaveData => _equipmentData;

    public CEquipmentSaveStorage()
    {
        InitData();
    }
    protected override void InitData()
    {
        _name = "EquipmentSaveData";
    }
    public override void RefreshData()
    {
        _equipmentData = CEquipmentManager.Instance.CreateSaveData();
    }
     
    public override void InjectData(CEquipmentSaveStorage data)
    {
        CEquipmentManager.Instance.ApplyData(_equipmentData);
    }
   
}

[Serializable]
public class CStageSaveData
{

}

[Serializable]
public class CUISaveData
{

}
[Serializable]
public class CCurrencySaveData : CDataStorage<CCurrencyRepositoryBase, CCurrencySaveData>
{
    [SerializeField] private static float _repliMaterial;
    [SerializeField] private static float _repliCore;

    public float RepliMaterial => _repliMaterial;
    public float RepliCore => _repliCore;

    public CCurrencySaveData()
    {
        InitData();
    }
    protected override void InitData()
    {
        _name = "CurrencySaveData";
    }
    public override void RefreshData()
    {
        _repliMaterial = _gameData.RepliMaterial;
        _repliCore = _gameData.RepliCore;
    }
     
    public override void InjectData(CCurrencySaveData data)
    {
        _gameData.ApplyData(data);
    }
}

[Serializable]
public class CPartySaveStorage : CDataStorage<CPartySaveData, CPartySaveStorage>
{
    [SerializeField] private CPartySaveData _partyData;

    public CPartySaveData PartySaveData => _partyData;

    public CPartySaveStorage()
    {
        InitData();
    }
    protected override void InitData()
    {
        _name = "PartySaveData";
    }
    public override void RefreshData()
    {
        _partyData = CPartyManager.Instance.CreateSaveData();
    }
     
    public override void InjectData(CPartySaveStorage data)
    { 
        CPartyManager.Instance.ApplyData(_partyData); 
    }
}
