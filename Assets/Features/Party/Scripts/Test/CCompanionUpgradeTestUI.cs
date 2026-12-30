using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// [CP-02, CP-03] 동료 레벨업 / 성급 강화 / 캠프 스킬 선택 테스트 화면 (OnGUI, 프리팹 불필요)
/// 씬에 CGameDatabase, CPartyManager, CCurrencyManager가 있으면 빈 오브젝트에 붙이고 플레이.
/// 실제 보유 데이터와 재화를 사용하므로 CCompanionUpgradeService를 그대로 검증한다.
/// 화면 오른쪽 위에 표시. F2로 숨기기/보이기
/// </summary>
public class CCompanionUpgradeTestUI : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private Vector2 _size = new Vector2(460, 470);
    [SerializeField] private KeyCode _toggleKey = KeyCode.F2;
    [SerializeField] private int _goldStep = 1000;
    [SerializeField] private int _pieceStep = 10;
    #endregion

    #region 내부 변수
    private readonly List<CCompanionData> _companions = new List<CCompanionData>();
    private int _index;
    private string _lastResult = string.Empty;
    private bool _visible = true;
    #endregion

    #region 이벤트 함수
    private void Start()
    {
        if (CGameDatabase.Instance == null)
        {
            Debug.LogError("[CompanionUpgradeTest] CGameDatabase가 씬에 없음.");
            return;
        }

        _companions.AddRange(CGameDatabase.Instance.AllCompanions);
        _companions.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
    }

    private void Update()
    {
        if (Input.GetKeyDown(_toggleKey))
        {
            _visible = !_visible;
        }
    }

    private void OnGUI()
    {
        if (!_visible)
        {
            return;
        }

        var area = new Rect(Screen.width - _size.x - 10, 10, _size.x, _size.y);
        GUILayout.BeginArea(area, GUI.skin.box);
        GUILayout.Label($"[동료 강화 테스트]  ({_toggleKey}: 숨기기)");

        var party = CPartyManager.Instance;
        var currency = CCurrencyManager.Instance;

        if (_companions.Count == 0 || party == null || currency == null)
        {
            GUILayout.Label($"준비 안 됨 - DB {_companions.Count > 0}, Party {party != null}, Currency {currency != null}");
            GUILayout.EndArea();
            return;
        }

        var data = _companions[_index];
        var owned = party.Inventory.Get(data.Id);

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("◀", GUILayout.Width(40))) Select(_index - 1);
        GUILayout.Label($"{data.displayName} ({data.grade} · {CCompanionDetailText.TypeName(data.type)})");
        if (GUILayout.Button("▶", GUILayout.Width(40))) Select(_index + 1);
        GUILayout.EndHorizontal();

        // 재화 지급 (테스트용)
        GUILayout.Label($"골드 {currency.Container.RepliMaterial}   {data.grade} 조각 {currency.TryGetCompanionPieces(data.grade)}");
        GUILayout.BeginHorizontal();
        if (GUILayout.Button($"골드 +{_goldStep}")) currency.AddMaterial(_goldStep);
        if (GUILayout.Button($"{data.grade} 조각 +{_pieceStep}")) AddPieces(currency, data.grade, _pieceStep);
        GUILayout.EndHorizontal();

        if (owned == null)
        {
            if (GUILayout.Button("보유 목록에 추가"))
            {
                party.Inventory.Add(data);
                _lastResult = "보유 추가";
            }

            GUILayout.Label("보유하지 않은 동료");
            GUILayout.EndArea();
            return;
        }

        var info = CCompanionDetailInfo.Build(owned);
        GUILayout.Label(CCompanionDetailText.StarLevel(info));
        GUILayout.Label(CCompanionDetailText.LevelUp(info));
        GUILayout.Label(CCompanionDetailText.StarUp(info));

        GUILayout.BeginHorizontal();
        GUI.enabled = info.CanLevelUp;
        if (GUILayout.Button("레벨업")) Show(CCompanionUpgradeService.TryLevelUp(data.Id), "레벨업");
        GUI.enabled = info.CanStarUp;
        if (GUILayout.Button("성급 강화")) Show(CCompanionUpgradeService.TryStarUp(data.Id), "성급 강화");
        GUI.enabled = true;
        if (GUILayout.Button("상한까지 레벨업")) LevelUpToCap(data.Id);
        GUILayout.EndHorizontal();

        // 파티 편성 (오퍼레이터 상시 효과 확인용)
        GUILayout.BeginHorizontal();
        for (int i = 0; i < CPartyData.SlotCount; i++)
        {
            if (GUILayout.Button($"슬롯{i + 1} 편성")) _lastResult = $"슬롯{i + 1} 편성: {party.Equip(i, data.Id)}";
        }
        GUILayout.EndHorizontal();

        DrawSkillSelect(party, data, owned, info);

        var skillSystem = CSkillSystem.Instance;
        if (skillSystem != null)
        {
            var buffs = skillSystem.Buffs;
            GUILayout.Label($"버프 배율 - 골드 x{buffs.GetMultiplier(SkillEffectType.GoldGainUp):0.##}  최대 체력 x{buffs.GetMultiplier(SkillEffectType.MaxHpUp):0.##}  공격 속도 x{buffs.GetMultiplier(SkillEffectType.AttackSpeedUp):0.##}  공격력 x{buffs.GetMultiplier(SkillEffectType.AttackUp):0.##}  스킬 위력 x{buffs.GetMultiplier(SkillEffectType.SkillPowerUp):0.##}");

            CSkillStatusReceiver status = skillSystem.PlayerStatus;
            GUILayout.Label(status != null ? $"부활 가능 횟수 {status.ReviveCharges}" : "부활 - 주인공 없음");
        }

        GUILayout.Label(_lastResult);
        GUILayout.EndArea();
    }
    #endregion

    #region 커스텀 (private)
    /// <summary>
    /// [캠프] ★1~★5 중 시전할 스킬 하나 선택. 패시브(딜러/힐러 ★5, 오퍼레이터)는 버튼 없이 표시만
    /// </summary>
    private void DrawSkillSelect(CPartyManager party, CCompanionData data, OwnedCompanion owned, CCompanionDetailInfo info)
    {
        if (data.skill == null || info == null)
        {
            return;
        }

        if (data.skill.isPassive)
        {
            GUILayout.Label("스킬 선택 - 상시 효과 동료 (선택 없이 전부 적용)");
            return;
        }

        string mode = owned.selectedSkillStar == 0 ? "자동(최고 성급)" : $"★{owned.selectedSkillStar}";
        GUILayout.Label($"스킬 선택 ({mode}) - 시전: ★{info.selectedSkillStar}");

        GUILayout.BeginHorizontal();
        foreach (StarUnlockInfo u in info.starUnlocks)
        {
            if (u.isPassive)
            {
                GUI.enabled = false;
                GUILayout.Button(u.unlocked ? $"★{u.star} 패시브" : $"★{u.star} (잠김)");
                GUI.enabled = true;
                continue;
            }

            GUI.enabled = u.selectable;
            string label = u.selected ? $"[★{u.star}]" : $"★{u.star}";

            if (GUILayout.Button(label))
            {
                _lastResult = $"★{u.star} 선택: {party.SelectSkill(data.Id, u.star)}";
            }
        }

        GUI.enabled = true;

        if (GUILayout.Button("자동", GUILayout.Width(50)))
        {
            _lastResult = $"자동 선택: {party.SelectSkill(data.Id, 0)}";
        }
        GUILayout.EndHorizontal();

        GUILayout.Label(CCompanionDetailText.StarUnlocks(info, false));
    }

    private void Select(int i)
    {
        _index = (i % _companions.Count + _companions.Count) % _companions.Count;
        _lastResult = string.Empty;
    }

    private void Show(CompanionUpgradeResult result, string label)
    {
        string message = CCompanionDetailText.UpgradeResult(result);
        _lastResult = string.IsNullOrEmpty(message) ? $"{label} 성공" : $"{label} 실패: {message}";
    }

    private void LevelUpToCap(string id)
    {
        int count = 0;
        CompanionUpgradeResult result;

        while ((result = CCompanionUpgradeService.TryLevelUp(id)) == CompanionUpgradeResult.Success)
        {
            count++;
        }

        _lastResult = $"레벨업 {count}회 후 멈춤: {CCompanionDetailText.UpgradeResult(result)}";
    }

    private static void AddPieces(CCurrencyManager currency, Grade grade, int amount)
    {
        // 재화 파트의 TryAddCompanionPieces가 지금은 값을 덮어씀(=). 수정(+=) 전후 모두 보유량 + amount가 되도록 보정
        int before = currency.TryGetCompanionPieces(grade);
        currency.TryAddCompanionPieces(grade, amount);

        if (currency.TryGetCompanionPieces(grade) != before + amount)
        {
            currency.TryAddCompanionPieces(grade, before + amount);
        }
    }
    #endregion
}
