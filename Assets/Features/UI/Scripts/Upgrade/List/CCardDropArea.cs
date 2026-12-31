using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 목록 카드를 끌어다 놓을 수 있는 자리 (알파 장비 화면의 큰 총)
/// 사용 방법
///  - 마우스를 받는 그림(Raycast Target)에 붙이고 이벤트를 구독한다. 놓은 뒤에는 OnCardLeft 없이 OnCardDropped만 온다.
/// </summary>
public class CCardDropArea : MonoBehaviour, IDropHandler, IPointerEnterHandler, IPointerExitHandler
{
    #region 내부 변수
    private bool _isCardOver;
    #endregion

    #region 이벤트
    // 끌던 카드가 올라왔을 때 / 벗어났을 때 / 놓였을 때 (카드 id)
    public event Action<string> OnCardEntered;
    public event Action OnCardLeft;
    public event Action<string> OnCardDropped;
    #endregion

    public void OnPointerEnter(PointerEventData eventData)
    {
        CUpgradeCard card = GetDraggedCard(eventData);

        if (card != null)
        {
            _isCardOver = true;
            OnCardEntered?.Invoke(card.Id);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (_isCardOver)
        {
            _isCardOver = false;
            OnCardLeft?.Invoke();
        }
    }

    public void OnDrop(PointerEventData eventData)
    {
        CUpgradeCard card = GetDraggedCard(eventData);

        if (card != null)
        {
            _isCardOver = false;
            OnCardDropped?.Invoke(card.Id);
        }
    }

    // 끌기를 받은 카드만 pointerDrag에 들어 있다 (목록을 끌어 스크롤할 때는 스크롤이 들어 있음)
    private static CUpgradeCard GetDraggedCard(PointerEventData eventData)
    {
        return eventData.dragging && eventData.pointerDrag != null ? eventData.pointerDrag.GetComponent<CUpgradeCard>() : null;
    }
}
