using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 동료·총기 강화 카드의 배경, 종류 아이콘과 하단 정보를 그린다. 선택과 입력은 기존 CUpgradeCard가 담당한다.
/// </summary>
public class CCompanionCardView : MonoBehaviour
{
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
    [Header("총기 모델 썸네일 (없으면 종류 아이콘)")]
    [Tooltip("GunType 순서 (권총, 돌격소총, 산탄총, 저격총). 총기 SO의 icon이 비어 있을 때 씀")]
    [SerializeField] private Sprite[] _gunThumbs;
    [SerializeField] private Sprite _revolverThumb;
    [Tooltip("카드 가운데 큰 등급 글자 (총기만)")]
    [SerializeField] private TMP_Text _gradeMark;
    [Tooltip("전용 그림이 없는 총기의 큰 그림 (썸네일 또는 종류 아이콘)")]
    [SerializeField] private Image _gunPreview;
    [SerializeField] private Vector2 _thumbSize = new Vector2(226f, 202f);
    [SerializeField] private Vector2 _thumbPosition = new Vector2(0f, -111f);
    [SerializeField] private Vector2 _iconSize = new Vector2(186f, 150f);
    [SerializeField] private Vector2 _iconPosition = new Vector2(0f, -126f);
    [SerializeField] private Color _normal;
    [SerializeField] private Color _selected;
    [SerializeField] private Color _lightText;
    [SerializeField] private Color _darkText;
    #endregion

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

    // 전용 그림이 없는 총기는 모델 썸네일(없으면 종류 아이콘)을 크게 보여 준다. 같은 카드를 동료가 다시 쓸 수 있다.
    private void DrawIcon(CUpgradeEntry entry)
    {
        bool gun = entry.gunType.HasValue;
        bool usePreview = gun && entry.icon == null;
        Sprite symbol = gun ? GetGunIcon(entry.gunType.Value, entry.isTutorialGun) : _roles[(int)entry.companionType];
        Sprite thumb = gun ? GetGunThumb(entry.gunType.Value, entry.isTutorialGun) : null;
        bool hasThumb = thumb != null;

        _role.sprite = symbol;
        _role.enabled = !usePreview;
        _nameLabel.rectTransform.offsetMin = usePreview
            ? new Vector2(_role.rectTransform.anchoredPosition.x, _nameOffset.y)
            : _nameOffset;

        // 썸네일은 원래 색, 종류 아이콘은 글자색. 등급 글자는 그림 뒤 (배경 바로 위)
        RectTransform rect = _gunPreview.rectTransform;
        rect.sizeDelta = hasThumb ? _thumbSize : _iconSize;
        rect.anchoredPosition = hasThumb ? _thumbPosition : _iconPosition;
        _gunPreview.color = hasThumb ? Color.white : _lightText;
        _gunPreview.enabled = usePreview;
        _gunPreview.sprite = usePreview ? (hasThumb ? thumb : symbol) : null;
        _gradeMark.gameObject.SetActive(usePreview);
        _gradeMark.text = entry.grade.ToString();
    }

    public Sprite GetGunIcon(GunType type, bool tutorial)
    {
        return tutorial && type == GunType.Pistol ? _revolver : _guns[(int)type];
    }

    // 총기 SO의 icon은 팀원 데이터라 건드리지 않고 UI 쪽에서 종류로 고른다
    public Sprite GetGunThumb(GunType type, bool tutorial)
    {
        if (tutorial && type == GunType.Pistol && _revolverThumb != null)
        {
            return _revolverThumb;
        }

        int index = (int)type;
        return _gunThumbs != null && index < _gunThumbs.Length ? _gunThumbs[index] : null;
    }

    public Color GetGradeColor(Grade grade)
    {
        return _grades[(int)grade].color;
    }

    public Sprite GetGradeBackground(Grade grade)
    {
        return _grades[(int)grade].background;
    }

    public static string GetName(CUpgradeEntry entry)
    {
        // 산탄총처럼 데이터 이름과 필터 명칭이 달라도 등급을 두 번 쓰지 않는다.
        if (entry.gunType.HasValue && !string.IsNullOrEmpty(entry.displayName))
        {
            return CNameText.RemoveGrade(entry.displayName, entry.grade);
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

