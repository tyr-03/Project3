using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 알파 장비 화면 아래의 작은 총기 카드 ("현재 장착" → "교체 후보")
/// 사용 방법
///  - UICampManage 프리팹 AlphaGearPart/SwapPreview 아래 CurrentCard / CandidateCard에 있다.
///  - CAlphaGearPart가 Draw로 채운다. 그림·등급 바탕은 CCompanionUpgradeStyle에서 받아 온다.
/// </summary>
public class CAlphaSwapCard : MonoBehaviour
{
    #region 상수
    private const string LevelFormat = "Lv. {0}";
    #endregion

    #region 인스펙터
    [SerializeField] private Image _background;     // 등급 바탕 (사선 무늬)
    [SerializeField] private Image _thumb;          // 총기 그림
    [SerializeField] private TMP_Text _mark;        // 뒤에 깔린 큰 등급 글자
    [SerializeField] private TMP_Text _grade;
    [SerializeField] private TMP_Text _name;
    [SerializeField] private TMP_Text _level;
    [SerializeField] private Image _line;           // 아래 등급색 줄
    [Tooltip("등급 글자 밝기 (밝은 띠 위에서는 낮춰 읽기 쉽게)")]
    [SerializeField, Range(0.2f, 1f)] private float _gradeShade = 1f;
    #endregion

    /// <summary>
    /// 카드를 채운다. entry가 없으면 끈다.
    /// </summary>
    public void Draw(CUpgradeEntry entry, CCompanionUpgradeStyle style)
    {
        gameObject.SetActive(entry != null);
        if (entry == null || style == null)
        {
            return;
        }

        Color gradeColor = style.GetGradeColor(entry.grade);
        _background.sprite = style.GetGradeBackground(entry.grade);
        _thumb.sprite = entry.gunType.HasValue ? style.GetGunThumb(entry.gunType.Value, entry.isTutorialGun) : null;
        _thumb.enabled = _thumb.sprite != null;
        _mark.text = _grade.text = entry.grade.ToString();
        _grade.color = new Color(gradeColor.r * _gradeShade, gradeColor.g * _gradeShade, gradeColor.b * _gradeShade, gradeColor.a);
        _name.text = CCompanionCardView.GetName(entry);
        _level.text = string.Format(LevelFormat, entry.level);

        if (_line != null)
        {
            _line.color = gradeColor;
        }
    }
}
