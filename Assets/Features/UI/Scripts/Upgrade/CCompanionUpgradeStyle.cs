using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 동료·총기 강화와 편성에서 공유 화면의 외형을 바꾼다. 장식은 처음 한 번 만들고 재사용한다.
/// </summary>
public class CCompanionUpgradeStyle : MonoBehaviour
{
    #region 상수
    private const string SortFormat = "정렬  {0}";
    private const string FilterFormat = "속성  {0}";
    #endregion

    #region 인스펙터
    [Serializable]
    private class ButtonView
    {
        public Button button;
        public TMP_Text label;
        public bool primary;
        [NonSerialized] public Sprite originalSprite;
        [NonSerialized] public Image.Type originalType;
        [NonSerialized] public ColorBlock originalColors;
        [NonSerialized] public Color originalText;
        [NonSerialized] public Image decoration;
        [NonSerialized] public RectTransform prompt;
        [NonSerialized] public Vector2 promptPosition;
        [NonSerialized] public Vector2 labelPosition;
    }

    [Header("헤더와 동료 정보, 재화")]
    [SerializeField] private CCompanionUpgradePanels _panels;

    [Header("강화 카드와 미리보기 배경")]
    [SerializeField] private CUpgradeCard _companionCard;
    [SerializeField] private Image _portraitBox;
    [SerializeField] private Sprite _portraitBackground;
    [SerializeField] private Sprite _logo;
    [SerializeField] private Color _logoColor;

    [Header("버튼")]
    [SerializeField] private ButtonView[] _buttons;
    [SerializeField] private Button _action;
    [SerializeField] private Button _levelTab;
    [SerializeField] private Button _starTab;
    [SerializeField] private Button _order;
    [SerializeField] private CDropdownList _sort;
    [SerializeField] private CDropdownList _filter;
    [SerializeField] private ColorBlock _normalColors;
    [SerializeField] private ColorBlock _primaryColors;
    [SerializeField] private Color _borderColor;
    [SerializeField] private Color _stripeColor;
    [SerializeField] private Color _primaryText;
    [SerializeField] private Color _disabledText;
    [SerializeField] private Color _accent;
    [SerializeField] private Color _tabColor;
    [SerializeField] private Sprite _background;
    [SerializeField] private Sprite _primary;
    [SerializeField] private Sprite _border;
    [SerializeField] private Sprite _stripe;
    [SerializeField] private Sprite _focus;
    [SerializeField] private Sprite _upgradeIcon;
    [SerializeField] private Sprite _orderIcon;
    [SerializeField] private Sprite _dropdownIcon;
    #endregion

    #region 내부 변수
    private Sprite _originalBackground;
    private Color _originalColor;
    private Image _portraitLogo;
    private CCompanionCardView _cardView;
    private CUpgradeListPanel _list;
    private Image _levelMark;
    private Image _starMark;
    private Image _actionArrow;
    private Image _orderArrow;
    private Image _sortArrow;
    private Image _filterArrow;
    private Image _frame;
    private ButtonView _actionView;
    private GameObject _lastSelected;
    private bool _applied;
    private readonly System.Collections.Generic.List<Button> _partButtons = new System.Collections.Generic.List<Button>();
    #endregion

