using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CSaveLoadControllerEquipment : CSaveLoadController<CEquipmentManager, CEquipmentSaveStorage>
{
    [SerializeField] private CGachaManager _gacha;

    // CEquipmentManager.OnSaveRequested 구독 대상 (중복 구독 / 누락 방지)
    private CEquipmentManager _subscribedEquipment;

    private void Start()
    {
        _saveData = CSaveLoadDatas.Instance.EquimentSaveStorage;

        InitData(_saveData, default, _saveData);

        if (_gacha == null)
        {
            Debug.Log("인스펙터 확인");
        }

        // OnEnable 시점에 CEquipmentManager가 아직 Awake 전이었으면 여기서 다시 구독
        SubscribeEquipment();
    }

    private void OnEnable()
    {
        SubscribeEquipment();

        if (_gacha != null)
        {
            _gacha.OnWeaponGacha += SaveData;
        }

    }

    private void OnDisable()
    {
        UnsubscribeEquipment();

        if (_gacha != null)
        {
            _gacha.OnWeaponGacha -= SaveData;

        }
    }

    /// <summary>
    /// 장비 변경 시 자동 저장되도록 연결
    /// 같은 씬에서 이 컨트롤러가 CEquipmentManager보다 먼저 활성화되면 OnEnable에서 Instance가 null이므로 Start에서 한 번 더 시도한다.
    /// </summary>
    private void SubscribeEquipment()
    {
        CEquipmentManager equipment = CEquipmentManager.Instance;

        if (equipment == null || equipment == _subscribedEquipment)
        {
            return;
        }

        UnsubscribeEquipment();

        equipment.OnSaveRequested += SaveData;
        _subscribedEquipment = equipment;
    }

    private void UnsubscribeEquipment()
    {
        if (_subscribedEquipment == null)
        {
            return;
        }

        _subscribedEquipment.OnSaveRequested -= SaveData;
        _subscribedEquipment = null;
    }

    private void SaveData()
    {
        // 불러오기(Start) 전에 저장 요청이 오면 건너뛴다
        if (_saveData == null || CSaveLoadManager.Instance == null)
        {
            return;
        }

        _saveData.RefreshData(); 
        CSaveLoadManager.Instance.SaveData(_saveData);
    }
}
