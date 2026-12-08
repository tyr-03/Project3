using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine; 

/// <summary>
/// 필요한 씬마다 생성하여 사용
/// </summary>
public class CCurrencyRepositoryBase : MonoBehaviour, ISaveData<CCurrencySaveData>
{ 
    protected static float _repliMaterial;
    protected static float _repliCore;

    public float RepliMaterial => _repliMaterial;
    public float RepliCore => _repliCore;
     
    protected virtual void Awake()
    {
        // TODO
        // 연결 
    }

    // 다른 곳에 구독하여 사용 
    public bool UpdateMaterial(float Material)
    {
        if(_repliMaterial + Material < 0f)
        {
            return false;
        }

        _repliMaterial += Material; 

        return true;
    }
    
    public bool UpdateCore(float Core)
    {
        if (_repliCore + Core < 0f)
        {
            return false;
        }

        _repliCore += Core;

        return true;
    }

    public void ApplyData(CCurrencySaveData data)
    {
        _repliMaterial = data.RepliMaterial;
        _repliCore = data.RepliCore;
    }

}
