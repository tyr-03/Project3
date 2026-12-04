using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

[Serializable]
public class CTestPlayer : MonoBehaviour , ISaveData<CPlayerData>
{
    private float _gold;
     
    public float Gold => _gold;
 
    public void ApplyData(CPlayerData data)
    {
        _gold = data.Gold;
    }  
}
