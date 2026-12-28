using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

#region 상세 설명
/*
[카드는 그리기만 한다]
카드는 받은 CUpgradeEntry를 그리고(CItemCardView), 커서가 오거나 눌리면 id만 알린다. 무엇을 할지는 화면(파트)이 정한다.
화면은 목록이 바뀔 때마다 카드를 새로 만들지 않고, 있는 카드를 Setup으로 다시 채운다. (패드 선택이 끊기지 않게)

[입력별로 하는 일]
- 커서가 옴 (마우스 올림, 방향 입력): onFocused. 고른 카드는 바뀌지 않는다.
- 누름 (클릭, 확인 입력): onClicked. 한 번만 누르면 된다.
- 끌어다 놓기: 놓은 곳(IDropHandler)이 카드의 Id를 읽어 처리한다. 끄는 동안은 카드 사본이 마우스를 따라온다.
  목록 부품이 허락할 때만(CanDrag) 된다.
- Button 부품은 방향 이동용으로만 쓰고 onClick은 쓰지 않는다. (끌기와 클릭을 나눠 받기 위해 직접 받음)
*/
#endregion
/// <summary>
/// 오른쪽 보유 목록의 카드 한 칸
/// 사용 방법
///  - UIItemCard 프리팹에 있다. 목록 부품(CUpgradeListPanel)이 Setup으로 채운다.
///  - 끌어다 놓을 곳은 IDropHandler를 붙이고 eventData.pointerDrag에서 CUpgradeCard를 찾아 Id를 읽는다.
/// </summary>
[RequireComponent(typeof(Button), typeof(CItemCardView))]
public class CUpgradeCard : MonoBehaviour, ISelectHandler, ISubmitHandler, IPointerClickHandler,
    IBeginDragHandler, IDragHandler, IEndDragHandler
{
    #region 인스펙터
    [Header("끄는 동안 따라오는 사본")]
    [SerializeField, Range(0f, 1f)] private float _dragGhostAlpha = 1f;
    [Tooltip("놓을 슬롯이 가려지지 않게 작게")]
    [SerializeField, Range(0f, 1f)] private float _dragGhostScale = 0.6f;
    #endregion

    #region 내부 변수
    private CItemCardView _view;
    private CUpgradeEntry _entry;
    private bool _isSelected;
    private bool _isListDimmed;             // 목록 전체가 어두운지
    private Action<string> _onClicked;
    private Action<string> _onFocused;
    private GameObject _dragGhost;          // 끄는 동안 마우스를 따라오는 카드 사본
    #endregion

    #region 이벤트
    // 끌기를 시작했을 때 / 끝났을 때 (놓은 곳의 처리가 끝난 뒤)
    public event Action<string> OnDragStarted;
    public event Action OnDragEnded;
    #endregion

    #region 프로퍼티
    public string Id => _entry != null ? _entry.id : null;
    // 끌기를 허락할지 (목록 부품이 정함)
    public bool CanDrag { get; set; }

    // 카드를 만든 바로 그 프레임에 값을 채울 수 있어 처음 쓸 때 찾음
    private CItemCardView View
    {
        get
        {
            if (_view == null)
            {
                _view = GetComponent<CItemCardView>();
            }

            return _view;
        }
    }
    #endregion

    #region 이벤트 함수
    private void OnDisable()
    {
        // 끌던 중에 꺼지면 사본을 지움
        CDragGhost.Destroy(ref _dragGhost);
    }
    #endregion

    /// <summary>
    /// 카드를 채운다.
    /// </summary>
    /// <param name="entry">그릴 값</param>
    /// <param name="showStar">성급을 보일지</param>
    /// <param name="onClicked">눌렀을 때. id를 넘김</param>
    /// <param name="onFocused">커서가 왔을 때. id를 넘김. 필요 없으면 null</param>
    public void Setup(CUpgradeEntry entry, bool showStar, Action<string> onClicked, Action<string> onFocused)
    {
        _entry = entry;
        _onClicked = onClicked;
        _onFocused = onFocused;
        View.Draw(entry, showStar);
        View.Cell.SetBlocked(entry.isBlocked);
        RefreshDim();
    }

    /// <summary>
    /// 고른 카드로 표시할지 정한다.
    /// </summary>
    public void SetSelected(bool isSelected)
    {
        _isSelected = isSelected;
        View.Cell.SetSelected(isSelected);
        RefreshDim();
    }

    /// <summary>
    /// 목록을 쓰지 않는 동안 어둡게 할지 정한다. 고른 카드는 밝게 남는다.
    /// </summary>
    public void SetListDimmed(bool isDimmed)
    {
        _isListDimmed = isDimmed;
        RefreshDim();
    }

    private void RefreshDim()
    {
        bool isDimmed = _entry != null && (_entry.isDimmed || _entry.isBlocked);
        View.Cell.SetDimmed(isDimmed || (_isListDimmed && !_isSelected));
    }

    public void OnSelect(BaseEventData eventData)
    {
        _onFocused?.Invoke(Id);
    }

    // 확인 입력
    public void OnSubmit(BaseEventData eventData)
    {
        Click();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && !eventData.dragging)
        {
            Click();
        }
    }

    private void Click()
    {
        if (!_entry.isBlocked)
        {
            _onClicked?.Invoke(Id);
        }
    }

    #region 끌어다 놓기
    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!CanDrag || _entry.isBlocked || eventData.button != PointerEventData.InputButton.Left)
        {
            // 끌기를 받지 않으면 부모(스크롤 목록)가 끌기를 이어받게 넘김 (목록을 끌어 스크롤)
            eventData.pointerDrag = ExecuteEvents.ExecuteHierarchy(transform.parent.gameObject, eventData, ExecuteEvents.beginDragHandler);
            return;
        }

        CDragGhost.Destroy(ref _dragGhost);
        _dragGhost = CDragGhost.Create(this, _dragGhostScale, _dragGhostAlpha);
        CDragGhost.Move(_dragGhost, eventData);
        OnDragStarted?.Invoke(Id);
    }

    public void OnDrag(PointerEventData eventData)
    {
        CDragGhost.Move(_dragGhost, eventData);
    }

    // 놓은 곳의 처리(IDropHandler)가 이보다 먼저 불린다
    public void OnEndDrag(PointerEventData eventData)
    {
        CDragGhost.Destroy(ref _dragGhost);
        OnDragEnded?.Invoke();
    }
    #endregion
}
