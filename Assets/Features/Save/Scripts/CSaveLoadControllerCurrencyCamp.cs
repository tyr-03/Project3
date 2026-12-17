using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CSaveLoadControllerCurrencyCamp : CSaveLoadController<CCurrencyManager, CCurrencySaveData>
{ 
    [SerializeField] private CGachaManager _gacha;

    // CCurrencyManager.OnSaveRequested 구독 대상 (중복 구독 / 누락 방지)
    private CCurrencyManager _subscribedCurrency;
     
    private void Start()
    {
        if (CSaveLoadDatas.Instance == null || _gacha == null)
        {
            Debug.Log("인스펙터 확인");
            return;
        }

        _saveData = CSaveLoadDatas.Instance.CurrencySaveData;

        InitData(_saveData, default, _saveData);

        // OnEnable 시점에 CCurrencyManager가 아직 Awake 전이었으면 여기서 다시 구독
        SubscribeCurrency();
    }

    private void OnEnable()
    {
        SubscribeCurrency();

        _gacha.OnWeaponGacha += SaveData;
        _gacha.OnCompanionGacha += SaveData; 
    }

    private void OnDisable()
    {
        UnsubscribeCurrency();

        _gacha.OnWeaponGacha -= SaveData;
        _gacha.OnCompanionGacha -= SaveData;
       
    } 

    /// <summary>
    /// 재화가 바뀔 때마다(강화 비용 사용, 가챠 조각 획득 등) 자동 저장되도록 연결
    /// 씬을 옮기면 재화 컨트롤러가 저장 파일을 다시 불러오므로, 저장하지 않은 사용분이 되돌아가는 것을 막는다.
    /// </summary>
    private void SubscribeCurrency()
    {
        CCurrencyManager currency = CCurrencyManager.Instance;

        if (currency == null || currency == _subscribedCurrency)
        {
            return;
        }

        UnsubscribeCurrency();

        currency.OnSaveRequested += SaveData;
        _subscribedCurrency = currency;
    }

    private void UnsubscribeCurrency()
    {
        if (_subscribedCurrency == null)
        {
            return;
        }

        _subscribedCurrency.OnSaveRequested -= SaveData;
        _subscribedCurrency = null;
    }
}
