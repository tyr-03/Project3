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
    #endregion

    #region 내부 변수
    private Button _button;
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
    public void Draw(string statName, string levelText, string valueText)
    {
        _nameLabel.text = statName;
        _levelLabel.text = levelText;
        _valueLabel.text = valueText;
    }

    public void DrawSelection(bool selected, Color accent)
    {
        // 캠프 화면은 첫 진입 시 오브젝트 활성화보다 먼저 내용을 그린다.
        if (_button == null)
        {
            _button = GetComponent<Button>();
        }

        //TODO: 임시로 코드제어 - 향후 변경
        ColorBlock colors = _button.colors;
        colors.normalColor = selected ? accent : new Color32(32, 50, 68, 255);
        colors.selectedColor = colors.normalColor;
        colors.highlightedColor = selected ? accent : new Color32(45, 78, 99, 255);
        colors.pressedColor = colors.highlightedColor;
        _button.colors = colors;
        _nameLabel.fontStyle = FontStyles.Bold;
        _nameLabel.color = selected ? new Color32(8, 29, 43, 255) : Color.white;
        _valueLabel.fontStyle = _levelLabel.fontStyle = FontStyles.Bold;
        _valueLabel.color = _levelLabel.color = selected ? _nameLabel.color : accent;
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
