using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine; 

/// <summary>
/// 필요한 씬마다 생성하여 사용
/// </summary>
public class CCurrencyRepositoryBase : MonoBehaviour, ISaveData<CCurrencySaveData>
{ 
    
    protected static CCurrencyContainer _container = new();

    public CCurrencyContainer Container => _container;

    protected virtual void Awake()
    {
        // TODO
        // 연결 
    }

    // 다른 곳에 구독하여 사용 
    public bool UpdateMaterial(float Material)
    {
        if(_container.RepliMaterial + Material < 0f)
        {
            return false;
        }
         
        _container.RepliMaterial += Material; 

        return true;
    }
    
    public bool UpdateCore(float Core)
    {
        if (_container.RepliCore + Core < 0f)
        {
            return false;
        }

        _container.RepliCore += Core;

        return true;
    }
     
    public void ApplyData(CCurrencySaveData data)
    {
        _container = data.Container;
    }

    
}

[Serializable]
public class CCurrencyContainer
{
    //골드 다이아
    public static float _repliMaterial;
    public static float _repliCore;

    //조각
    public static float _comCFrag;
    public static float _comRFrag;
    public static float _comSRFrag;
    public static float _comSSRFrag;

    public static float _weaponCFrag;
    public static float _weaponRFrag;
    public static float _weaponSRFrag;
    public static float _weaponSSRFrag;

    public float RepliMaterial { get; set; }
    public float RepliCore { get; set; }
    public float ComCFrag { get; set; }
    public float ComRFrag { get; set; }
    public float ComSRFrag { get; set; }
    public float ComSSRFrag { get; set; }
    public float WeaponCFrag { get; set; }
    public float WeaponRFrag { get; set; }
    public float WeaponSRFrag { get; set; }
    public float WeaponSSRFrag { get; set; }
}
