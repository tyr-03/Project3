using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

#region 설명
/*
[스킬 성장 창]
스킬 변경 화면 가운데 "스킬 성장" 버튼으로 여는 창.
"딜러 SSR ★5 / 레벨업 · 기본 효과" 아래에 이번 강화로 바뀌는 스킬 수치를 보여 준다.
- 스킬 SO의 isPassive가 켜진 동료(오퍼레이터)는 성급 강화로 자라므로 성급 강화 줄(현재 · ★4 → 강화 후 · ★5)을 보여 준다.
  나머지는 레벨업 줄(현재 · Lv. 3 → 강화 후 · Lv. 4)이고, 맨 위에 스킬 효과 배율 줄이 붙는다.
- 바뀌지 않는 수치도 같은 값으로 보여 준다. 더 강화할 수 없으면 강화 후 칸은 "-"이다.
- 줄 값은 CCompanionUpgradeSource.GetSkillGrowthRows가 팀원 CCompanionDetailInfo로 만든다. (계산은 팀원 코드)
- 줄 칸은 프리팹에 그려 둔 Row1을 본으로 쓰고, 모자라면 복제한다. 쓰지 않는 줄은 끈다.
- 창 높이는 줄 수에 맞춘다.
- 닫기 버튼은 프리팹에서 Root를 끈다.
- 열려 있는 동안 뒤로가기는 뒤의 스킬 편성보다 이 창이 먼저 받는다.
*/
#endregion
/// <summary>
/// 스킬 성장 창 (스킬 효과 배율 + 스킬 수치 현재 / 강화 후)
/// 사용 방법
///  - UIFormationPart의 SkillGrowth/Root에 붙이고 CFormationPart의 _growthPopup에 연결한다.
/// </summary>
public class CSkillGrowthPopup : CUIWindow
{
    #region 상수
    private const string SubFormat = "{0} {1}  ★ {2}  <color=#4F6577>/</color>  <size=21><color=#A8D6E9>{3} · {4}</color></size>";
    private const string LevelUpText = "레벨업";
    private const string StarUpText = "성급 강화";
    private const string BaseEffectText = "기본 효과";
    private const string PassiveText = "패시브";
    private const string CurrentHeadFormat = "현재 · Lv. {0}";
    private const string NextHeadFormat = "강화 후 · Lv. {0}";
    private const string CurrentStarHeadFormat = "현재 · ★{0}";
    private const string NextStarHeadFormat = "강화 후 · ★{0}";
    private const string MaxHeadText = "강화 후 · 최대";
    private const string UpFormat = "<size=15>▲</size>  {0}";
    private const string EmptyText = "-";
    #endregion

    #region 인스펙터
    [SerializeField] private RectTransform _window;
    [SerializeField] private TMP_Text _subLabel;
    [SerializeField] private TMP_Text _currentHead;
    [SerializeField] private TMP_Text _nextHead;
    [Tooltip("값 줄 본 (Row1). 줄이 모자라면 복제")]
    [SerializeField] private RectTransform _rowTemplate;
    [Tooltip("줄 수에 맞춰 창 높이를 정할 때 쓰는 크기 (창 위~표 시작 / 표 머리 줄 / 값 줄 / 아래 여백)")]
    [SerializeField] private float _tableTop = 142.0f;
    [SerializeField] private float _headHeight = 50.0f;
    [SerializeField] private float _rowHeight = 53.0f;
    [SerializeField] private float _bottomPad = 28.0f;
    [SerializeField] private Color _oddRowColor = new Color(0.059f, 0.129f, 0.192f, 1f);   // #0F2131
    [SerializeField] private Color _evenRowColor = new Color(0.078f, 0.165f, 0.235f, 1f);  // #142A3C
    [SerializeField] private Color _upColor = new Color(0.475f, 0.886f, 0.725f, 1f);       // 오름 (초록)
    [SerializeField] private Color _sameColor = new Color(0.937f, 0.965f, 1.0f, 1f);       // 그대로
    #endregion

    #region 내부 변수
    private readonly List<RectTransform> _rows = new List<RectTransform>();
    private readonly List<CStatRow> _values = new List<CStatRow>();
    #endregion

