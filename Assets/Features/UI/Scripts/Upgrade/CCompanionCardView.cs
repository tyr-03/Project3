using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 동료·총기 강화 카드의 배경, 종류 아이콘과 하단 정보를 그린다. 선택과 입력은 기존 CUpgradeCard가 담당한다.
/// </summary>
public class CCompanionCardView : MonoBehaviour
{
    private const string GradeSuffixFormat = " {0}";
    private const string DefaultNameFormat = "{0} {1}";

    #region 인스펙터
    [Serializable]
    private class GradeStyle
    {
        public Sprite background;
        public Color color;
    }

    [SerializeField] private Image _background;
    [SerializeField] private Image _level;
    [SerializeField] private Image _role;
    [SerializeField] private Image _footer;
    [SerializeField] private Image _line;
    [SerializeField] private TMP_Text _levelLabel;
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _gradeLabel;
    [Tooltip("Grade 순서 (C, R, SR, SSR)")]
    [SerializeField] private GradeStyle[] _grades;
    [Tooltip("CompanionType 순서 (힐러, 에스퍼, 딜러, 오퍼레이터)")]
    [SerializeField] private Sprite[] _roles;
    [Tooltip("GunType 순서 (권총, 돌격소총, 산탄총, 저격총)")]
    [SerializeField] private Sprite[] _guns;
    [SerializeField] private Sprite _revolver;
    [SerializeField] private Color _normal;
    [SerializeField] private Color _selected;
    [SerializeField] private Color _lightText;
    [SerializeField] private Color _darkText;
    #endregion

    private Image _gunPreview;
    private Vector2 _nameOffset;

    private bool _prepared;

    public void Draw(CUpgradeEntry entry)
    {
        if (!_prepared)
        {
            _nameOffset = _nameLabel.rectTransform.offsetMin;
            _prepared = true;
        }

        GradeStyle grade = _grades[(int)entry.grade];
        _background.sprite = grade.background;
        _line.color = grade.color;
        DrawIcon(entry);

        _nameLabel.text = GetName(entry);
    }

    // 전용 그림이 없는 총기만 종류 아이콘을 크게 보여 준다. 같은 카드를 동료가 다시 쓸 수 있다.
    private void DrawIcon(CUpgradeEntry entry)
    {
        bool gun = entry.gunType.HasValue;
        bool usePreview = gun && entry.icon == null;
        Sprite symbol = gun ? GetGunIcon(entry.gunType.Value, entry.isTutorialGun) : _roles[(int)entry.companionType];

        _role.sprite = symbol;
        _role.enabled = !usePreview;
        _nameLabel.rectTransform.offsetMin = usePreview
            ? new Vector2(_role.rectTransform.anchoredPosition.x, _nameOffset.y)
            : _nameOffset;

        if (usePreview && _gunPreview == null)
        {
            _gunPreview = CCompanionUpgradeStyle.AddImage(transform, symbol, _lightText);
            _gunPreview.transform.SetAsFirstSibling();
            _gunPreview.preserveAspect = true;
            RectTransform rect = _gunPreview.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 1f);
            rect.sizeDelta = new Vector2(186f, 150f);
            rect.anchoredPosition = new Vector2(0f, -126f);
        }

        if (_gunPreview != null)
        {
            _gunPreview.enabled = usePreview;
            _gunPreview.sprite = usePreview ? symbol : null;
        }
    }

    public Sprite GetGunIcon(GunType type, bool tutorial)
    {
        return tutorial && type == GunType.Pistol ? _revolver : _guns[(int)type];
    }

    public Color GetGradeColor(Grade grade)
    {
        return _grades[(int)grade].color;
    }

    public static string GetName(CUpgradeEntry entry)
    {
        // 산탄총처럼 데이터 이름과 필터 명칭이 달라도 등급을 두 번 쓰지 않는다.
        if (entry.gunType.HasValue && !string.IsNullOrEmpty(entry.displayName))
        {
            string suffix = string.Format(GradeSuffixFormat, entry.grade);
            return entry.displayName.EndsWith(suffix, StringComparison.Ordinal)
                ? entry.displayName.Substring(0, entry.displayName.Length - suffix.Length)
                : entry.displayName;
        }

        // 기본 이름에 붙은 등급만 분리하고 별도 고유 이름은 그대로 표시한다.
        string defaultName = string.Format(DefaultNameFormat, entry.kindName, entry.grade);
        return entry.displayName == defaultName ? entry.kindName : entry.displayName;
    }

    public void SetSelected(bool selected)
    {
        Color text = selected ? _darkText : _lightText;
        _level.color = _footer.color = selected ? _selected : _normal;
        _role.color = _nameLabel.color = _levelLabel.color = text;
        _gradeLabel.color = selected ? _darkText : _line.color;
        _line.enabled = !selected;
    }

}

