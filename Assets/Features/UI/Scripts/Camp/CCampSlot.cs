using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[목록 한 줄 = 3D 구역 하나]
캠프 화면 왼쪽 구역 목록(CSideMenu)의 한 줄은 맵의 구역 하나(CHoverZone)와 짝을 이룬다.
3D 구역은 마우스로만 고를 수 있으므로, 키보드와 패드는 이 목록을 방향키로 옮겨 다니며 같은 구역을 고른다.

- 선택(패드), 마우스 올림을 OnHighlightChanged로 알린다. 윤곽선을 띄우는 일은 CCampHub가 한다.
- 잠긴 구역의 줄도 목록에 보이며, 자물쇠를 띄우고 누를 수 없게 한다.
  _hideWhenLocked를 켜면 잠긴 줄을 목록에서 뺀다(오브젝트를 끔). 목록은 VerticalLayoutGroup이라 꺼진 줄의 자리는 자동으로 메워진다.
- 줄의 색(보통, 강조, 잠김)은 _stateView(CUIRowStateView)가 칠한다.
- 잠김 여부는 짝인 구역의 IsInteractable을 그대로 따른다. 허브가 _unlockFeatureId로 해금 정보를 읽어 구역에 적용한다.
  (해금 판단은 스테이지 진행 매니저 몫이고, 이 줄은 어떤 해금 id를 볼지만 가진다)
*/
#endregion
/// <summary>
/// 캠프 구역 목록의 한 줄. 짝인 3D 구역과 같은 일을 하도록 선택, 클릭을 알리고, 잠긴 구역이면 자물쇠를 띄우고 누를 수 없게 한다.
/// 사용 방법
///  - 구역 줄 버튼에 붙이고 _zone에 짝인 구역(CHoverZone), 강조 표시 오브젝트를 연결한다. 열 화면이 있으면 _screen에 연결한다.
///  - 처음부터 열린 구역은 _unlockFeatureId를 비워 둔다. 해금이 필요한 구역은 스테이지 데이터의 해금 id를 적는다.
///  - CCampHub가 OnHighlightChanged / OnClicked를 구독하고, SetHighlighted / RefreshLock을 부른다.
/// </summary>
[RequireComponent(typeof(Button))]
public class CCampSlot : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerExitHandler
{
    #region 인스펙터
    [SerializeField] private CHoverZone _zone;
    [Tooltip("이 구역을 열 때 띄울 화면 (강화 화면 등). 비어 있으면 허브의 OnSlotOpened 알림만 간다")]
    [SerializeField] private CCampScreen _screen;
    [Tooltip("강조된 동안 대화 동작을 할 구역 NPC. NPC가 없는 구역은 비워 둔다")]
    [SerializeField] private CCampNpc _npc;
    [Tooltip("이 구역을 여는 해금 id (스테이지 데이터의 UnlockFeatureId). 비우면 처음부터 열림")]
    [SerializeField] private string _unlockFeatureId;
    [Tooltip("구역 이름 글자 (다른 화면의 구역 이동 버튼에도 같은 이름을 쓴다)")]
    [SerializeField] private TMP_Text _nameLabel;
    [Tooltip("짝인 구역에 마우스를 올렸을 때 켜는 오브젝트 (테두리 등)")]
    [SerializeField] private GameObject _highlightMark;
    [Tooltip("줄의 상태별 색을 칠하는 부품. 없으면 _highlightMark만 켜고 끈다")]
    [SerializeField] private CUIRowStateView _stateView;
    [Tooltip("켜면 잠긴 구역의 줄을 목록에서 뺀다. 끄면 자물쇠를 띄우고 누를 수 없게만 한다")]
    [SerializeField] private bool _hideWhenLocked;
    #endregion

    #region 내부 변수
    private Button _button;
    private bool _isSelected;       // 패드, 키보드로 선택돼 있는지
    private bool _isPointerOver;    // 마우스가 올라가 있는지
    #endregion

    #region 프로퍼티
    public CHoverZone Zone => _zone;
    public CCampScreen Screen => _screen;
    public string UnlockFeatureId => _unlockFeatureId;
    public string ZoneName => _nameLabel != null ? _nameLabel.text : name;
    public bool IsLocked => _zone == null || !_zone.IsInteractable;
    public bool IsSelected => _isSelected;
    // 선택돼 있거나 마우스가 올라가 있으면 강조 대상
    public bool IsHighlighted => _isSelected || _isPointerOver;
    #endregion

    #region 이벤트
    // 선택, 마우스 올림이 바뀔 때 (줄, 지금 강조 대상인지)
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

        _button.onClick.AddListener(OnClickSlot);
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
        bool isLocked = IsLocked;

        if (_hideWhenLocked)
        {
            gameObject.SetActive(!isLocked);
            return;
        }

        // 잠긴 줄은 보이되 누를 수 없음 (방향키 이동도 Selectable이 건너뜀)
        gameObject.SetActive(true);

        if (_button == null)
        {
            _button = GetComponent<Button>();
        }

        _button.interactable = !isLocked;

        if (_stateView != null)
        {
            _stateView.SetLocked(isLocked);
        }
    }

    /// <summary>
    /// 강조 표시와 구역 NPC의 대화 동작을 켜고 끈다. (3D 구역에 마우스를 올렸을 때 짝인 줄도 같이 보이도록)
    /// </summary>
    public void SetHighlighted(bool isHighlighted)
    {
        if (_highlightMark != null)
        {
            _highlightMark.SetActive(isHighlighted);
        }

        if (_stateView != null)
        {
            _stateView.SetHighlighted(isHighlighted);
        }

        if (_npc != null)
        {
            _npc.SetTalking(isHighlighted && !IsLocked);
        }
    }

    // 패드, 키보드로 이 줄이 선택됨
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
        // 잠긴 줄은 마우스를 올려도 강조하지 않음 (다른 줄의 강조를 빼앗지 않게)
        if (IsLocked)
        {
            return;
        }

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

    private void OnClickSlot()
    {
        OnClicked?.Invoke(this);
    }
}
