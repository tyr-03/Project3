using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// 저장할 데이터 묶음
/// </summary>
/// <typeparam name="TGameData">실제 게임에서 실행되는 클래스</typeparam>
/// <typeparam name="TSaveData">세이브 로드 할 데이터를 저장하는 곳</typeparam>
public abstract class CDataStorage<TGameData, TSaveData>
{
    //저장될 이름
    protected string _name;
    protected TGameData _gameData;

    public string Name => _name;
    public TGameData GameData => _gameData;
     
    /// <summary>
    /// 클래스 참조
    /// </summary>
    /// <param name="data">참조할 데이터</param>
    public void InjectReference(TGameData data)
    {
        _gameData = data;
    }

    //초기화 할 때 사용
    public void InitializeData()
    {
        if (CSaveLoadManager.Instance == null)
        {
            return;
        }

        CSaveLoadManager.Instance.LoadInitalData(this);
    }
 
    /// <summary>
    /// 생성자에 들어갈 초기화 (저장할 이름을 필수로 쓴다)
    /// </summary>
    protected abstract void InitData();

     
    /// <summary>
    /// TGameData에서 TSaveData쪽으로 데이터를 덮어씌운다
    /// </summary>
    public virtual void RefreshData()
    {

    }

    /// <summary>
    /// TSaveData에서 TGameData쪽으로 데이터를 덮어씌운다
    /// </summary> 
    public virtual void InjectData(TSaveData data = default)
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
public class CEquipmentSaveStorage : CDataStorage<CEquipmentManager, CEquipmentSaveStorage>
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
public class CStageSaveData : CDataStorage<CCombatManager, CStageSaveData>
{
    [SerializeField] private float _progress;
    [SerializeField] private float _floorIndex;
    [SerializeField] private string _unlockFeatureId;
    public float Progress => _progress;
    public float FloorIndex => _floorIndex;
    public string LockFeatureId => _unlockFeatureId;

    public CStageSaveData()
    {
        InitData();
    }
    protected override void InitData()
    {
        _name = "StageSaveData";
    }
      
    public override void InjectData(CStageSaveData data)
    {
         
    }
    public void RefreshData(CStageDataSO stage)
    {
        _progress = _gameData.Progress;
        _floorIndex = stage.FloorIndex;
        _unlockFeatureId = stage.UnlockFeatureId;
    }
}

[Serializable]
public class CUISaveData
{

}
[Serializable]
public class CCurrencySaveData : CDataStorage<CCurrencyManager, CCurrencySaveData>
{ 
    [SerializeField] private CCurrencyContainer _container;

    public CCurrencyContainer Container => _container;
     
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
        CCurrencyManager.Instance.Container.ConvertToList(); 
        _container = CCurrencyManager.Instance.Container;
    }
     
    public override void InjectData(CCurrencySaveData data)
    { 
        if(_container == null || CCurrencyManager.Instance == null)
        {
            return;
        }

        // 불러온 컨테이너(_container)의 리스트를 딕셔너리로 옮겨야 조각 수량이 유지
        _container.ConvertToDictionary();
        CCurrencyManager.Instance.ApplyData(_container); 
    }
}

[Serializable]
public class CPartySaveStorage : CDataStorage<CPartyManager, CPartySaveStorage>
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
