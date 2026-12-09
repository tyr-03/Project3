using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using UnityEngine; 

/// <summary>
/// 필요한 씬마다 생성하여 사용
/// </summary>
public class CCurrencyRepositoryBase : MonoBehaviour, ISaveData<CCurrencySaveData>
{

    private static CCurrencyRepositoryBase _instance;
    protected static CCurrencyContainer _container = new();

    public static CCurrencyRepositoryBase Instance => _instance;
     
    public CCurrencyContainer Container => _container;
     
    protected virtual void Awake()
    {
        if(_instance != null && _instance !=  this)
        {
            Destroy(gameObject);
        }
        
        
        _instance = this;

        // TODO
        // 연결 
    }
    private void OnDestroy()
    {
        if(_instance != null)
        {
            _instance = null;
        }
    }

    // 다른 곳에 구독하여 사용 
    public bool AddMaterial(int Material)
    {
        if(Material < 0f)
        {
            return false;
        }
         
        _container.RepliMaterial += Material; 

        return true;

        
    }
    public bool SpendMaterial(int Material)
    {
        if(_container.RepliMaterial - Material < 0f)
        {
            return false;
        }
         
        _container.RepliMaterial -= Material; 

        return true;  
    }
    
    public bool AddCore(int Core)
    {
        if (Core < 0f)
        {
            return false;
        }

        _container.RepliCore += Core;

        return true;
    }
    public bool SpendCore(int Core)
    {
        if (_container.RepliCore - Core < 0f)
        {
            return false;
        }

        _container.RepliCore -= Core;

        return true;
    }
     
    public void ApplyData(CCurrencySaveData data)
    { 
        _container = data.Container;
    }

    //public int GetCompanionPieces(Grade grade)
    //{
    //    switch (grade)
    //    {
    //        case Grade.C:
    //            return Container.ComCFrag;
    //        case Grade.R:
    //            return Container.ComRFrag;
    //        case Grade.SR:
    //            return Container.ComSRFrag;
    //        case Grade.SSR:
    //            return Container.ComSSRFrag;
    //        default:
    //            //예외
    //            return -1;
    //    }
    //}
    //public int GetWeaponPieces(Grade grade)
    //{
    //    switch (grade)
    //    {
    //        case Grade.C:
    //            return Container.WeaponCFrag;
    //        case Grade.R:
    //            return Container.WeaponRFrag;
    //        case Grade.SR:
    //            return Container.WeaponSRFrag;
    //        case Grade.SSR:
    //            return Container.WeaponSSRFrag;
    //        default:
    //            //예외
    //            return -1;
    //    }
    //}
    //
    //public bool AddCompanionPieces(Grade grade, int amount)
    //{
    //    switch (grade)
    //    {
    //        case Grade.C:
    //            return TryAdd(ref Container.ComCFrag, amount);
    //        case Grade.R:
    //            return TryAdd(ref Container.ComRFrag, amount);
    //        case Grade.SR:
    //            return TryAdd(ref Container.ComSRFrag, amount);
    //        case Grade.SSR:
    //            return TryAdd(ref Container.ComSSRFrag, amount);
    //        default:
    //            return false;
    //    }
    //
    //}
    //public bool AddWeaponPieces(Grade grade, int amount)
    //{
    //    switch (grade)
    //    {
    //        case Grade.C:
    //            return TryAdd(ref Container.WeaponCFrag, amount);
    //        case Grade.R:
    //            return TryAdd(ref Container.WeaponRFrag, amount);
    //        case Grade.SR:
    //            return TryAdd(ref Container.WeaponSRFrag, amount);
    //        case Grade.SSR:
    //            return TryAdd(ref Container.WeaponSSRFrag, amount);
    //        default:
    //            return false;
    //    }
    //
    //}
    //
    //public bool TrySpendWeaponPieces(Grade grade, int amount)
    //{
    //    switch (grade)
    //    {
    //        case Grade.C:
    //            return TrySpend(ref Container.WeaponCFrag, amount);
    //        case Grade.R:
    //            return TrySpend(ref Container.WeaponRFrag, amount);
    //        case Grade.SR:
    //            return TrySpend(ref Container.WeaponSRFrag, amount);
    //        case Grade.SSR:
    //            return TrySpend(ref Container.WeaponSSRFrag, amount);
    //        default:
    //            return false;
    //    }
    //}
    //public bool TrySpendConpamionPieces(Grade grade, int amount)
    //{
    //    switch (grade)
    //    {
    //        case Grade.C:
    //            return TrySpend(ref Container.ComCFrag, amount);
    //        case Grade.R:
    //            return TrySpend(ref Container.ComRFrag, amount);
    //        case Grade.SR:
    //            return TrySpend(ref Container.ComSRFrag, amount);
    //        case Grade.SSR:
    //            return TrySpend(ref Container.ComSSRFrag, amount);
    //        default:
    //            return false;
    //    }
    //}

    public bool TrySpendPieces(Grade grade, int amount)
    {
         
        if (_container.PieceData[grade] - amount < 0)
        {
            return false;
        }
         
        _container.PieceData[grade] -= amount;

        return true;
    }
    public bool TryAddPieces(Grade grade, int amount)
    {
        if (amount < 0)
        {
            return false;
        }

        _container.PieceData[grade] = amount;
          
        return true;
    }

    public int TryGetPieces(Grade grade)
    {
         return _container.PieceData[grade];
    }

   //private bool TryAdd(ref int value, int amount)
   //{
   //    if (amount < 0)
   //    {
   //        return false;
   //    }
   //
   //    value += amount;
   //
   //    return true;
   //}
   //private bool TrySpend(ref int value, int amount)
   //{
   //    if (value - amount < 0)
   //    {
   //        return false;
   //    }
   //
   //    value -= amount;
   //
   //    return true;
   //}
}

public class CCurrencyContainer
{
    //골드 다이아
    public int RepliMaterial;
    public int RepliCore;

    //조각
   //public int ComCFrag;
   //public int ComRFrag;
   //public int ComSRFrag;
   //public int ComSSRFrag;
   //
   //public int WeaponCFrag;
   //public int WeaponRFrag;
   //public int WeaponSRFrag;
   //public int WeaponSSRFrag;

    public Dictionary<Grade, int> PieceData;

    List<Grade> GradeList;
    List<int> PieceList;

    public void SeperateToList()
    {
        int num = 0;

        foreach (var data in PieceData)
        {
            GradeList[num] = data.Key;
            PieceList[num] = data.Value;

            num++;
        }
    }

    public void CombineToDictionary()
    {
        for(int i = 0; i < PieceData.Count; i++)
        {
            PieceData[GradeList[i]] = PieceList[i];
        }
    }
    public CCurrencyContainer()
    {
        CreatePieceData();
    }
    public void CreatePieceData()
    {
        int num = 0;

        foreach (var data in CGameDatabase.Instance.AllCompanions)
        {
            PieceData.Add(data.grade, 0);

            GradeList.Add(data.grade);
            PieceList.Add(0);

            num++;  
        }
    } 
}
