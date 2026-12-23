using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 동료·총기 강화와 편성의 대상 정보(등급 배지, 이름, 레벨)와 비용 재화 아이콘을 그린다.
/// 배치와 색은 UICampManage 프리팹에서 정한다.
/// </summary>
[Serializable]
public class CCompanionUpgradePanels
{
    private const string LevelFormat = "<size=19>Lv.</size> {0}";
    private const string NameSuffixFormat = "<size=60%><color=#BFD1E0>  {0}</color></size>";

    #region 인스펙터
    [SerializeField] private TMP_Text _name;
    [SerializeField] private TMP_Text _level;
    [SerializeField] private Image _gradeFrame;
    [SerializeField] private TMP_Text _grade;
    [Tooltip("강화 파트 비용 줄의 재화 아이콘")]
    [SerializeField] private Image _currency;
    [SerializeField] private Sprite _material;
    [SerializeField] private Sprite _piece;
    [SerializeField] private Sprite _gunPiece;
    [SerializeField] private Color _pieceColor;
    #endregion

    #region 프로퍼티
    public bool IsReady => _name != null && _level != null && _gradeFrame != null && _grade != null && _currency != null;
    #endregion

    public void Draw(CUpgradeEntry entry, bool level, CCompanionCardView card)
    {
        bool gunPiece = !level && entry != null && entry.gunType.HasValue;
        _currency.sprite = level ? _material : _piece;
        _currency.color = Color.white;
        if (gunPiece)
        {
            _currency.sprite = _gunPiece;
            _currency.color = _pieceColor;
        }
        DrawIdentity(entry, card);
    }

    public void DrawIdentity(CUpgradeEntry entry, CCompanionCardView card)
    {
        _gradeFrame.gameObject.SetActive(entry != null);
        if (entry == null)
        {
            return;
        }

        _gradeFrame.color = _grade.color = card.GetGradeColor(entry.grade);
        _grade.text = entry.grade.ToString();
        _name.text = CCompanionCardView.GetName(entry);
        _level.text = string.Format(LevelFormat, entry.level);
    }

    // 이름 뒤에 작은 부가 문구 (스킬 변경 화면의 "★4")
    public void AppendNameSuffix(string suffix)
    {
        if (!string.IsNullOrEmpty(suffix))
        {
            _name.text += string.Format(NameSuffixFormat, suffix);
        }
    }
}
