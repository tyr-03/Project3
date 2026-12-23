using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 스킬 변경 화면의 스킬 카드 한 장 (성급 탭, 상태 표시, 아이콘, 효과 이름, 수치)
/// 사용 방법
///  - UIFormationPart 프리팹 SkillChangeView 안에 다섯 장(★1~★5)이 있다. 스킬 변경 화면(CSkillChangeView)이 Draw로 그린다.
///  - 고르기(패드 이동, 마우스 한 번 클릭) = 왼쪽 설명만 바꿈, 확인 입력 · 더블클릭 = 이 스킬로 바꾸기
/// </summary>
public class CSkillChangeCard : Selectable, IPointerClickHandler, ISubmitHandler
{
    /// <summary>
    /// 카드 상태
    /// </summary>
    public enum EState
    {
        Normal,     // 고를 수 있음
        Using,      // 지금 사용 중
        Passive,    // 상시 적용 (고를 것 없음)
        Replaced,   // 상위 성급 효과로 대체됨
        Locked,     // 성급이 모자라 미해금
        Missing,    // 등록된 효과 없음
    }

    #region 인스펙터
    [SerializeField] private Image _background;     // 아래 글자 칸
    [SerializeField] private Image _art;            // 위 그림 칸
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _symbol;      // 아이콘이 없을 때 "—"
    [SerializeField] private TMP_Text _starLabel;
    [SerializeField] private Image _badge;
    [SerializeField] private TMP_Text _badgeLabel;
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _valueLabel;
    [SerializeField] private Image _bottomLine;
    [SerializeField] private GameObject _focusFrame; // 고른 카드 흰 테두리
    #endregion

    #region 내부 변수
    private int _star;
    #endregion

    #region 이벤트
    public event Action<int> OnPeek;        // 고름 (성급)
    public event Action<int> OnApply;       // 바꾸기 (성급)
    #endregion

    #region 프로퍼티
    public int Star => _star;
    #endregion

    /// <summary>
    /// 카드를 그린다.
    /// </summary>
    public void Draw(int star, EState state, string effectName, string valueText, Sprite icon, CSkillChangeView.CardTone tone, string badgeText)
    {
        _star = star;
        _starLabel.text = "★" + star;
        _nameLabel.text = effectName;
        _valueLabel.text = valueText;

        _icon.sprite = icon;
        _icon.enabled = icon != null && state != EState.Missing;
        _symbol.gameObject.SetActive(!_icon.enabled);

        _art.color = tone.art;
        _background.color = tone.background;
        _icon.color = tone.icon;
        _symbol.color = tone.icon;
        _nameLabel.color = tone.name;
        _valueLabel.color = tone.value;
        _bottomLine.color = tone.line;

        bool hasBadge = !string.IsNullOrEmpty(badgeText);
        _badge.gameObject.SetActive(hasBadge);
        _badge.color = tone.badge;
        _badgeLabel.text = badgeText;
    }

    public void SetFocus(bool isFocused)
    {
        _focusFrame.SetActive(isFocused);
    }

    #region 입력
    public override void OnSelect(BaseEventData eventData)
    {
        base.OnSelect(eventData);
        OnPeek?.Invoke(_star);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        OnPeek?.Invoke(_star);

        if (eventData.clickCount >= 2)
        {
            OnApply?.Invoke(_star);
        }
    }

    public void OnSubmit(BaseEventData eventData)
    {
        OnApply?.Invoke(_star);
    }
    #endregion
}
