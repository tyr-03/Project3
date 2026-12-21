using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 동료·총기 강화의 구역 제목, 대상 정보, 비용 표시. 다른 파트로 나갈 때 공용 레이아웃을 복원한다.
/// </summary>
[Serializable]
public class CCompanionUpgradePanels
{
    private const string LevelFormat = "<size=19>Lv.</size> {0}";

    [Serializable]
    private class LabelView
    {
        public TMP_Text label;
        public Vector2 position;
        public Vector2 size;
        public Color color;
        public float fontSize;
        public float minimum;
        public bool right;

        private Vector2 _anchor;
        private Vector2 _pivot;
        private Vector2 _position;
        private Vector2 _size;
        private Color _color;
        private float _fontSize;
        private float _min;
        private float _max;
        private bool _auto;
        private TextAlignmentOptions _alignment;
        private FontStyles _style;

        public void Apply()
        {
            RectTransform rect = label.rectTransform;
            _anchor = rect.anchorMin;
            _pivot = rect.pivot;
            _position = rect.anchoredPosition;
            _size = rect.sizeDelta;
            _color = label.color;
            _fontSize = label.fontSize;
            _auto = label.enableAutoSizing;
            _min = label.fontSizeMin;
            _max = label.fontSizeMax;
            _alignment = label.alignment;
            _style = label.fontStyle;

            Style(label);
        }

        public void Style(TMP_Text label)
        {
            Place(label.rectTransform, position, size);
            label.color = color;
            label.fontSize = fontSize;
            label.fontSizeMin = minimum;
            label.fontSizeMax = fontSize;
            label.enableAutoSizing = true;
            label.alignment = right ? TextAlignmentOptions.Right : TextAlignmentOptions.Left;
            label.fontStyle = FontStyles.Bold;
        }

        public void Restore()
        {
            RectTransform rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = _anchor;
            rect.pivot = _pivot;
            rect.anchoredPosition = _position;
            rect.sizeDelta = _size;
            label.color = _color;
            label.fontSize = _fontSize;
            label.fontSizeMin = _min;
            label.fontSizeMax = _max;
            label.enableAutoSizing = _auto;
            label.alignment = _alignment;
            label.fontStyle = _style;
        }
    }

    #region 인스펙터
    [SerializeField] private LabelView _title;
    [SerializeField] private LabelView _name;
    [SerializeField] private LabelView _level;
    [SerializeField] private LabelView[] _costLabels;
    [SerializeField] private Image _costBar;
    [SerializeField] private Sprite _header;
    [SerializeField] private Sprite _badge;
    [SerializeField] private Sprite _funds;
    [SerializeField] private Sprite _material;
    [SerializeField] private Sprite _piece;
    [SerializeField] private Sprite _gunPiece;
    [SerializeField] private Color _pieceColor;
    [SerializeField] private Color _identityColor;
    #endregion

    private Image _heading;
    private Image _identity;
    private Image _gradeFrame;
    private Image _currency;
    private TMP_Text _zone;
    private TMP_Text _grade;
    private Sprite _originalFunds;
    private Color _originalColor;

    public Color PanelColor => _identityColor;

    // 프리팹의 기본 참조는 알파 비용 패널이다. 동료·총기의 별도 패널에도 같은 배치를 쓴다.
    public void PrepareUpgradeCost(TMP_Text[] labels)
    {
        Image bar = labels[0].transform.parent.GetComponent<Image>();
        bar.sprite = _funds;
        bar.color = Color.white;
        for (int i = 0; i < labels.Length; i++)
        {
            _costLabels[i].Style(labels[i]);
        }
        _currency = AddCurrency(bar);
    }

    public void Apply(string zone)
    {
        if (_heading == null)
        {
            Prepare();
        }

        _title.Apply();
        _name.Apply();
        _level.Apply();
        foreach (LabelView view in _costLabels)
        {
            view.Apply();
        }

        _zone.text = zone;
        _heading.gameObject.SetActive(true);
        _identity.gameObject.SetActive(true);
        _originalFunds = _costBar.sprite;
        _originalColor = _costBar.color;
        _costBar.sprite = _funds;
        _costBar.color = Color.white;
    }

    public void Restore()
    {
        _title.Restore();
        _name.Restore();
        _level.Restore();
        foreach (LabelView view in _costLabels)
        {
            view.Restore();
        }

        _heading.gameObject.SetActive(false);
        _identity.gameObject.SetActive(false);
        _costBar.sprite = _originalFunds;
        _costBar.color = _originalColor;
    }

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
        _name.label.text = CCompanionCardView.GetName(entry);
        _level.label.text = string.Format(LevelFormat, entry.level);
    }

    private void Prepare()
    {
        _heading = CCompanionUpgradeStyle.AddImage(_title.label.transform.parent, _header, Color.white);
        _heading.transform.SetAsFirstSibling();
        Place(_heading.rectTransform, new Vector2(48f, -20f), new Vector2(1824f, 88f));
        _zone = AddLabel(_heading, _title.label, 23f, _title.color);
        Place(_zone.rectTransform, new Vector2(16f, 0f), new Vector2(100f, 88f));

        _identity = CCompanionUpgradeStyle.AddImage(_name.label.transform.parent, null, _identityColor);
        _identity.name = "CompanionIdentity";
        _identity.transform.SetAsFirstSibling();
        Place(_identity.rectTransform, new Vector2(0f, -488f), new Vector2(780f, 80f));
        _gradeFrame = CCompanionUpgradeStyle.AddImage(_identity.transform, _badge, Color.white);
        Place(_gradeFrame.rectTransform, new Vector2(24f, -22f), new Vector2(64f, 36f));
        _grade = AddLabel(_gradeFrame, _name.label, 18f, Color.white);
        _grade.fontStyle |= FontStyles.Italic;
        Place(_grade.rectTransform, Vector2.zero, new Vector2(64f, 36f));

        AddCurrency(_costBar);
    }

    private Image AddCurrency(Image bar)
    {
        Image icon = CCompanionUpgradeStyle.AddImage(bar.transform, _material, Color.white);
        Place(icon.rectTransform, new Vector2(32f, -53f), Vector2.one * 52f);
        return icon;
    }

    private static TMP_Text AddLabel(Image parent, TMP_Text template, float size, Color color)
    {
        TMP_Text label = UnityEngine.Object.Instantiate(template, parent.transform, false);
        label.raycastTarget = false;
        label.alignment = TextAlignmentOptions.Center;
        label.fontStyle = FontStyles.Bold;
        label.enableAutoSizing = true;
        label.fontSizeMin = size * 0.75f;
        label.fontSizeMax = size;
        label.fontSize = size;
        label.color = color;
        return label;
    }

    private static void Place(RectTransform rect, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }
}

