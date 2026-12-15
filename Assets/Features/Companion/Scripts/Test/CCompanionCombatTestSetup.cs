using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// [테스트용] 인스펙터에서 고른 동료만 파티 슬롯에 편성한 뒤,
/// 이미 전투가 시작돼 있으면 동료를 바로 배치한다. (전투 테스트 씬 전용)
///  - 슬롯마다 동료를 직접 지정하므로 같은 역할(예: 딜러 2명)도 함께 편성할 수 있다.
///  - 비워 둔 슬롯은 빈 칸으로 두고, 아무도 지정하지 않으면 동료 없이 전투한다. (DB 순서 자동 편성 없음)
///  - 이전 씬(마을 / TestCompanion)에서 편성한 파티가 넘어왔으면 그 편성을 그대로 사용한다.
/// </summary>
public class CCompanionCombatTestSetup : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private CCompanionCombatSpawner _spawner;
    [SerializeField] private CCombatManager _combatManager;

    [Tooltip("슬롯 1 ~ 4에 편성할 동료. 비워 둔 슬롯은 빈 칸으로 출전하지 않음. 같은 역할을 여러 슬롯에 넣어도 됨 (같은 동료는 한 슬롯에만)")]
    [SerializeField] private CCompanionData[] _slotCompanions = new CCompanionData[CPartyData.SlotCount];
    #endregion

    #region 이벤트 함수
    private void OnValidate()
    {
        // 슬롯 수(4칸)를 인스펙터에서 바꾸지 못하게 고정
        if (_slotCompanions == null || _slotCompanions.Length != CPartyData.SlotCount)
        {
            CCompanionData[] fixedSlots = new CCompanionData[CPartyData.SlotCount];

            if (_slotCompanions != null)
            {
                System.Array.Copy(_slotCompanions, fixedSlots, Mathf.Min(_slotCompanions.Length, CPartyData.SlotCount));
            }

            _slotCompanions = fixedSlots;
        }
    }

    private void Start()
    {
        if (CGameDatabase.Instance == null || CPartyManager.Instance == null)
        {
            Debug.LogWarning("[CompanionCombatTest] CGameDatabase / CPartyManager가 씬에 없습니다.");
            return;
        }

        CPartyManager party = CPartyManager.Instance;

        // 이전 씬(TestCompanion 등)에서 편성한 파티가 넘어왔으면 그대로 사용
        if (party.Party.GetPartyIds().Count > 0)
        {
            Debug.Log("[CompanionCombatTest] 기존 파티 편성을 사용합니다.");
            return;
        }

        // 인스펙터에서 고른 동료가 없으면 자동으로 채우지 않고 동료 없이 진행
        if (!HasSelectedCompanion())
        {
            Debug.Log("[CompanionCombatTest] 편성된 동료가 없습니다. 인스펙터의 Slot Companions에서 출전할 동료를 지정하세요.");
            return;
        }

        // 전투가 먼저 시작돼 편성이 잠겨 있을 수 있으므로 잠시 해제 (BeginBattle에서 다시 잠김)
        party.SetLocked(false);

        HashSet<string> usedIds = new HashSet<string>();
        int count = 0;

        for (int slot = 0; slot < CPartyData.SlotCount; slot++)
        {
            CCompanionData data = slot < _slotCompanions.Length ? _slotCompanions[slot] : null;

            if (data == null)
            {
                continue;   // 빈 슬롯은 그대로 비워 둔다
            }

            // 파티는 동료 ID로 슬롯을 관리하므로 같은 동료를 두 슬롯에 넣으면 앞 슬롯과 자리가 바뀐다 → 건너뜀
            if (!usedIds.Add(data.Id))
            {
                Debug.LogWarning($"[CompanionCombatTest] {data.Id}: 이미 다른 슬롯에 편성된 동료라 슬롯 {slot + 1}은 비워 둡니다.");
                continue;
            }

            party.Inventory.Add(data);

            if (party.Equip(slot, data.Id) == PartyEditResult.Success)
            {
                count++;
            }
        }

        Debug.Log($"[CompanionCombatTest] 지정한 동료 {count}명 편성 완료");

        // 전투가 먼저 시작됐으면 (StartStage가 이 Start보다 먼저 불린 경우) 지금 배치
        if (_spawner != null && _combatManager != null && _combatManager.State == ECombatState.Battle)
        {
            _spawner.BeginBattle();
        }
    }
    #endregion

    #region 커스텀 (private)
    private bool HasSelectedCompanion()
    {
        if (_slotCompanions == null)
        {
            return false;
        }

        foreach (CCompanionData data in _slotCompanions)
        {
            if (data != null)
            {
                return true;
            }
        }

        return false;
    }
    #endregion
}