    public void Apply(CUpgradeListPanel list, string zone)
    {
        if (_applied)
        {
            return;
        }

        if (_frame == null)
        {
            Prepare();
        }

        _list = list;
        _applied = true;
        _list.SetCompanionCard(_companionCard);
        _panels.Apply(zone);
        _originalBackground = _portraitBox.sprite;
        _originalColor = _portraitBox.color;
        _portraitBox.sprite = _portraitBackground;
        _portraitBox.color = Color.white;
        _portraitLogo.gameObject.SetActive(true);
        foreach (ButtonView view in _buttons)
        {
            Image image = view.button.image;
            view.originalSprite = image.sprite;
            view.originalType = image.type;
            view.originalColors = view.button.colors;
            image.sprite = view.primary ? _primary : _background;
            image.type = Image.Type.Sliced;
            view.button.colors = view.primary ? _primaryColors : _normalColors;
            view.decoration.gameObject.SetActive(true);
            if (view.prompt != null)
            {
                Rect rect = image.rectTransform.rect;
                view.promptPosition = view.prompt.anchoredPosition;
                view.labelPosition = view.label.rectTransform.anchoredPosition;
                float keyX = rect.width < 120f ? 6f : 16f;
                if (view.button == _levelTab || view.button == _starTab)
                {
                    keyX = (rect.width - view.label.preferredWidth - 46f) * 0.5f;
                }
                view.prompt.anchoredPosition = new Vector2(keyX, (view.prompt.rect.height - rect.height) * 0.5f);
                float offset = view.label.horizontalAlignment == HorizontalAlignmentOptions.Left ? 40f : 20f;
                view.label.rectTransform.anchoredPosition += Vector2.right * (rect.width < 120f ? 14f : offset);
            }
            if (view.primary)
            {
                view.originalText = view.label.color;
                view.label.color = _primaryText;
            }
        }

        _list.SetOrderArrow(_orderArrow);
        _sort.SetArrow(_sortArrow, SortFormat);
        _filter.SetArrow(_filterArrow, FilterFormat);
        _actionView.label.rectTransform.anchoredPosition += Vector2.right * 22f;
    }

    private void OnDisable()
    {
        Restore();
    }

    public void Restore()
    {
        if (!_applied)
        {
            return;
        }

        _applied = false;
        _list.SetCompanionCard(null);
        _panels.Restore();
        _portraitBox.sprite = _originalBackground;
        _portraitBox.color = _originalColor;
        _portraitLogo.gameObject.SetActive(false);
        _lastSelected = null;
        _frame.gameObject.SetActive(false);
        _actionView.label.rectTransform.anchoredPosition -= Vector2.right * 22f;
        _list.SetOrderArrow(null);
        _sort.SetArrow(null);
        _filter.SetArrow(null);
        _actionArrow.gameObject.SetActive(false);
        _levelMark.gameObject.SetActive(false);
        _starMark.gameObject.SetActive(false);
        foreach (ButtonView view in _buttons)
        {
            view.button.image.sprite = view.originalSprite;
            view.button.image.type = view.originalType;
            view.button.colors = view.originalColors;
            view.decoration.gameObject.SetActive(false);
            if (view.prompt != null)
            {
                view.prompt.anchoredPosition = view.promptPosition;
                view.label.rectTransform.anchoredPosition = view.labelPosition;
            }
            if (view.primary)
            {
                view.label.color = view.originalText;
            }
        }
    }

    public void DrawDetail(CUpgradeEntry entry, bool level)
    {
        _panels.Draw(entry, level, _cardView);
    }

    public void DrawTabs(bool level)
    {
        _levelMark.gameObject.SetActive(level);
        _starMark.gameObject.SetActive(!level);
        SetTabColor(_levelTab, level);
        SetTabColor(_starTab, !level);
    }

    private void SetTabColor(Button tab, bool selected)
    {
        ColorBlock colors = _normalColors;
        if (selected)
        {
            colors.normalColor = _tabColor;
        }
        tab.colors = colors;
        foreach (ButtonView view in _buttons)
        {
            if (view.button == tab)
            {
                view.label.color = selected ? _accent : Color.white;
                break;
            }
        }
    }

    public void DrawAction(bool level)
    {
        bool active = _action.interactable;
        _actionArrow.gameObject.SetActive(true);
        _actionArrow.rectTransform.anchoredPosition = new Vector2(level ? -54f : -78f, 0f);
        _actionArrow.color = _actionView.label.color = active ? _primaryText : _disabledText;
        _actionView.decoration.gameObject.SetActive(active);
    }

    #region 포커스
    // 화면에 하나만 두고 선택 대상이 달라질 때만 옮긴다. 목록은 풀에서 재사용한 항목도 포함한다.
    private void LateUpdate()
    {
        RefreshFocus();
    }

