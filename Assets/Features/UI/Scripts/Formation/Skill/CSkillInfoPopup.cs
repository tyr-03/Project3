using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 스킬 상세정보 창 (아이콘, 이름, 설명, 수치 줄). 레벨로 오르는 값이 있으면 다음 레벨의 값도 보여 준다.
/// 사용 방법
///  - UISkillInfoPopup 프리팹을 UIFormationPart에 넣고, 편성 파트가 Open(보유 동료, 동료 데이터, 성급)을 부른다.
///  - 줄 수에 따라 창의 높이가 저절로 바뀐다. (LayoutGroup)
/// </summary>
public class CSkillInfoPopup : CUIWindow
{
    #region 상수
    private const string LevelFormat = "Lv.{0}";
    private const string CooldownName = "재사용 대기시간";
    private const string RangeName = "범위";
    private const string RangeFormat = "0.#";
    #endregion

    #region 인스펙터
    [SerializeField] private CUIArtData _art;
    [SerializeField] private GameObject _root;              // 어두운 배경 + 창 (처음엔 꺼 둠)
    [SerializeField] private Image _background;
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _starLabel;
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _descriptionLabel;
    [SerializeField] private CValueChangeView _levelView;
    [SerializeField] private GameObject _passiveMark;
    [SerializeField] private Transform _rowParent;
    [SerializeField] private CValueChangeView _rowPrefab;
    [SerializeField] private Button _closeButton;
    #endregion

    #region 내부 변수
    private readonly List<CValueChangeView> _rows = new List<CValueChangeView>();
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_art == null || _root == null || _background == null || _icon == null || _starLabel == null
            || _nameLabel == null || _descriptionLabel == null || _levelView == null || _passiveMark == null
            || _rowParent == null || _rowPrefab == null || _closeButton == null)
        {
            Debug.LogError("[SkillInfoPopup] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        _closeButton.onClick.AddListener(OnClickClose);
        _root.SetActive(false);
    }

    private void OnDisable()
    {
        Close();
    }
    #endregion

    /// <summary>
    /// 창을 연다. 그 성급에 등록된 효과가 없으면 열지 않는다.
    /// </summary>
    public void Open(OwnedCompanion owned, CCompanionData data, int star)
    {
        CSkillInfo info = CSkillInfo.Build(owned, data, star);

        if (!enabled || info == null || IsOpen)
        {
            return;
        }

        _background.sprite = _art.GetGradeBackground(data.grade);
        _icon.sprite = _art.GetSkillIcon(info.companionType, info.unlock);
        _starLabel.text = star.ToString();
        _nameLabel.text = info.name;
        _descriptionLabel.text = info.description;
        _passiveMark.SetActive(info.isPassive);
        _levelView.gameObject.SetActive(info.IsGrowing);
        _levelView.Draw(string.Empty, string.Format(LevelFormat, owned.Level), string.Format(LevelFormat, owned.Level + 1));

        if (!info.isPassive)
        {
            AddCastRows(info, data);
        }

        DrawRows(info.rows);
        _root.SetActive(true);
        OpenWindow(_closeButton.gameObject);
    }

    /// <summary>
    /// 창을 닫고 열기 전 선택으로 되돌린다.
    /// </summary>
    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        _root.SetActive(false);
        CloseWindow(true);
    }

    public override bool HandleBack()
    {
        return CloseOnBack(Close);
    }

    // 직접 쓰는 스킬에만 있는 값
    private static void AddCastRows(CSkillInfo info, CCompanionData data)
    {
        AddRow(info, CooldownName, CSkillValuePreview.FormatValue(SkillValueKind.Seconds, data.SkillCooldown));

        if (data.skill.range > 0f)
        {
            AddRow(info, RangeName, data.skill.range.ToString(RangeFormat));
        }
    }

    private static void AddRow(CSkillInfo info, string name, string value)
    {
        SkillInfoRow row = new SkillInfoRow();
        row.name = name;
        row.now = value;
        row.next = value;
        info.rows.Add(row);
    }

    private void DrawRows(List<SkillInfoRow> rows)
    {
        while (_rows.Count < rows.Count)
        {
            _rows.Add(Instantiate(_rowPrefab, _rowParent));
        }

        for (int i = 0; i < _rows.Count; i++)
        {
            bool isUsed = i < rows.Count;
            _rows[i].gameObject.SetActive(isUsed);

            if (isUsed)
            {
                _rows[i].Draw(rows[i].name, rows[i].now, rows[i].next);
                // 한 줄씩 번갈아 바탕을 깐다
                _rows[i].GetComponent<Image>().enabled = i % 2 == 0;
            }
        }
    }

    private void OnClickClose()
    {
        Close();
    }
}
