using UnityEngine;

public class DbTest : MonoBehaviour
{
    private void Start()
    {
        var c = CGameDatabase.Instance.GetCompanion("comp_healer_01");
        Debug.Log(c != null ? $"동료: {c.displayName}, 스킬: {c.skill?.displayName}" : "동료 조회 실패");

        var cap = c.upgradeTable.GetLevelCap(2);
        Debug.Log($"★2 레벨 상한: {cap}");

        var data = CGameDatabase.Instance.GetStatUpgrade(StatType.Attack);
        var state = new StatUpgradeState(StatType.Attack);
        Debug.Log($"단계 {state.step}: 수치 {state.GetCurrentValue(data)}, 다음 비용 {state.GetCost(data)}");
        state.ApplyUpgrade(data);
        Debug.Log($"단계 {state.step}: 수치 {state.GetCurrentValue(data)}, 다음 비용 {state.GetCost(data)}");
    }
}