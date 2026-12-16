using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

#region 상세 설명
/*
[목록 한 줄 = 3D 구역 하나]
캠프 화면 왼쪽 구역 목록(CSideMenu)의 한 줄은 맵의 구역 하나(CHoverZone)와 짝을 이룬다.
3D 구역은 마우스로만 고를 수 있으므로, 키보드·패드는 이 목록을 방향키로 옮겨 다니며 같은 구역을 고른다.

- 선택(패드)·마우스 올림을 OnHighlightChanged로 알린다. 윤곽선을 띄우는 일은 CCampHub가 한다.
- 잠긴 구역의 줄은 목록에서 빠진다(오브젝트를 끔). 해금되면 다시 켜져 목록에 추가된다.
  목록은 VerticalLayoutGroup이라 꺼진 줄의 자리는 자동으로 메워진다.
- 잠김 여부는 짝인 구역의 IsInteractable을 그대로 따른다. (해금 판단은 UI 몫이 아님, 값만 표시)
*/
#endregion
/// <summary>
/// 캠프 구역 목록의 한 줄. 짝인 3D 구역과 같은 일을 하도록 선택·클릭을 알리고, 잠긴 구역이면 목록에서 빠진다.
/// 사용 방법
///  - 구역 줄 버튼에 붙이고 _zone에 짝인 구역(CHoverZone), 강조 표시 오브젝트를 연결한다. 열 화면이 있으면 _screen에 연결한다.
///  - CCampHub가 OnHighlightChanged / OnClicked를 구독하고, SetHighlighted / RefreshLock을 부른다.
/// </summary>
[RequireComponent(typeof(Button))]
public class CCampSlot : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler
{
    #region 인스펙터
    [SerializeField] private CHoverZone _zone;
    [Tooltip("이 구역을 열 때 띄울 화면 (강화 화면 등). 비어 있으면 허브의 OnSlotOpened 알림만 간다")]
    [SerializeField] private CCampScreen _screen;
    [Tooltip("화면의 몇 번째 파트로 열지 (강화·편성 화면: 0 편성, 1 강화). 파트가 없는 화면은 0")]
    [SerializeField] private int _screenPage;
    [Tooltip("짝인 구역에 마우스를 올렸을 때 켜는 오브젝트 (테두리 등)")]
    [SerializeField] private GameObject _highlightMark;
    #endregion

    #region 내부 변수
    private Button _button;
    private bool _isSelected;       // 패드·키보드로 선택돼 있는지
    private bool _isPointerOver;    // 마우스가 올라가 있는지
    #endregion

    #region 프로퍼티
    public CHoverZone Zone => _zone;
    public CCampScreen Screen => _screen;
    public int ScreenPage => _screenPage;
    public bool IsLocked => _zone == null || !_zone.IsInteractable;
    public bool IsSelected => _isSelected;
    // 선택돼 있거나 마우스가 올라가 있으면 강조 대상
    public bool IsHighlighted => _isSelected || _isPointerOver;
    #endregion

    #region 이벤트
    // 선택·마우스 올림이 바뀔 때 (줄, 지금 강조 대상인지)
    public event Action<CCampSlot, bool> OnHighlightChanged;
    // 눌렸을 때
    public event Action<CCampSlot> OnClicked;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        _button = GetComponent<Button>();

        #region NullCheck
        if (_zone == null)
        {
            Debug.LogError("[CampSlot] 짝인 구역(_zone)이 연결되지 않았습니다.", this);
        }
        #endregion

        _button.onClick.AddListener(OnButtonClicked);
        SetHighlighted(false);
    }

    private void OnDisable()
    {
        // 꺼질 때(목록에서 빠질 때) 강조 상태가 남지 않게 알림
        bool wasHighlighted = IsHighlighted;
        _isSelected = false;
        _isPointerOver = false;

        if (wasHighlighted)
        {
            NotifyHighlight();
        }
    }
    #endregion

    /// <summary>
    /// 짝인 구역의 잠김 상태를 다시 읽어, 잠겼으면 목록에서 빼고 열렸으면 넣는다. (구역의 잠김을 바꾼 뒤 부름)
    /// </summary>
    public void RefreshLock()
    {
        gameObject.SetActive(!IsLocked);
    }

    /// <summary>
    /// 강조 표시를 켜고 끈다. (3D 구역에 마우스를 올렸을 때 짝인 줄도 같이 보이도록)
    /// </summary>
    public void SetHighlighted(bool isHighlighted)
    {
        if (_highlightMark != null)
        {
            _highlightMark.SetActive(isHighlighted);
        }
    }

    // 패드·키보드로 이 줄이 선택됨
    public void OnSelect(BaseEventData eventData)
    {
        _isSelected = true;
        NotifyHighlight();
    }

    public void OnDeselect(BaseEventData eventData)
    {
        _isSelected = false;
        NotifyHighlight();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _isPointerOver = true;
        NotifyHighlight();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _isPointerOver = false;
        NotifyHighlight();
    }

    // 선택이 풀려도 마우스가 올라가 있으면 계속 강조 (반대도 같음)
    private void NotifyHighlight()
    {
        OnHighlightChanged?.Invoke(this, IsHighlighted);
    }

    private void OnButtonClicked()
    {
        OnClicked?.Invoke(this);
    }
}
