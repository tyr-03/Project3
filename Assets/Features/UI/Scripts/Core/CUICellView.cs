using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

#region 상세 설명
/*
[칸의 상태]
카드, 슬롯, 버튼처럼 고를 수 있는 칸은 아래 상태를 같은 색으로 보여 준다.
- 보통: _parts의 normal 색
- 고른 칸(SetSelected): selected 색. 커서가 다른 곳에 있어도 유지된다.
- 커서가 있는 칸: focused 색. 고른 칸에 커서가 오면 focused가 우선이다.
- 눌러도 아무 일이 없는 칸(SetBlocked): 커서가 와도 색은 그대로이고 테두리(_blockedOutline)만 켠다.
- 지금 쓰지 않는 칸(SetDimmed): 어두운 덮개(_dimCover)를 켠다. 커서가 오면 덮개를 끈다. 눌러도 아무 일이 없는 칸은 계속 어둡다.

커서는 EventSystem의 선택으로 판단한다. 마우스를 올렸을 때도 커서로 보려면 CSelectOnPointer를 같이 붙인다.
고르거나 커서가 있을 때만 보이는 테두리는 _frame에 연결한다. 색은 _parts에 넣어 같이 바꾼다.
색은 CUIColors에서 이름으로 가져오고, 불투명도는 프리팹의 그래픽에 정해 둔 값을 그대로 쓴다.
*/
#endregion
/// <summary>
/// 고를 수 있는 칸 하나의 상태(보통, 고름, 커서, 누를 수 없음, 어두움)를 색과 테두리로 보여 준다.
/// 사용 방법
///  - Button이 있는 오브젝트에 붙이고 _parts에 색이 바뀌는 그래픽을 연결한다. Button의 Transition은 None으로 둔다.
///  - 칸을 채우는 코드가 SetSelected / SetBlocked / SetDimmed를 부른다. 커서 표시는 스스로 한다.
/// </summary>
public class CUICellView : MonoBehaviour, ISelectHandler, IDeselectHandler
{
    [Serializable]
    private struct CellPart
    {
        public Graphic graphic;
        public EUIColor normal;
        public EUIColor selected;
        public EUIColor focused;
    }

    #region 인스펙터
    [SerializeField] private CellPart[] _parts;
    [Tooltip("고르거나 커서가 있을 때만 켜는 테두리. 없어도 된다")]
    [SerializeField] private GameObject _frame;
    [Tooltip("눌러도 아무 일이 없는 칸에 커서가 왔을 때 켜는 테두리. 없어도 된다")]
    [SerializeField] private GameObject _blockedOutline;
    [Tooltip("지금 쓰지 않는 칸을 덮는 어두운 그림. 없어도 된다")]
    [SerializeField] private GameObject _dimCover;
    #endregion

    #region 이벤트
    // 강조가 켜지거나 꺼졌을 때. 고르거나 커서가 있어 강조 중이면 true
    public event Action<bool> OnHighlighted;
    #endregion

    #region 내부 변수
    private bool _isFocused;
    private bool _isSelected;
    private bool _isBlocked;
    private bool _isDimmed;
    private bool _isHighlightNotified;  // OnHighlighted로 마지막에 알린 값
    #endregion

    #region 프로퍼티
    // 고르거나 커서가 있어 강조 중인지. 이벤트보다 늦게 켜진 쪽이 처음 모양을 맞출 때 읽는다
    public bool IsHighlighted => (_isFocused && !_isBlocked) || _isSelected;
    #endregion

    #region 이벤트 함수
    private void OnEnable()
    {
        Apply();
    }

    private void OnDisable()
    {
        _isFocused = false;
    }
    #endregion

    /// <summary>
    /// 고른 칸으로 표시할지 정한다.
    /// </summary>
    public void SetSelected(bool isSelected)
    {
        _isSelected = isSelected;
        Apply();
    }

    /// <summary>
    /// 눌러도 아무 일이 없는 칸으로 표시할지 정한다.
    /// </summary>
    public void SetBlocked(bool isBlocked)
    {
        _isBlocked = isBlocked;
        Apply();
    }

    /// <summary>
    /// 지금 쓰지 않는 칸으로 어둡게 할지 정한다.
    /// </summary>
    public void SetDimmed(bool isDimmed)
    {
        _isDimmed = isDimmed;
        Apply();
    }

    public void OnSelect(BaseEventData eventData)
    {
        _isFocused = true;
        Apply();
    }

    public void OnDeselect(BaseEventData eventData)
    {
        _isFocused = false;
        Apply();
    }

    private void Apply()
    {
        bool showFocus = _isFocused && !_isBlocked;

        for (int i = 0; i < _parts.Length; i++)
        {
            Color color = CUIColors.Get(GetColorName(_parts[i], showFocus));
            color.a = _parts[i].graphic.color.a;
            _parts[i].graphic.color = color;
        }

        if (_blockedOutline != null)
        {
            _blockedOutline.SetActive(_isFocused && _isBlocked);
        }

        if (_dimCover != null)
        {
            _dimCover.SetActive(_isDimmed && !showFocus);
        }

        if (_frame != null)
        {
            _frame.SetActive(IsHighlighted);
        }

        // 강조가 정말 바뀌었을 때만 알린다
        if (_isHighlightNotified != IsHighlighted)
        {
            _isHighlightNotified = IsHighlighted;
            OnHighlighted?.Invoke(_isHighlightNotified);
        }
    }

    private EUIColor GetColorName(CellPart part, bool showFocus)
    {
        if (showFocus)
        {
            return part.focused;
        }

        return _isSelected ? part.selected : part.normal;
    }
}
