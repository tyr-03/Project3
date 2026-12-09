using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// [CP-01] 동료 상세 정보 테스트용 화면 (OnGUI, 프리팹 불필요)
/// 씬에 CGameDatabase가 있으면 빈 오브젝트에 붙이고 플레이.
/// 보유 데이터는 건드리지 않고, 임시 강화 상태로 레벨/성급을 바꿔가며 스킬 수치 증가량을 확인한다.
/// _detailPanel을 연결하면 같은 정보를 실제 패널에도 표시한다.
/// </summary>
public class CCompanionDetailTestUI : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private CCompanionDetailPanel _detailPanel;

    [Tooltip("보유 조각 수 연동 확인용 가짜 값 (-1이면 연동 안 된 상태로 표시)")]
    [SerializeField] private int _fakePieceCount = -1;

    [SerializeField] private Rect _area = new Rect(10, 10, 460, 700);
    #endregion

    #region 내부 변수
    private readonly List<CCompanionData> companions = new List<CCompanionData>();
    private int index;
    private UpgradeState state;
    private CCompanionDetailInfo info;
    private Vector2 scroll;
    private System.Func<string, int> _prevPieceProvider;
    #endregion

    #region 이벤트 함수
    private void Start()
    {
        if (CGameDatabase.Instance == null)
        {
            Debug.LogError("[CompanionDetailTest] CGameDatabase가 씬에 없음.");
            return;
        }

        companions.AddRange(CGameDatabase.Instance.AllCompanions);
        companions.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));

        if (_fakePieceCount >= 0)
        {
            _prevPieceProvider = CCompanionDetailInfo.PieceCountProvider;
            CCompanionDetailInfo.PieceCountProvider = _ => _fakePieceCount;
        }

        Select(0);
    }

    private void OnDestroy()
    {
        if (_fakePieceCount >= 0)
        {
            CCompanionDetailInfo.PieceCountProvider = _prevPieceProvider;   // 재화 연동 복구
        }
    }

    private void OnGUI()
    {
        GUILayout.BeginArea(_area, GUI.skin.box);

        if (companions.Count == 0 || info == null)
        {
            GUILayout.Label("동료 데이터 없음 (CGameDatabase 확인)");
            GUILayout.EndArea();
            return;
        }

        var data = companions[index];

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("◀", GUILayout.Width(40))) Select(index - 1);
        GUILayout.Label($"{info.displayName}  ({info.grade} · {CCompanionDetailText.TypeName(info.type)})");
        if (GUILayout.Button("▶", GUILayout.Width(40))) Select(index + 1);
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Lv -1")) ChangeLevel(-1);
        if (GUILayout.Button("Lv +1")) ChangeLevel(1);
        if (GUILayout.Button("Lv 상한")) ChangeLevel(int.MaxValue / 2);
        if (GUILayout.Button("★ -1")) ChangeStar(-1);
        if (GUILayout.Button("★ +1")) ChangeStar(1);
        if (GUILayout.Button("초기화")) Select(index);
        GUILayout.EndHorizontal();

        scroll = GUILayout.BeginScrollView(scroll);
        GUILayout.Label(CCompanionDetailText.StarLevel(info));
        GUILayout.Label($"공격력 {info.stat.attack:0.##}  (기본 {data.baseStat.attack:0.##})");
        GUILayout.Space(6);

        if (info.skill != null)
        {
            GUILayout.Label($"[스킬] {info.skill.displayName}\n{info.skill.description}");
            GUILayout.Label(CCompanionDetailText.SkillStat(info));
            GUILayout.Label(CCompanionDetailText.Effects(info));
            GUILayout.Space(6);
            GUILayout.Label("[스킬 수치 증가량]");
            GUILayout.Label(CCompanionDetailText.Growth(info));
            GUILayout.Space(6);
            GUILayout.Label("[성급 해금]");
            GUILayout.Label(CCompanionDetailText.StarUnlocks(info, false));
        }
        else
        {
            GUILayout.Label("스킬 없음");
        }

        GUILayout.Space(6);
        GUILayout.Label(CCompanionDetailText.StarUp(info));
        GUILayout.Label(CCompanionDetailText.Gun(info));
        GUILayout.EndScrollView();

        GUILayout.EndArea();
    }
    #endregion

    #region 커스텀 (private)
    private void Select(int i)
    {
        index = (i % companions.Count + companions.Count) % companions.Count;
        var data = companions[index];
        state = new UpgradeState(data.Id, data.StartStar);
        Refresh();
    }

    private void ChangeLevel(int delta)
    {
        var table = companions[index].upgradeTable;
        int cap = table != null ? state.LevelCap(table) : int.MaxValue;
        state.level = Mathf.Clamp(state.level + delta, 1, cap);
        Refresh();
    }

    private void ChangeStar(int delta)
    {
        state.star = Mathf.Clamp(state.star + delta, 1, CUpgradeTableData.MaxStar);

        // 성급을 내렸을 때 레벨이 상한을 넘지 않게
        var table = companions[index].upgradeTable;
        if (table != null)
        {
            state.level = Mathf.Min(state.level, state.LevelCap(table));
        }

        Refresh();
    }

    private void Refresh()
    {
        info = CCompanionDetailInfo.Build(companions[index], state);

        if (_detailPanel != null)
        {
            _detailPanel.ShowInfo(info);
        }
    }
    #endregion
}
