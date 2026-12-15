using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CCurrencyControllerStage : MonoBehaviour
{ 
    [SerializeField] CCombatManager _combat;
    [SerializeField] CSaveLoadControllerCurrencyStage _save; 

    private void Awake()
    {
        if(_combat == null || _save == null)
        {
            Debug.Log("인스펙터 확인");
        } 
    }

    private void OnEnable()
    {
        if (_combat == null)
        {
            return;
        }

        _combat.OnStageCleared += ReceiveClearReward;
        _combat.OnStageFailed += ReceiveFailReward;
    }

    private void OnDisable()
    {
        if( _combat == null )
        {
            return;
        }

        _combat.OnStageCleared -= ReceiveClearReward;
        _combat.OnStageFailed -= ReceiveFailReward;
    }
     
    private void ReceiveClearReward(CStageDataSO stage, int earnedGold)
    {
        if(CCurrencyManager.Instance == null)
        {
            return;
        }

        CCurrencyManager.Instance.AddCore(stage.ClearCoreReward);
        CCurrencyManager.Instance.AddMaterial(earnedGold);
        CCurrencyManager.Instance.TryAddTicket(stage.ClearTicketReward);
         
        _save.SaveCurrency?.Invoke();
    }

    private void ReceiveFailReward(CStageDataSO stage, int earnedGold)
    {
        if (CCurrencyManager.Instance == null)
        {
            return;
        }

        CCurrencyManager.Instance.AddMaterial(earnedGold);
         
        _save.SaveCurrency?.Invoke();
    }
}
