using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

#region 상세 설명
/*
[목록 한 줄의 상태별 색]
줄 하나는 바탕, 아이콘 칸, 아이콘, 글자처럼 여러 그래픽으로 되어 있고, 상태(보통·강조·잠김)마다 각각 색이 다르다.
Button의 ColorTint는 그래픽 하나만 바꿀 수 있어서, 상태별 색을 표(_parts)로 두고 여기서 한 번에 칠한다.
(이 부품을 쓰는 줄의 Button은 Transition을 None으로 둔다)

- 강조 여부는 두 가지 방법으로 받는다.
  1. 다른 코드가 SetHighlighted를 부른다. (캠프 구역 줄: 3D 구역에 마우스를 올려도 줄이 강조돼야 해서 CCampSlot이 부름)
  2. _selfDrive를 켜면 이 줄의 선택(패드)·마우스 올림을 스스로 받아 강조한다. (구역이 없는 메뉴 줄)
  3. 선택을 줄이 아니라 줄 안의 버튼이 받으면 SetSelectTargets로 그 버튼들을 알려 준다. 그중 하나가 선택돼 있는 동안 강조한다. (대상 우선순위 줄의 좌우 버튼)
- 잠긴 줄은 강조하지 않고 잠김 색과 자물쇠 표시를 쓴다.
*/
#endregion
/// <summary>
/// 목록 한 줄의 상태(보통·강조·잠김)에 맞춰 여러 그래픽의 색과 표시를 바꾼다.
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

    #region 인스펙터
    [SerializeField] private PartColors[] _parts;
    [Tooltip("강조 중에 켜는 오브젝트 (모서리 테두리 등). 없어도 된다")]
    [SerializeField] private GameObject _focusMark;
    [Tooltip("잠겼을 때 켜는 오브젝트 (자물쇠). 없어도 된다")]
    [SerializeField] private GameObject _lockMark;
    [Tooltip("켜면 이 줄의 선택·마우스 올림으로 스스로 강조한다. 다른 코드가 강조를 정하는 줄은 끈다")]
    [SerializeField] private bool _selfDrive;
    #endregion

    #region 내부 변수
    private bool _isHighlighted;
    private bool _isLocked;
    private bool _isSelected;       // _selfDrive일 때만 씀
    private bool _isPointerOver;    // _selfDrive일 때만 씀
    private GameObject[] _selectTargets;    // 이 중 하나가 선택되면 강조 (SetSelectTargets로 받음)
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
        if (_selectTargets == null)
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
        RefreshSelf();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _isPointerOver = false;
        RefreshSelf();
    }

    // 스스로 강조를 정하는 줄만 선택·마우스 올림을 반영
    private void RefreshSelf()
    {
        if (!_selfDrive)
        {
            return;
        }

        SetHighlighted(_isSelected || _isPointerOver);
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

        if (_focusMark != null)
        {
            _focusMark.SetActive(showHighlight);
        }

        if (_lockMark != null)
        {
            _lockMark.SetActive(_isLocked);
        }
    }
}
