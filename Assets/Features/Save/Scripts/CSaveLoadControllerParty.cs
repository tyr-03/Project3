using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 파티(보유 동료 + 편성) 저장/불러오기 컨트롤러
/// 편성/보유 목록이 바뀌면 CPartyManager.OnSaveRequested를 받아 JSON으로 자동 저장한다.
/// </summary>
public class CSaveLoadControllerParty : CSaveLoadController<CPartyManager, CPartySaveStorage>
{
    [SerializeField] private CGachaManager _gacha;

    // CPartyManager.OnSaveRequested 구독 여부 (중복 구독 / 누락 방지)
    private CPartyManager _subscribedParty;

    private void Start()
    {
        _saveData = CSaveLoadDatas.Instance.PartySaveStorage;

        InitData(_saveData, default, _saveData);

        if (_gacha == null)
        {
            Debug.Log("인스펙터 확인");
        }

        // OnEnable 시점에 CPartyManager가 아직 Awake 전이었으면 여기서 다시 구독
        SubscribeParty();
    }

    private void OnEnable()
    {
        SubscribeParty();

        if (_gacha != null)
        {
            _gacha.OnCompanionGacha += SaveData;
        }
    }
    private void OnDisable()
    {
        UnsubscribeParty();

        if (_gacha != null)
        {
            _gacha.OnCompanionGacha -= SaveData;
        }
    }

    /// <summary>
    /// 파티 편성 변경(Equip / Unequip / MoveSlot)과 동료 획득 시 자동 저장되도록 연결
    /// 같은 씬에서 이 컨트롤러가 CPartyManager보다 먼저 활성화되면 OnEnable에서 Instance가 null이므로 Start에서 한 번 더 시도한다.
    /// </summary>
    private void SubscribeParty()
    {
        CPartyManager party = CPartyManager.Instance;

        if (party == null || party == _subscribedParty)
        {
            return;
        }

        UnsubscribeParty();

        party.OnSaveRequested += SaveData;
        _subscribedParty = party;
    }

    private void UnsubscribeParty()
    {
        if (_subscribedParty == null)
        {
            return;
        }

        _subscribedParty.OnSaveRequested -= SaveData;
        _subscribedParty = null;
    }

    private void SaveData()
    {
        // 불러오기(Start) 전에 저장 요청이 오면 빈 데이터로 덮어쓰지 않도록 건너뛴다
        if (_saveData == null || CSaveLoadManager.Instance == null)
        {
            return;
        }

        _saveData.RefreshData();
        CSaveLoadManager.Instance.SaveData(_saveData);
    }
}
