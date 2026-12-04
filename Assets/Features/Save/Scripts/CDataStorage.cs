using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
 
public abstract class CDataStorage<TGameData, TSaveData>
    where TGameData : class where TSaveData : class
{
    //저장될 이름
    protected string _name;
    protected TGameData _data;

    public string Name => _name;
    public TGameData Data => _data;
     
    public void InjectReference(TGameData data)
    {
        _data = data;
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
   
     
    public virtual void InjectData(TSaveData data)
    {
         
    }
}

[Serializable]
public class CPlayerData : CDataStorage<CTestPlayer, CPlayerData>
{
    //Test Field
    [SerializeField] private float _gold;
     
    public float Gold => _gold; 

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
        if (_data == null)
        {
            return;
        }

        _gold = _data.Gold;
    }
    
    public override void InjectData(CPlayerData data)
    {
        _data.ApplyData(data);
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