    #region 이벤트 함수
    private void OnEnable()
    {
        // 닫기 버튼 등 켜고 끄는 방법이 여럿이라 여기서 등록한다. 선택은 그대로 둔다
        OpenWindow(null);
    }

    private void OnDisable()
    {
        CloseWindow(false);
    }
    #endregion

    /// <summary>
    /// 동료의 스킬 성장 값을 채우고 창을 켠다.
    /// </summary>
    /// <param name="shortName">"딜러"처럼 짧은 이름</param>
    public void Open(string shortName, OwnedCompanion owned, CCompanionData data)
    {
        if (_rowTemplate == null || owned == null || data == null)
        {
            Debug.LogWarning("[SkillGrowthPopup] 연결되지 않은 참조 또는 동료 정보가 없습니다.", this);
            return;
        }

        // 패시브 스킬은 성급 강화로, 나머지는 레벨업으로 자란다
        bool isPassive = data.skill != null && data.skill.isPassive;
        EUpgradeMode mode = isPassive ? EUpgradeMode.StarUp : EUpgradeMode.LevelUp;
        CCompanionUpgradeSource.GetSkillGrowthRows(owned, data, mode, _values);

        if (_subLabel != null)
        {
            string modeText = isPassive ? StarUpText : LevelUpText;
            string kindText = isPassive ? PassiveText : BaseEffectText;
            _subLabel.text = string.Format(SubFormat, shortName, data.grade, owned.Star, modeText, kindText);
        }

        bool hasAfter = _values.Count > 0 && !string.IsNullOrEmpty(_values[0].right);

        if (_currentHead != null)
        {
            _currentHead.text = isPassive ? string.Format(CurrentStarHeadFormat, owned.Star) : string.Format(CurrentHeadFormat, owned.Level);
        }

        if (_nextHead != null)
        {
            string nextText = isPassive ? string.Format(NextStarHeadFormat, owned.Star + 1) : string.Format(NextHeadFormat, owned.Level + 1);
            _nextHead.text = hasAfter ? nextText : MaxHeadText;
        }

        DrawRows();
        gameObject.SetActive(true);
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }

    public override bool HandleBack()
    {
        return CloseOnBack(Close);
    }

    private void DrawRows()
    {
        if (_rows.Count == 0)
        {
            _rows.Add(_rowTemplate);
        }

        while (_rows.Count < _values.Count)
        {
            _rows.Add(Instantiate(_rowTemplate, _rowTemplate.parent));
        }

        for (int i = 0; i < _rows.Count; i++)
        {
            RectTransform row = _rows[i];
            bool isUsed = i < _values.Count;
            row.gameObject.SetActive(isUsed);

            if (!isUsed)
            {
                continue;
            }

            row.anchoredPosition = new Vector2(row.anchoredPosition.x, -(i + 1) * _rowHeight);
            Image bg = row.GetComponent<Image>();

            if (bg != null)
            {
                bg.color = i % 2 == 0 ? _oddRowColor : _evenRowColor;
            }

            DrawRow(row, _values[i]);
        }

        if (_window != null)
        {
            _window.sizeDelta = new Vector2(_window.sizeDelta.x, _tableTop + _headHeight + _values.Count * _rowHeight + _bottomPad);
        }
    }

    private void DrawRow(RectTransform row, CStatRow value)
    {
        TMP_Text name = FindText(row, "Name");
        TMP_Text current = FindText(row, "Current");
        TMP_Text next = FindText(row, "Next");

        if (name != null)
        {
            name.text = value.label;
        }

        if (current != null)
        {
            current.text = value.left;
        }

        if (next == null)
        {
            return;
        }

        if (string.IsNullOrEmpty(value.right))
        {
            next.text = EmptyText;
            next.color = _sameColor;
        }
        else if (value.IsChanged)
        {
            next.text = string.Format(UpFormat, value.right);
            next.color = _upColor;
        }
        else
        {
            next.text = value.right;
            next.color = _sameColor;
        }
    }

    private static TMP_Text FindText(Transform row, string childName)
    {
        Transform child = row.Find(childName);
        return child != null ? child.GetComponent<TMP_Text>() : null;
    }
}
