using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

#region 상세 설명
/*
[목록 한 줄의 상태별 색]
줄 하나는 바탕, 아이콘 칸, 아이콘, 글자처럼 여러 그래픽으로 되어 있고, 상태(보통, 강조, 잠김)마다 각각 색이 다르다.
Button의 ColorTint는 그래픽 하나만 바꿀 수 있어서, 상태별 색을 표(_parts)로 두고 여기서 한 번에 칠한다.
(이 부품을 쓰는 줄의 Button은 Transition을 None으로 둔다)

- 강조 여부는 두 가지 방법으로 받는다.
  1. 다른 코드가 SetHighlighted를 부른다. (캠프 구역 줄: 3D 구역에 마우스를 올려도 줄이 강조돼야 해서 CCampSlot이 부름)
  2. _selfDrive를 켜면 이 줄의 선택(패드), 마우스 올림을 스스로 받아 강조한다. (구역이 없는 메뉴 줄)
  3. 선택을 줄이 아니라 줄 안의 버튼이 받으면 _selectTargets에 그 버튼들을 넣거나 SetSelectTargets로 알려 준다.
     그중 하나가 선택돼 있는 동안 강조한다. (대상 우선순위 줄의 좌우 버튼, 설정 줄의 슬라이더와 값 버튼)
  4. _selectOnHover를 켜면 마우스를 올릴 때 선택을 가져와, 선택된 줄 하나만 강조된다. (일시정지 메뉴의 줄)
     3번 줄이면 줄 안의 버튼 중 누를 수 있는 첫 버튼을 선택한다.
- 잠긴 줄은 강조하지 않고 잠김 색과 자물쇠 표시를 쓴다.
- 알림 색(_noticeParts)은 할 일이 있는 줄을 눈에 띄게 할 때 쓴다. (받을 수 있는 방치 보상 칸)
  SetNotice로 켜고, 보통 상태에서만 보인다. 강조되거나 잠기면 강조, 잠김 색이 우선이다.
*/
#endregion
/// <summary>
/// 목록 한 줄의 상태(보통, 강조, 잠김)에 맞춰 여러 그래픽의 색과 표시를 바꾼다.
/// 사용 방법
///  - 줄 루트에 붙이고 _parts에 그래픽과 상태별 색을, _focusMark(강조 테두리)와 _lockMark(자물쇠)를 연결한다.
///  - 다른 코드가 강조를 정하면 SetHighlighted / SetLocked를 부르고, 스스로 정하게 하려면 _selfDrive를 켠다.
/// </summary>
public class CUIRowStateView : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler
{
    [Serializable]
    private struct PartColors
    {
        public Graphic graphic;
        public Color normal;
        public Color highlighted;
        public Color locked;
    }

    [Serializable]
    private struct NoticeColor
    {
        public Graphic graphic;
        public Color color;
    }

    #region 인스펙터
    [SerializeField] private PartColors[] _parts;
    [Tooltip("알림이 켜져 있을 때 보통 색 대신 쓰는 색. 알림이 없는 줄은 비워 둔다")]
    [SerializeField] private NoticeColor[] _noticeParts;
    [Tooltip("강조 중에 켜는 오브젝트 (모서리 테두리 등). 없어도 된다")]
    [SerializeField] private GameObject _focusMark;
    [Tooltip("잠겼을 때 켜는 오브젝트 (자물쇠). 없어도 된다")]
    [SerializeField] private GameObject _lockMark;
    [Tooltip("줄 안의 키 표시. 연결하면 강조 중에 키 배경 색도 바꾼다. 없어도 된다")]
    [SerializeField] private CInputPromptIcon _keyIcon;
    [SerializeField] private Color _keyNormalColor = Color.white;
    [SerializeField] private Color _keyHighlightedColor = Color.white;
    [Tooltip("켜면 이 줄의 선택, 마우스 올림으로 스스로 강조한다. 다른 코드가 강조를 정하는 줄은 끈다")]
    [SerializeField] private bool _selfDrive;
    [Tooltip("켜면 마우스를 올린 줄이 선택도 가져온다. 강조가 항상 하나만 있어야 하는 메뉴에서 켠다 (_selfDrive와 함께 사용)")]
    [SerializeField] private bool _selectOnHover;
    [Tooltip("줄 대신 선택을 받는 줄 안의 버튼, 슬라이더. 하나가 선택돼 있으면 줄을 강조한다. 없으면 비워 둔다")]
    [SerializeField] private GameObject[] _selectTargets;
    #endregion

    #region 내부 변수
    private bool _isHighlighted;
    private bool _isLocked;
    private bool _isNotice;
    private bool _isSelected;       // _selfDrive일 때만 씀
    private bool _isPointerOver;    // _selfDrive일 때만 씀
    #endregion

    #region 이벤트 함수
    private void OnEnable()
    {
        Apply();
    }

