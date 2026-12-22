using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 주인공 스탯별 강화 단계 저장 데이터
/// 저장 파일 이름은 기존 플레이어 저장(CPlayerSaveData)과 같은 PlayerData를 쓴다.
/// 타이틀의 새 게임이 이 이름의 파일을 백업 폴더로 옮기므로, 새 게임을 시작하면 강화 단계도 함께 초기화된다.
/// </summary>
[Serializable]
public class CPlayerUpgradeSaveData : CDataStorage<CPlayerStat, CPlayerUpgradeSaveData>
{
    #region 인스펙터
    [SerializeField] private List<StatUpgradeState> _upgrades = new List<StatUpgradeState>();
    #endregion

    #region 생성자
    public CPlayerUpgradeSaveData()
    {
        InitData();
    }
    #endregion

    #region 커스텀 (public)
    /// <summary>
    /// 스탯의 강화 상태. 아직 강화한 적이 없으면 0단계로 만들어 돌려준다.
    /// </summary>
    public StatUpgradeState GetState(StatType statType)
    {
        foreach (StatUpgradeState state in _upgrades)
        {
            if (state.statType == statType)
            {
                return state;
            }
        }

        StatUpgradeState created = new StatUpgradeState(statType);
        _upgrades.Add(created);

        return created;
    }
    #endregion

    #region 커스텀 (protected)
    protected override void InitData()
    {
        _name = new CPlayerSaveData().Name;
    }
    #endregion
}
