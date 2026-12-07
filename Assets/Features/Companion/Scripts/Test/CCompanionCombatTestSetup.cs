using System.Linq;
using UnityEngine;

/// <summary>
/// [테스트용] 파티가 비어 있으면 DB의 동료를 전부 보유 처리하고 파티 슬롯에 순서대로 편성한 뒤,
/// 이미 전투가 시작돼 있으면 동료를 바로 배치한다. (전투 테스트 씬 전용)
/// </summary>
public class CCompanionCombatTestSetup : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private CCompanionCombatSpawner _spawner;
    [SerializeField] private CCombatManager _combatManager;

    [Tooltip("편성할 동료 수 (1 ~ 4)")]
    [Range(1, CPartyData.SlotCount)]
    [SerializeField] private int _companionCount = CPartyData.SlotCount;
    #endregion

    #region 이벤트 함수
    private void Start()
    {
        if (CGameDatabase.Instance == null || CPartyManager.Instance == null)
        {
            Debug.LogWarning("[CompanionCombatTest] CGameDatabase / CPartyManager가 씬에 없습니다.");
            return;
        }

        var party = CPartyManager.Instance;

        // 이전 씬(TestCompanion 등)에서 편성한 파티가 넘어왔으면 그대로 사용
        if (party.Party.GetPartyIds().Count > 0)
        {
            Debug.Log("[CompanionCombatTest] 기존 파티 편성을 사용합니다.");
            return;
        }
        var companions = CGameDatabase.Instance.AllCompanions.OrderBy(c => c.type).Take(_companionCount).ToList();

        // 전투가 먼저 시작돼 편성이 잠겨 있을 수 있으므로 잠시 해제 (BeginBattle에서 다시 잠김)
        party.SetLocked(false);

        for (int slot = 0; slot < companions.Count; slot++)
        {
            party.Inventory.Add(companions[slot]);
            party.Equip(slot, companions[slot].Id);
        }

        Debug.Log($"[CompanionCombatTest] 동료 {companions.Count}명 편성 완료");

        // 전투가 먼저 시작됐으면 (StartStage가 이 Start보다 먼저 불린 경우) 지금 배치
        if (_spawner != null && _combatManager != null && _combatManager.State == ECombatState.Battle)
        {
            _spawner.BeginBattle();
        }
    }
    #endregion
}
