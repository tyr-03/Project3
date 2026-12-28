using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
동료 한 명이 먼저 노릴 적(가까운, 먼, 강한, 약한 적)을 고르는 칸. 편성 슬롯의 이름 칸 위에 놓인다.
- 정해진 대상은 고른 칸 색, 커서가 있는 아이콘은 커서 색이다. (CUICellView)
- 글자는 정해진 대상을 보여 주고, 커서가 이 칸에 있는 동안은 커서가 있는 대상을 보여 준다.
- 값을 저장하거나 다음 동료로 넘어가는 일은 편성 파트(CFormationPart)가 한다.
*/
#endregion
/// <summary>
/// 편성 슬롯 위에서 동료의 대상 우선순위를 고르는 칸
/// 사용 방법
///  - UIFormationSlot 프리팹 안에 있고, 슬롯이 Draw로 켜고 Hide로 끈다.
///  - _buttons에 아이콘 버튼(CUICellView, CPressListener가 함께 붙음)을 ETargetPriority 순서로 연결하고, OnPicked(대상, 확인 입력인지)를 구독한다.
/// </summary>
public class CTargetPicker : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private Button[] _buttons;
    [SerializeField] private TMP_Text _valueLabel;
    #endregion

    #region 내부 변수
    private ETargetPriority _value;
    #endregion

    #region 프로퍼티
    public Selectable First => _buttons[0];
    public Selectable Last => _buttons[_buttons.Length - 1];
    // 지금 정해진 대상의 아이콘
    public Selectable Current => _buttons[(int)_value];
    #endregion

    #region 이벤트
    // 골랐을 때 (대상, 확인 입력이면 true)
    public event Action<ETargetPriority, bool> OnPicked;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        for (int i = 0; i < _buttons.Length; i++)
        {
            ETargetPriority priority = (ETargetPriority)i;
            _buttons[i].GetComponent<CPressListener>().OnPressed += isMouse => OnPicked?.Invoke(priority, !isMouse);
        }
    }

    private void Update()
    {
        _valueLabel.text = CTargetPriorityRow.GetText(GetShownValue());
    }
    #endregion

    /// <summary>
    /// 칸을 켜고 정해진 대상을 표시한다.
    /// </summary>
    public void Draw(ETargetPriority value)
    {
        _value = value;
        gameObject.SetActive(true);

        for (int i = 0; i < _buttons.Length; i++)
        {
            _buttons[i].GetComponent<CUICellView>().SetSelected(i == (int)value);
        }
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    /// <summary>
    /// 좌우 이동을 잇는다. 양 끝에서는 옆 동료의 칸으로 넘어간다.
    /// </summary>
    public void Link(Selectable left, Selectable right, Selectable down)
    {
        for (int i = 0; i < _buttons.Length; i++)
        {
            Selectable before = i > 0 ? _buttons[i - 1] : left;
            Selectable after = i < _buttons.Length - 1 ? _buttons[i + 1] : right;
            _buttons[i].navigation = CUINavigation.Make(null, down, before, after);
        }
    }

    // 커서가 이 칸에 있으면 커서가 있는 대상, 아니면 정해진 대상
    private ETargetPriority GetShownValue()
    {
        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;

        for (int i = 0; i < _buttons.Length; i++)
        {
            if (_buttons[i].gameObject == selected)
            {
                return (ETargetPriority)i;
            }
        }

        return _value;
    }
}
