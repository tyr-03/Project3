using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// [CP-01] 동료 상세 정보 패널
/// 표시: 일러스트, 이름, 등급/유형, 성급, 레벨(상한), 스킬 설명/쿨타임, 성급별 해금 효과, 다음 성급에 필요한 조각 수, 장착 총기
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
    [SerializeField] private TMP_Text _skillStatText;   // 쿨타임, 지속시간, 수치, 레벨당 증가율
    [SerializeField] private TMP_Text _starUnlockText;  // 성급별 해금 효과 목록

    [Header("성급 강화 / 장착 총기")]
    [SerializeField] private TMP_Text _starUpText;
    [SerializeField] private TMP_Text _gunText;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        Show(null);
    }
    #endregion

    #region 커스텀 (public)
    /// <summary>
    /// 동료 상세 정보를 표시. null이면 빈 상태를 보여줌.
    /// </summary>
    public void Show(OwnedCompanion owned)
    {
        CCompanionData data = null;

        if (owned != null && CGameDatabase.Instance != null)
        {
            data = CGameDatabase.Instance.GetCompanion(owned.companionId);
        }

        bool hasData = data != null;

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

        ShowBasic(owned, data);
        ShowSkill(data, owned);
        ShowUpgrade(owned, data);
    }
    #endregion

    #region 커스텀 (private)
    private void ShowBasic(OwnedCompanion owned, CCompanionData data)
    {
        _illustImage.sprite = data.illust != null ? data.illust : data.icon;
        _gradeFrame.color = CGradeColors.Get(data.grade);
        _nameText.text = data.displayName;
        _gradeTypeText.text = $"{data.grade} · {GetTypeName(data.type)}";

        if (data.upgradeTable != null)
        {
            _starLevelText.text = $"★{owned.Star}   Lv.{owned.Level} / {owned.upgrade.LevelCap(data.upgradeTable)}";
        }
        else
        {
            // 강화 테이블이 없으면 상한을 알 수 없으므로 레벨만 표시 (DB 검증에서도 경고가 뜸)
            _starLevelText.text = $"★{owned.Star}   Lv.{owned.Level}";
        }
    }

    private void ShowSkill(CCompanionData data, OwnedCompanion owned)
    {
        var skill = data.skill;

        if (skill == null)
        {
            _skillNameText.text = "스킬 없음";
            _skillDescText.text = string.Empty;
            _skillStatText.text = string.Empty;
            _starUnlockText.text = string.Empty;
            return;
        }

        _skillNameText.text = skill.displayName;
        _skillDescText.text = skill.description;

        // 쿨타임 / 지속시간 / 기본 수치 / 레벨당 증가율
        var stat = new StringBuilder();
        stat.Append($"쿨타임 {skill.cooldown:0.#}초");

        if (skill.duration > 0f)
        {
            stat.Append($"  지속 {skill.duration:0.#}초");
        }

        if (skill.value > 0f)
        {
            stat.Append($"  기본 수치 {skill.value:0.#}");
        }

        stat.Append($"\n레벨당 +{data.skillGrowthRate * 100f:0.#}%");
        _skillStatText.text = stat.ToString();

        // 성급별 해금 효과: 해금된 것은 밝게, 아직 못 연 것은 회색으로
        var sb = new StringBuilder();

        foreach (var u in skill.starUnlocks)
        {
            string label = string.IsNullOrEmpty(u.description) ? u.effect.ToString() : u.description;
            bool unlocked = u.star <= owned.Star;

            if (unlocked)
            {
                sb.AppendLine($"★{u.star}  {label}");
            }
            else
            {
                sb.AppendLine($"<color=#888888>★{u.star}  {label}</color>");
            }
        }

        _starUnlockText.text = sb.ToString().TrimEnd();
    }

    private void ShowUpgrade(OwnedCompanion owned, CCompanionData data)
    {
        if (data.upgradeTable == null)
        {
            _starUpText.text = string.Empty;
        }
        else
        {
            int cost = owned.upgrade.StarUpCost(data.upgradeTable);

            // 보유 조각 수는 재화 파트(준규) 연동 후 함께 표시
            _starUpText.text = cost < 0 ? "최대 성급" : $"다음 성급 필요 조각 {cost}개";
        }

        // 동료 총기 슬롯(CP-05) 구현 전까지는 비어 있는 상태로 표시
        _gunText.text = "장착 총기: 없음";
    }

    private static string GetTypeName(CompanionType type)
    {
        switch (type)
        {
            case CompanionType.Healer:   
                return "힐러";

            case CompanionType.Esper:
                return "에스퍼";

            case CompanionType.Dealer:
                return "딜러";

            case CompanionType.Operator:
                return "오퍼레이터";

            default:
                return type.ToString();
        }
    }
    #endregion
}