    // 편성 중에는 이 컴포넌트가 붙은 강화 파트가 꺼져 있어 편성 파트에서 호출한다.
    public void RefreshFocus()
    {
        if (!_applied)
        {
            return;
        }

        GameObject current = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        if (current == _lastSelected && (current != null || !_frame.gameObject.activeSelf))
        {
            return;
        }

        _lastSelected = current;
        _frame.gameObject.SetActive(false);
        if (current == null || !current.TryGetComponent(out Button button))
        {
            return;
        }

        bool item = (_sort.IsOpen && current.transform.IsChildOf(_sort.transform))
            || (_filter.IsOpen && current.transform.IsChildOf(_filter.transform));
        bool card = current.TryGetComponent<CCompanionCardView>(out _);
        if (!item && !card && !HasButton(button))
        {
            return;
        }

        RectTransform rect = _frame.rectTransform;
        rect.SetParent(current.transform, false);
        rect.sizeDelta = item ? Vector2.zero : Vector2.one * (card ? 6f : 10f);
        rect.anchoredPosition = Vector2.zero;
        _frame.gameObject.SetActive(true);
    }

    private bool HasButton(Button button)
    {
        foreach (ButtonView view in _buttons)
        {
            if (view.button == button)
            {
                return true;
            }
        }
        return _partButtons.Contains(button);
    }
    #endregion

    #region 편성
    public Color Accent => _accent;

    public void DrawIdentity(CUpgradeEntry entry)
    {
        _panels.DrawIdentity(entry, _cardView);
    }

    // 각 파트에만 있는 버튼은 처음 한 번만 꾸민다.
    public void PreparePartButtons(Button confirm, params Button[] secondary)
    {
        int start = _partButtons.Count;
        _partButtons.Add(confirm);
        _partButtons.AddRange(secondary);
        for (int i = start; i < _partButtons.Count; i++)
        {
            Button button = _partButtons[i];
            bool primary = button == confirm;
            Image image = button.image;
            image.sprite = primary ? _primary : _background;
            image.type = Image.Type.Sliced;
            button.colors = primary ? _primaryColors : _normalColors;
            AddButtonDecoration(button, primary);

            CInputPromptIcon prompt = button.GetComponentInChildren<CInputPromptIcon>(true);
            if (prompt != null)
            {
                RectTransform key = (RectTransform)prompt.transform;
                key.anchorMin = key.anchorMax = key.pivot = new Vector2(0f, 0.5f);
                key.anchoredPosition = Vector2.right * 16f;
            }

            foreach (TMP_Text text in button.GetComponentsInChildren<TMP_Text>(true))
            {
                if (prompt != null && text.transform.IsChildOf(prompt.transform))
                {
                    continue;
                }

                text.color = primary ? _primaryText : Color.white;
                text.fontStyle |= FontStyles.Bold;
                if (prompt != null && text.horizontalAlignment == HorizontalAlignmentOptions.Left)
                {
                    text.rectTransform.offsetMin += Vector2.right * 40f;
                }
            }
        }
    }

    public void PreparePanel(Transform panel)
    {
        Image image = panel.GetComponent<Image>();
        image.sprite = _background;
        image.type = Image.Type.Sliced;
        image.color = _panels.PanelColor;
        AddImage(panel, _border, _borderColor).transform.SetAsFirstSibling();
    }

    public void PrepareUpgradeCost(params TMP_Text[] labels)
    {
        _panels.PrepareUpgradeCost(labels);
    }

    public void PrepareSlot(CFormationSlot slot)
    {
        Button button = slot.GetComponent<Button>();
        button.image.sprite = _background;
        button.image.type = Image.Type.Sliced;
        button.colors = _normalColors;
        AddImage(slot.transform, _border, _borderColor).transform.SetAsFirstSibling();
        slot.PrepareStyle(_focus, _accent);
    }