    private void OnDisable()
    {
        _isSelected = false;
        _isPointerOver = false;

        if (_selfDrive)
        {
            _isHighlighted = false;
        }
    }

    // 줄 안의 버튼이 선택을 받는 줄은 지금 선택이 그 버튼인지 매 프레임 확인
    private void LateUpdate()
    {
        if (!HasSelectTargets())
        {
            return;
        }

        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        bool isHighlighted = selected != null && Array.IndexOf(_selectTargets, selected) >= 0;

        if (isHighlighted != _isHighlighted)
        {
            SetHighlighted(isHighlighted);
        }
    }
    #endregion

    /// <summary>
    /// 줄 대신 선택을 받는 버튼들을 정한다. 그중 하나가 선택돼 있는 동안 줄을 강조한다.
    /// </summary>
    /// <param name="targets">줄 안의 버튼 오브젝트들</param>
    public void SetSelectTargets(GameObject[] targets)
    {
        _selectTargets = targets;
    }

    /// <summary>
    /// 강조를 켜고 끈다. 잠긴 줄은 켜도 강조 색을 쓰지 않는다.
    /// </summary>
    public void SetHighlighted(bool isHighlighted)
    {
        _isHighlighted = isHighlighted;
        Apply();
    }

    /// <summary>
    /// 잠김 표시를 켜고 끈다.
    /// </summary>
    public void SetLocked(bool isLocked)
    {
        _isLocked = isLocked;
        Apply();
    }

    /// <summary>
    /// 알림 색을 켜고 끈다. 강조되거나 잠긴 동안에는 보이지 않는다.
    /// </summary>
    public void SetNotice(bool isNotice)
    {
        _isNotice = isNotice;
        Apply();
    }

    public void OnSelect(BaseEventData eventData)
    {
        _isSelected = true;
        RefreshSelf();
    }

    public void OnDeselect(BaseEventData eventData)
    {
        _isSelected = false;
        RefreshSelf();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _isPointerOver = true;

        if (_selectOnHover && EventSystem.current != null)
        {
            SelectOnHover();
        }

        RefreshSelf();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _isPointerOver = false;
        RefreshSelf();
    }

    // 마우스를 올린 줄이 선택을 가져온다. 누를 수 없는 줄은 고르지 않고, 줄 안의 버튼이 이미 선택돼 있으면 그대로 둔다
    private void SelectOnHover()
    {
        if (!HasSelectTargets())
        {
            if (CUISelection.CanSelect(gameObject))
            {
                CUISelection.Select(gameObject);
            }

            return;
        }

        if (Array.IndexOf(_selectTargets, EventSystem.current.currentSelectedGameObject) >= 0)
        {
            return;
        }

        for (int i = 0; i < _selectTargets.Length; i++)
        {
            Selectable selectable = _selectTargets[i].GetComponent<Selectable>();

            if (selectable != null && selectable.IsInteractable())
            {
                selectable.Select();
                return;
            }
        }
    }

    private bool HasSelectTargets()
    {
        return _selectTargets != null && _selectTargets.Length > 0;
    }

    // 스스로 강조를 정하는 줄만 선택, 마우스 올림을 반영
    private void RefreshSelf()
    {
        if (!_selfDrive)
        {
            return;
        }

        // 마우스가 선택을 가져오는 줄은 선택만 보면 된다
        SetHighlighted(_isSelected || (_isPointerOver && !_selectOnHover));
    }

    /// <summary>
    /// 지금 상태의 색과 표시를 칠한다.
    /// </summary>
    private void Apply()
    {
        bool showHighlight = _isHighlighted && !_isLocked;

        if (_parts != null)
        {
            for (int i = 0; i < _parts.Length; i++)
            {
                if (_parts[i].graphic == null)
                {
                    continue;
                }

                _parts[i].graphic.color = _isLocked ? _parts[i].locked
                    : showHighlight ? _parts[i].highlighted
                    : _parts[i].normal;
            }
        }

        if (_isNotice && !_isLocked && !showHighlight)
        {
            ApplyNotice();
        }

        if (_focusMark != null)
        {
            _focusMark.SetActive(showHighlight);
        }

        if (_lockMark != null)
        {
            _lockMark.SetActive(_isLocked);
        }

        if (_keyIcon != null)
        {
            _keyIcon.SetTextKeyColor(showHighlight ? _keyHighlightedColor : _keyNormalColor);
        }
    }

    // 보통 색 위에 알림 색을 덮어 칠한다
    private void ApplyNotice()
    {
        if (_noticeParts == null)
        {
            return;
        }

        for (int i = 0; i < _noticeParts.Length; i++)
        {
            if (_noticeParts[i].graphic != null)
            {
                _noticeParts[i].graphic.color = _noticeParts[i].color;
            }
        }
    }
}
