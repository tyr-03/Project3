using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// ScrollRect를 사람이 직접 움직였을 때(휠, 끌기)만 알린다. 코드나 레이아웃 변화로 움직인 것은 알리지 않는다.
/// 사용 방법
///  - ScrollRect와 같은 오브젝트에 붙이고 OnUserScrolled를 구독한다. (크레딧 자동 롤링 멈춤)
/// </summary>
public class CUserScrollNotifier : MonoBehaviour, IScrollHandler, IBeginDragHandler
{
    #region 이벤트
    public event Action OnUserScrolled;
    #endregion

    public void OnScroll(PointerEventData eventData)
    {
        OnUserScrolled?.Invoke();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        OnUserScrolled?.Invoke();
    }
}
