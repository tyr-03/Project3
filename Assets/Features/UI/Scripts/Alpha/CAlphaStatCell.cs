using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 알파 강화 벌집의 6각형 칸 하나. 스탯 하나의 이름·단계·값을 보여 주고, 고르기·누르기를 알린다.
/// 사용 방법
///  - UIAlphaStatCell(벌집 칸)에 붙이고 _stat에 이 칸의 스탯을 정한다. 알파 강화 파트(CAlphaUpgradePart)가 Draw를 부르고 이벤트를 받는다.
///  - 칸 사이 패드 이동은 Button의 Navigation(Explicit)으로 정한다.
/// </summary>
[RequireComponent(typeof(Button))]
public class CAlphaStatCell : MonoBehaviour, ISelectHandler
{
    #region 인스펙터
    [SerializeField] private StatType _stat;
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _levelLabel;
    [SerializeField] private TMP_Text _valueLabel;
    [Tooltip("이름 위 스탯 아이콘 (없어도 됨)")]
    [SerializeField] private Image _icon;
    [Tooltip("켜면 단계와 값을 한 줄로 \"Lv. 1 | +10\"")]
    [SerializeField] private bool _oneLine;
    [Tooltip("고르지 않은 칸의 단계 글자 색")]
    [SerializeField] private Color _levelColor = new Color(0.75f, 0.82f, 0.88f, 1f);
    [Tooltip("고르지 않은 칸의 바탕 색")]
    [SerializeField] private Color _normalColor = new Color32(32, 50, 68, 255);
    [Tooltip("고르지 않은 칸에 마우스를 올렸을 때 바탕 색")]
    [SerializeField] private Color _hoverColor = new Color32(45, 78, 99, 255);
    [Tooltip("고르지 않은 칸의 이름·아이콘 색")]
    [SerializeField] private Color _normalTextColor = Color.white;
    [Tooltip("고른 칸의 글자·아이콘 색 (강조색 바탕 위)")]
    [SerializeField] private Color _selectedTextColor = new Color32(8, 29, 43, 255);
    #endregion

    #region 상수
    private const string OneLineFormat = "{0}  <color=#{1}>|</color>  <color=#{2}>{3}</color>";
    private const string DividerColor = "4C6A80";
    #endregion

    #region 내부 변수
    private Button _button;
    private string _level;
    private string _value;
    #endregion

    #region 프로퍼티
    public StatType Stat => _stat;
    #endregion

    #region 이벤트
    // 패드·마우스로 이 칸이 골라졌을 때
    public event Action<CAlphaStatCell> OnSelected;
    // 눌렸을 때
    public event Action<CAlphaStatCell> OnClicked;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        _button = GetComponent<Button>();

        #region NullCheck
        if (_nameLabel == null || _levelLabel == null || _valueLabel == null)
        {
            Debug.LogError("[AlphaStatCell] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        _button.onClick.AddListener(OnClickCell);
        #endregion
    }
    #endregion

    /// <summary>
    /// 칸 글자를 채운다.
    /// </summary>
    public void Draw(string statName, string levelText, string valueText, Sprite icon = null)
    {
        _nameLabel.text = statName;
        _levelLabel.text = _level = levelText;
        _valueLabel.text = _value = valueText;

        if (_icon != null)
        {
            _icon.sprite = icon;
            _icon.enabled = icon != null;
        }
    }

    public void DrawSelection(bool selected, Color accent)
    {
        // 캠프 화면은 첫 진입 시 오브젝트 활성화보다 먼저 내용을 그린다.
        if (_button == null)
        {
            _button = GetComponent<Button>();
        }

        // 고른 칸은 바탕을 강조색으로, 나머지는 인스펙터의 바탕 색으로
        ColorBlock colors = _button.colors;
        colors.normalColor = selected ? accent : _normalColor;
        colors.selectedColor = colors.normalColor;
        colors.highlightedColor = selected ? accent : _hoverColor;
        colors.pressedColor = colors.highlightedColor;
        _button.colors = colors;
        _nameLabel.fontStyle = FontStyles.Bold;
        _nameLabel.color = selected ? _selectedTextColor : _normalTextColor;
        _valueLabel.fontStyle = _levelLabel.fontStyle = FontStyles.Bold;
        _valueLabel.color = _levelLabel.color = selected ? _nameLabel.color : accent;

        if (_icon != null)
        {
            _icon.color = _nameLabel.color;
        }

        // 한 줄: 단계는 흐린 글자, 값은 강조색 (고른 칸은 모두 어두운 글자)
        if (_oneLine)
        {
            Color levelColor = selected ? _nameLabel.color : _levelColor;
            _levelLabel.color = levelColor;
            string valueColor = ColorUtility.ToHtmlStringRGB(selected ? _nameLabel.color : accent);
            _levelLabel.text = string.Format(OneLineFormat, _level, DividerColor, valueColor, _value);
            _valueLabel.text = string.Empty;
        }
    }

    public void OnSelect(BaseEventData eventData)
    {
        OnSelected?.Invoke(this);
    }

    private void OnClickCell()
    {
        OnClicked?.Invoke(this);
    }
}
