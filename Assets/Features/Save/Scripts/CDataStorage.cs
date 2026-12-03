using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
 
public abstract class CDataStorage<TGameData, TSaveData>
    where TGameData : class where TSaveData : class
{
    protected string _name;
    protected TGameData _data;

    public string Name => _name;
    public TGameData Data => _data;

    protected abstract void InitData();
    public abstract void RefreshData();

    public void InjectReference(TGameData data)
    {
        _data = data;
    }

    public virtual void InjectData(TSaveData data)
    {

    }
}

[Serializable]
public class CPlayerData : CDataStorage<CTestPlayer, CPlayerData>
{
    [SerializeField] private float gold;

    //Test
    public float Gold
    {
        get { return gold; }
        set { gold = value; }
    }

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

        gold = _data.gold;
    }

    public override void InjectData(CPlayerData data)
    {
        _data.GetData(data);
    }
}

[Serializable]
public class CGachaData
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
