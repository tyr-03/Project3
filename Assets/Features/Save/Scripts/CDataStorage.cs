using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
 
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
   
     
    public virtual void InjectData()
    {
         
    }
}

[Serializable]
public class CPlayerData : CDataStorage<CPlayerStat, CPlayerData>
{ 
    //최종 스텟이 아니라 강화 정도를 저장해야 한다
    [SerializeField] private CombatStatData _statData = new CombatStatData();
     
    public CombatStatData StatData => _statData;
     
    public CPlayerData()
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
    
    public override void InjectData()
    { 
        //_data.ApplyData(_statData);
    }
}
 
[Serializable]
public class CInventoryData
{

}
[Serializable]
public class CEquipmentWindowData
{

}

[Serializable]
public class CStageData
{

}

[Serializable]
public class CUIData
{

}
[Serializable]
public class CCurrencyData
{

}
[Serializable]
public class CPartyStorage : CDataStorage<CPartySaveData, CPartyStorage>
{
    [SerializeField] private CPartySaveData _partyData;

    public CPartySaveData PartySaveData => _partyData;

    public CPartyStorage()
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
     
    public override void InjectData()
    {
        CPartyManager.Instance.ApplyData(_partyData);
    }
}
