using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// [CP-01] 동료 상세 정보 패널
/// 표시: 일러스트, 이름, 등급/유형, 성급, 레벨(상한), 스킬 설명/쿨타임, 현재 스킬 수치, 레벨업·성급 강화 시 스킬 수치 증가량,
///       성급별 해금 효과, 보유 조각 / 다음 성급에 필요한 조각 수, 장착 총기
/// 값 계산은 CCompanionDetailInfo, 문자열은 CCompanionDetailText가 담당하고 이 패널은 연결만 한다.
/// 선택된 동료가 없으면 안내 문구(빈 상태)를 보여줌.
/// </summary>
public class CCompanionDetailPanel : MonoBehaviour
{
    #region 인스펙터
    [Header("표시 전환")]
    [SerializeField] private GameObject _contentRoot;   // 동료가 선택됐을 때 보이는 영역
    [SerializeField] private GameObject _emptyRoot;     // 선택된 동료가 없을 때 보이는 안내

    [Header("기본 정보")]
    [SerializeField] private Image _illustImage;
    [SerializeField] private Image _gradeFrame;
    [SerializeField] private TMP_Text _nameText;
    [SerializeField] private TMP_Text _gradeTypeText;   // 예: SR · 힐러
    [SerializeField] private TMP_Text _starLevelText;   // 예: ★2   Lv.5 / 20

    [Header("스킬")]
    [SerializeField] private TMP_Text _skillNameText;
    [SerializeField] private TMP_Text _skillDescText;
    [SerializeField] private TMP_Text _skillStatText;   // 쿨타임, 지속시간, 레벨당 증가율
    [SerializeField] private TMP_Text _starUnlockText;  // 성급별 해금 효과 목록

    [Header("스킬 수치 (비우면 _skillStatText 아래에 이어서 표시)")]
    [SerializeField] private TMP_Text _skillEffectText; // 현재 효과별 수치. 예: 힐 · 회복량 10.5
    [SerializeField] private TMP_Text _skillGrowthText; // 레벨업 / 성급 강화 시 수치 증가량. 예: 회복량 10 → 10.5

    [Header("성급 강화 / 장착 총기")]
    [SerializeField] private TMP_Text _starUpText;
    [SerializeField] private TMP_Text _gunText;

    [Header("강화 버튼 (CP-02, CP-03, 선택)")]
    [SerializeField] private Button _levelUpButton;
    [SerializeField] private Button _starUpButton;
    [SerializeField] private TMP_Text _levelUpText;     // 예: 레벨업 골드 120 (보유 500)
    [SerializeField] private TMP_Text _upgradeMessageText;  // 실패 안내 (골드 부족 등)
    #endregion

    #region 내부 변수
    private OwnedCompanion _owned;      // 실제 보유 동료를 표시 중일 때만 (강화 버튼 사용 가능)
    private CEquipmentManager _equipment;   // [CP-05] 장착 총기 변경 시 갱신용 (매니저가 늦게 생길 수 있어 표시할 때 연결)
    #endregion

    #region 프로퍼티
    /// <summary>
    /// 지금 표시 중인 정보 (없으면 null). 레벨업/성급 강화 버튼 등에서 참고
    /// </summary>
    public CCompanionDetailInfo Current { get; private set; }
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        if (_levelUpButton != null)
        {
            _levelUpButton.onClick.AddListener(OnClickLevelUp);
        }

        if (_starUpButton != null)
        {
            _starUpButton.onClick.AddListener(OnClickStarUp);
        }

