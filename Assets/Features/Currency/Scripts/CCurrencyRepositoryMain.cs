using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SocialPlatforms.Impl;

public class CCurrencyRepositoryMain : CCurrencyRepositoryBase 
{
    [SerializeField] CCombatManager _combat;

    protected override void Awake()
    {
        //구독
        _combat.OnSessionGoldChanged += GetCurrencyFromEnemy;
        _combat.OnStageCleared += GetCurrencyStageClear; 
    }
     
    private void OnDestroy()
    {
        //구독 해제
        _combat.OnSessionGoldChanged -= GetCurrencyFromEnemy;
        _combat.OnStageCleared -= GetCurrencyStageClear;
    }
     
    public void GetCurrencyStageClear(CStageDataSO stage, int getMaterial)
    {
        AddMaterial(stage.ClearCoreReward);
    }
    public void GetCurrencyFromEnemy(int getMaterial)
    {
        
        Container.RepliMaterial = getMaterial;  
    }

}