    public Sprite GetSlotGun(string id)
    {
        if (string.IsNullOrEmpty(id) || CGameDatabase.Instance == null)
        {
            return null;
        }

        CEquipmentData gun = CGameDatabase.Instance.GetEquipment(id);
        if (gun == null)
        {
            return null;
        }

        return gun.icon != null ? gun.icon : _cardView.GetGunIcon(gun.gunType, gun.isTutorial);
    }
    #endregion

    #region 장식 준비
    private Image AddButtonDecoration(Button button, bool primary)
    {
        if (!primary)
        {
            return AddImage(button.transform, _border, _borderColor);
        }

        float height = ((RectTransform)button.transform).rect.height;
        Image stripe = AddImage(button.transform, _stripe, _stripeColor);
        Place(stripe, new Vector2(1f, 0.5f), new Vector2(height * 0.75f, height), -10f);
        return stripe;
    }

    private void Prepare()
    {
        foreach (ButtonView view in _buttons)
        {
            view.decoration = AddButtonDecoration(view.button, view.primary);

            CInputPromptIcon prompt = view.button.GetComponentInChildren<CInputPromptIcon>(true);
            if (prompt != null)
            {
                view.prompt = (RectTransform)prompt.transform;
            }

            if (view.button == _action)
            {
                _actionView = view;
            }
        }

        _cardView = _companionCard.GetComponent<CCompanionCardView>();
        _portraitLogo = AddImage(_portraitBox.transform, _logo, _logoColor);
        RectTransform logo = _portraitLogo.rectTransform;
        logo.SetAsFirstSibling();
        logo.anchorMin = logo.anchorMax = logo.pivot = Vector2.up;
        logo.sizeDelta = new Vector2(144f, 22f);
        logo.anchoredPosition = new Vector2(25f, -26f);

        _levelMark = AddMark(_levelTab);
        _starMark = AddMark(_starTab);
        _actionArrow = AddImage(_action.transform, _upgradeIcon, _primaryText);
        Place(_actionArrow, Vector2.one * 0.5f, Vector2.one * 38f, -42f);
        _orderArrow = AddImage(_order.transform, _orderIcon, _accent);
        Place(_orderArrow, new Vector2(0f, 0.5f), Vector2.one * 22f, 8f);
        _sortArrow = AddDropdownArrow(_sort);
        _filterArrow = AddDropdownArrow(_filter);
        _frame = AddImage(transform, _focus, Color.white);
        _frame.gameObject.SetActive(false);
    }

    private Image AddDropdownArrow(CDropdownList dropdown)
    {
        Image arrow = AddImage(dropdown.ToggleButton.transform, _dropdownIcon, _accent);
        Place(arrow, new Vector2(1f, 0.5f), Vector2.one * 22f, -10f);
        return arrow;
    }

    private Image AddMark(Button button)
    {
        Image mark = AddImage(button.transform, null, _accent);
        RectTransform rect = mark.rectTransform;
        rect.anchorMax = Vector2.right;
        rect.pivot = new Vector2(0.5f, 0f);
        rect.sizeDelta = new Vector2(-18f, 4f);
        return mark;
    }

    internal static Image AddImage(Transform parent, Sprite sprite, Color color)
    {
        Image image = new GameObject(sprite != null ? sprite.name : "SelectedMark", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image)).GetComponent<Image>();
        RectTransform rect = image.rectTransform;
        rect.SetParent(parent, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;
        image.gameObject.layer = parent.gameObject.layer;
        image.raycastTarget = false;
        image.sprite = sprite;
        image.color = color;
        if (sprite != null && sprite.border != Vector4.zero)
        {
            image.type = Image.Type.Sliced;
            image.fillCenter = false;
        }
        return image;
    }

    private static void Place(Image image, Vector2 anchor, Vector2 size, float x)
    {
        RectTransform rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = anchor;
        x += (0.5f - anchor.x) * size.x;
        rect.sizeDelta = size;
        rect.anchoredPosition = new Vector2(x, 0f);
    }
    #endregion
}
