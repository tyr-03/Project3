using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// [EQ-01 테스트 전용] 보유 총기 목록 + 장착 임시 UI (IMGUI)
/// 실제 장비 UI(UI 담당)가 들어오면 이 파일과 Test 폴더째 삭제
/// CEquipmentManager의 공개 API / 이벤트만 사용
/// 사용법
///  - CGameDatabase(장비 SO 등록)가 있는 씬의 아무 오브젝트에 붙이고 플레이 (CEquipmentManager가 없으면 새 오브젝트로 자동 생성)
///  - [모든 총기 획득]으로 보유 목록을 채우고, 목록의 [장착] 버튼으로 장착
///  - 정렬 / 종류 필터 버튼으로 GetGunList 결과 확인, [전투 잠금]으로 Locked 결과 확인
///  - [CP-05] [대상] 버튼으로 주인공 / 보유 동료를 고르면 [장착]이 그 대상에게 장착, 동료는 [해제] 가능
///  - [EQ-02] CCurrencyManager가 있으면 [골드 +] / [조각 +]로 재화를 받고, 목록의 [Lv+] / [★+]로 CEquipmentUpgradeService 강화 확인
/// </summary>
public class CEquipmentTestUI : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private Rect _area = new Rect(20f, 20f, 620f, 720f);
    [SerializeField] private int _fontSize = 16;
    [SerializeField] private int _goldStep = 1000;     // [EQ-02] 테스트용 골드 지급량
    [SerializeField] private int _pieceStep = 10;      // [EQ-02] 테스트용 등급별 총기 조각 지급량
    #endregion

    #region 내부 변수
    private CEquipmentManager _manager;
    private List<GunListItem> _list = new List<GunListItem>();
    private EquipmentSortType _sort = EquipmentSortType.Default;
    private GunType? _filter;
    private string _lastResult = "-";
    private Vector2 _scroll;
    private int _targetIndex = -1;      // [CP-05] -1: 주인공, 0 이상: 보유 동료 목록 순서
    #endregion

    #region 이벤트 함수
    private void Start()
    {
        _manager = CEquipmentManager.Instance;

        if (_manager == null)
        {
            _manager = new GameObject("CEquipmentManager").AddComponent<CEquipmentManager>();
        }

        _manager.Inventory.OnChanged += Refresh;
        _manager.OnEquippedGunChanged += HandleEquippedChanged;
        _manager.OnCompanionGunChanged += HandleCompanionGunChanged;

        Refresh();
    }

    private void OnDestroy()
    {
        if (_manager == null)
        {
            return;
        }

        _manager.Inventory.OnChanged -= Refresh;
        _manager.OnEquippedGunChanged -= HandleEquippedChanged;
        _manager.OnCompanionGunChanged -= HandleCompanionGunChanged;
    }

    private void OnGUI()
    {
        if (_manager == null)
        {
            return;
        }

        GUI.skin.label.fontSize = _fontSize;
        GUI.skin.button.fontSize = _fontSize;

        GUILayout.BeginArea(_area, GUI.skin.box);

        DrawHeader();
        GUILayout.Space(8f);
        DrawControls();
        DrawCurrency();
        GUILayout.Space(8f);
        DrawList();

        GUILayout.EndArea();
    }
    #endregion

    #region 커스텀 (private)
    private void Refresh()
    {
        _list = _manager.GetGunList(_sort, _filter);
    }

    private void HandleEquippedChanged(CEquipmentData data)
    {
        Refresh();
        Debug.Log($"[EquipmentTestUI] 장착 변경: {(data != null ? data.displayName : "없음")}");
    }

    private void HandleCompanionGunChanged(string companionId, CEquipmentData data)
    {
        Refresh();
        Debug.Log($"[EquipmentTestUI] 동료 총기 변경: {companionId} → {(data != null ? data.displayName : "없음")}");
    }

    /// <summary>
    /// [CP-05] 장착 대상 동료 (주인공이면 null)
    /// </summary>
    private OwnedCompanion GetTargetCompanion()
    {
        CPartyManager party = CPartyManager.Instance;

        if (_targetIndex < 0 || party == null || _targetIndex >= party.Inventory.owned.Count)
        {
            _targetIndex = -1;
            return null;
        }

        return party.Inventory.owned[_targetIndex];
    }

    private void CycleTarget()
    {
        int count = CPartyManager.Instance != null ? CPartyManager.Instance.Inventory.owned.Count : 0;
        _targetIndex = _targetIndex + 1 >= count ? -1 : _targetIndex + 1;
    }

    private static string CompanionName(string companionId)
    {
        CCompanionData data = CGameDatabase.Instance != null ? CGameDatabase.Instance.GetCompanion(companionId) : null;
        return data != null ? data.displayName : companionId;
    }

    private void DrawHeader()
    {
        CEquipmentData equipped = _manager.EquippedGunData;
        StatBlock stat = _manager.GetEquippedGunStat();

        GUILayout.Label(equipped != null
            ? $"장착 중: {equipped.displayName} ({equipped.gunType}, {equipped.firePattern})"
            : "장착 중: 없음");
        GUILayout.Label($"공격력 {stat.attack:0.##} / 공속 {stat.attackSpeed:0.##} / 치명 {stat.critChance:P0} x{stat.critDamage:0.##}");
        GUILayout.Label($"마지막 결과: {_lastResult}   잠금: {(_manager.IsLocked ? "ON" : "OFF")}");

        // [CP-05] 장착 대상
        OwnedCompanion target = GetTargetCompanion();
        GUILayout.BeginHorizontal();

        if (GUILayout.Button($"대상: {(target != null ? CompanionName(target.companionId) : "주인공")}"))
        {
            CycleTarget();
        }

        if (target != null)
        {
            CEquipmentData gun = _manager.GetCompanionGunData(target.companionId);
            GUILayout.Label($"동료 총기: {(gun != null ? gun.displayName : "없음")}");

            GUI.enabled = gun != null;

            if (GUILayout.Button("해제", GUILayout.Width(70f)))
            {
                EquipmentEquipResult result = _manager.UnequipCompanion(target.companionId);
                _lastResult = $"{CompanionName(target.companionId)} 해제 → {result}";
                Debug.Log($"[EquipmentTestUI] {_lastResult}");
            }

            GUI.enabled = true;
        }

        GUILayout.EndHorizontal();
    }

    private void DrawControls()
    {
        GUILayout.BeginHorizontal();

        if (GUILayout.Button("모든 총기 획득"))
        {
            AddAllGuns();
        }

        if (GUILayout.Button($"정렬: {_sort}"))
        {
            _sort = (EquipmentSortType)(((int)_sort + 1) % System.Enum.GetValues(typeof(EquipmentSortType)).Length);
            Refresh();
        }

        if (GUILayout.Button($"종류: {(_filter.HasValue ? _filter.Value.ToString() : "All")}"))
        {
            CycleFilter();
            Refresh();
        }

        if (GUILayout.Button("전투 잠금"))
        {
            _manager.SetLocked(!_manager.IsLocked);
        }

        GUILayout.EndHorizontal();
    }

    private void DrawList()
    {
        GUILayout.Label($"보유 총기 {_list.Count}개");
        _scroll = GUILayout.BeginScrollView(_scroll);

        foreach (GunListItem item in _list)
        {
            GUILayout.BeginHorizontal(GUI.skin.box);

            string name = item.Data != null ? item.Data.displayName : item.Id;
            string type = item.Data != null ? item.Data.gunType.ToString() : "?";
            string grade = item.Data != null ? item.Data.grade.ToString() : "?";

            string owner = item.IsEquipped ? "[E] " : item.IsEquippedByCompanion ? $"[{CompanionName(item.EquippedCompanionId)}] " : "";
            GUILayout.Label($"{owner}{name} ({type}, {grade}) ★{item.Star} Lv.{item.Level}/{CEquipmentUpgradeService.GetLevelCap(item.Id)}\n공격력 {item.Stat.attack:0.##} / 공속 {item.Stat.attackSpeed:0.##}");

            DrawUpgradeButtons(item, name);

            OwnedCompanion target = GetTargetCompanion();
            bool isTargetGun = target != null ? item.EquippedCompanionId == target.companionId : item.IsEquipped;

            GUI.enabled = !isTargetGun;

            if (GUILayout.Button(isTargetGun ? "장착 중" : "장착", GUILayout.Width(90f), GUILayout.Height(44f)))
            {
                EquipmentEquipResult result = target != null ? _manager.EquipToCompanion(target.companionId, item.Id) : _manager.Equip(item.Id);
                _lastResult = $"{(target != null ? CompanionName(target.companionId) : "주인공")} ← {name} 장착 → {result}";
                Debug.Log($"[EquipmentTestUI] {_lastResult}");
            }

            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }

        GUILayout.EndScrollView();
    }

    /// <summary>
    /// [EQ-02] 보유 재화 표시 + 테스트용 지급 (재화 매니저가 없으면 안내만)
    /// </summary>
    private void DrawCurrency()
    {
        CCurrencyManager currency = CCurrencyManager.Instance;

        if (currency == null)
        {
            GUILayout.Label("CCurrencyManager 없음: 강화 테스트 불가");
            return;
        }

        GUILayout.BeginHorizontal();
        GUILayout.Label($"골드 {currency.Container.RepliMaterial}  |  총기 조각 C {currency.TryGetWeaponPieces(Grade.C)} / R {currency.TryGetWeaponPieces(Grade.R)} / SR {currency.TryGetWeaponPieces(Grade.SR)} / SSR {currency.TryGetWeaponPieces(Grade.SSR)}");
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();

        if (GUILayout.Button($"골드 +{_goldStep}"))
        {
            currency.AddMaterial(_goldStep);
        }

        if (GUILayout.Button($"모든 등급 조각 +{_pieceStep}"))
        {
            foreach (Grade g in System.Enum.GetValues(typeof(Grade)))
            {
                currency.TryAddWeaponPieces(g, _pieceStep);
            }
        }

        GUILayout.EndHorizontal();
    }

    /// <summary>
    /// [EQ-02] 목록 1칸의 레벨업 / 성급 강화 버튼 (비용 표시, 불가능하면 비활성)
    /// </summary>
    private void DrawUpgradeButtons(GunListItem item, string name)
    {
        int levelCost = CEquipmentUpgradeService.GetLevelUpCost(item.Id);
        int starCost = CEquipmentUpgradeService.GetStarUpCost(item.Id);

        GUILayout.BeginVertical(GUILayout.Width(110f));

        GUI.enabled = CEquipmentUpgradeService.CheckLevelUp(item.Id) == EquipmentUpgradeResult.Success;

        if (GUILayout.Button($"Lv+ ({levelCost}G)"))
        {
            ShowUpgrade(CEquipmentUpgradeService.TryLevelUp(item.Id), name, "레벨업");
        }

        GUI.enabled = CEquipmentUpgradeService.CheckStarUp(item.Id) == EquipmentUpgradeResult.Success;

        if (GUILayout.Button(starCost > 0 ? $"★+ ({CEquipmentUpgradeService.GetPieces(item.Id)}/{starCost})" : "★ MAX"))
        {
            ShowUpgrade(CEquipmentUpgradeService.TryStarUp(item.Id), name, "성급 강화");
        }

        GUI.enabled = true;
        GUILayout.EndVertical();
    }

    private void ShowUpgrade(EquipmentUpgradeResult result, string name, string label)
    {
        string message = CEquipmentUpgradeService.ResultText(result);
        _lastResult = string.IsNullOrEmpty(message) ? $"{name} {label} 성공" : $"{name} {label} 실패: {message}";
        Debug.Log($"[EquipmentTestUI] {_lastResult}");
    }

    private void AddAllGuns()
    {
        if (CGameDatabase.Instance == null)
        {
            _lastResult = "CGameDatabase 없음";
            return;
        }

        int added = 0;

        foreach (CEquipmentData e in CGameDatabase.Instance.GetEquipmentsByCategory(EquipCategory.Gun))
        {
            if (_manager.Inventory.Add(e) == EquipmentAddResult.New)
            {
                added++;
            }
        }

        _lastResult = $"총기 {added}개 획득";
    }

    private void CycleFilter()
    {
        int count = System.Enum.GetValues(typeof(GunType)).Length;

        if (!_filter.HasValue)
        {
            _filter = (GunType)0;
        }
        else if ((int)_filter.Value + 1 >= count)
        {
            _filter = null;
        }
        else
        {
            _filter = (GunType)((int)_filter.Value + 1);
        }
    }
    #endregion
}
