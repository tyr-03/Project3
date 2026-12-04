using UnityEngine;

public class DbTest : MonoBehaviour
{
    private void Start()
    {
        /*
        var c = CGameDatabase.Instance.GetCompanion("comp_healer_01");
        Debug.Log(c != null ? $"동료: {c.displayName}, 스킬: {c.skill?.displayName}" : "동료 조회 실패");

        var cap = c.upgradeTable.GetLevelCap(2);
        Debug.Log($"★2 레벨 상한: {cap}");
        
        var data = CGameDatabase.Instance.GetStatUpgrade(StatType.Attack);
        var state = new StatUpgradeState(StatType.Attack);
        Debug.Log($"단계 {state.step}: 수치 {state.GetCurrentValue(data)}, 다음 비용 {state.GetCost(data)}");
        state.ApplyUpgrade(data);
        Debug.Log($"단계 {state.step}: 수치 {state.GetCurrentValue(data)}, 다음 비용 {state.GetCost(data)}");
        */
        var inv = new CCompanionInventory();
        var db = CGameDatabase.Instance;

        foreach (var c in db.AllCompanions)
        {
            inv.Add(c);
        }

        foreach (var o in inv.GetList(CompanionSortType.Default))
        {
            var data = db.GetCompanion(o.companionId);
            Debug.Log($"{data.displayName} / 등급 {data.grade} / 성급 {o.Star} / 레벨 {o.Level}");

            // 레벨·성급별 최종 수치 확인
            var stat = CStatCalculator.GetCompanionStat(o);
            Debug.Log($"  └ 공격력 {stat.attack:0.##} / 스킬 수치 {CStatCalculator.GetSkillValue(o):0.##}");

            var lv10 = CStatCalculator.GetCompanionStat(data, 10, o.Star);
            Debug.Log($"  └ 레벨 10 기준 공격력 {lv10.attack:0.##} / 스킬 수치 {CStatCalculator.GetSkillValue(data, 10):0.##}");
        }
    }
}