        ShowInfo(null);
    }

    private void OnDestroy()
    {
        BindEquipment(null);
    }
    #endregion

    #region 커스텀 (public)
    /// <summary>
    /// 동료 상세 정보를 표시. null이면 빈 상태를 보여줌.
    /// </summary>
    public void Show(OwnedCompanion owned)
    {
        _owned = owned;
        BindEquipment(CEquipmentManager.Instance);
        SetText(_upgradeMessageText, string.Empty);
        ShowInfo(CCompanionDetailInfo.Build(owned));
    }

    /// <summary>
    /// [CP-02] 레벨업 버튼 (골드 소모)
    /// </summary>
    public void OnClickLevelUp()
    {
        if (_owned == null)
        {
            return;
        }

        var result = CCompanionUpgradeService.TryLevelUp(_owned.companionId);
        Refresh(result);
    }

    /// <summary>
    /// [CP-03] 성급 강화 버튼 (강화 조각 소모)
    /// </summary>
    public void OnClickStarUp()
    {
        if (_owned == null)
        {
            return;
        }

        var result = CCompanionUpgradeService.TryStarUp(_owned.companionId);
        Refresh(result);
    }

    /// <summary>
    /// 미리 만든 상세 정보를 표시. null이면 빈 상태
    /// </summary>
    public void ShowInfo(CCompanionDetailInfo info)
    {
        // 보유 동료가 아닌 정보(테스트 UI 등)를 직접 넘기면 강화 버튼은 쓰지 않음
        if (_owned != null && (info == null || info.companionId != _owned.companionId))
        {
            _owned = null;
        }

        Current = info;
        bool hasData = info != null;

        if (_contentRoot != null)
        {
            _contentRoot.SetActive(hasData);
        }

        if (_emptyRoot != null)
        {
            _emptyRoot.SetActive(!hasData);
        }

        if (!hasData)
        {
            return;
        }

        ShowBasic(info);
        ShowSkill(info);
        ShowUpgrade(info);
    }
    #endregion

    #region 커스텀 (private)
    private void ShowBasic(CCompanionDetailInfo info)
    {
        if (_illustImage != null)
        {
            _illustImage.sprite = info.illust;
        }

        if (_gradeFrame != null)
        {
            _gradeFrame.color = CGradeColors.Get(info.grade);
        }

        SetText(_nameText, info.displayName);
        SetText(_gradeTypeText, $"{info.grade} · {CCompanionDetailText.TypeName(info.type)}");

        // 강화 테이블이 없으면 상한을 알 수 없으므로 레벨만 표시 (DB 검증에서도 경고가 뜸)
        SetText(_starLevelText, CCompanionDetailText.StarLevel(info));
    }

    private void ShowSkill(CCompanionDetailInfo info)
    {
        if (info.skill == null)
        {
            SetText(_skillNameText, "스킬 없음");
            SetText(_skillDescText, string.Empty);
            SetText(_skillStatText, string.Empty);
            SetText(_skillEffectText, string.Empty);
            SetText(_skillGrowthText, string.Empty);
            SetText(_starUnlockText, string.Empty);
            return;
        }

        SetText(_skillNameText, info.skill.displayName);
        SetText(_skillDescText, info.skill.description);

        string stat = CCompanionDetailText.SkillStat(info);
        string effects = CCompanionDetailText.Effects(info);
        string growth = CCompanionDetailText.Growth(info);

        // 전용 텍스트가 연결되지 않았으면 기존 스탯 텍스트 아래에 이어서 표시 (기존 프리팹 호환)
        if (_skillEffectText != null)
        {
            _skillEffectText.text = effects;
        }
        else if (!string.IsNullOrEmpty(effects))
        {
            stat += "\n\n" + effects;
        }

        if (_skillGrowthText != null)
        {
            _skillGrowthText.text = growth;
        }
        else
        {
            stat += "\n\n" + growth;
        }

        SetText(_skillStatText, stat);

        // 성급별 해금 효과: 해금된 것은 밝게, 아직 못 연 것은 회색으로
        SetText(_starUnlockText, CCompanionDetailText.StarUnlocks(info));
    }

    private void ShowUpgrade(CCompanionDetailInfo info)
    {
        // 보유 조각 수는 재화 파트 연동(CCompanionDetailInfo.PieceCountProvider) 후 함께 표시
        SetText(_starUpText, CCompanionDetailText.StarUp(info));

        // [CP-05] 장착 총기 (CEquipmentManager가 CCompanionDetailInfo.EquippedGunProvider로 연결)
        SetText(_gunText, CCompanionDetailText.Gun(info));

        // 레벨업 / 성급 강화 버튼: 재화가 부족하거나 상한이면 비활성 (명세 8장 예외 처리)
        SetText(_levelUpText, CCompanionDetailText.LevelUp(info));

        if (_levelUpButton != null)
        {
            _levelUpButton.interactable = _owned != null && info.CanLevelUp;
        }

        if (_starUpButton != null)
        {
            _starUpButton.interactable = _owned != null && info.CanStarUp;
        }
    }

    private void Refresh(CompanionUpgradeResult result)
    {
        var owned = _owned;
        ShowInfo(CCompanionDetailInfo.Build(owned));
        _owned = owned;
        SetText(_upgradeMessageText, CCompanionDetailText.UpgradeResult(result));
    }

    /// <summary>
    /// [CP-05] 장비 매니저의 동료 총기 변경 이벤트 연결 (null이면 해제)
    /// </summary>
    private void BindEquipment(CEquipmentManager manager)
    {
        if (_equipment == manager)
        {
            return;
        }

        if (_equipment != null)
        {
            _equipment.OnCompanionGunChanged -= HandleCompanionGunChanged;
        }

        _equipment = manager;

        if (_equipment != null)
        {
            _equipment.OnCompanionGunChanged += HandleCompanionGunChanged;
        }
    }

    private void HandleCompanionGunChanged(string companionId, CEquipmentData gun)
    {
        if (_owned == null || Current == null || _owned.companionId != companionId)
        {
            return;
        }

        var owned = _owned;
        ShowInfo(CCompanionDetailInfo.Build(owned));
        _owned = owned;
    }

    private static void SetText(TMP_Text text, string value)
    {
        if (text != null)
        {
            text.text = value;
        }
    }
    #endregion
}
