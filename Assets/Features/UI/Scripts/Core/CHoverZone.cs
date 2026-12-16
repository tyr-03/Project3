using System;
using UnityEngine;
using UnityEngine.EventSystems;

#region 상세 설명
/*
메인 카메라에 Physics Raycaster가 있으면 EventSystem이 3D 콜라이더에도 마우스 이벤트를 보낸다.
UI가 위에 있으면 UI가 먼저 받으므로 3D까지 내려오지 않는다.

- 이벤트는 맞은 콜라이더에서 부모 방향으로 올라가며 핸들러를 찾는다. → 구역 부모에만 이 부품을 두면 자식 전체가 한 묶음이 된다.
- 같은 구역 자식끼리 마우스가 옮겨 다니면 공통 부모에는 나감/들어옴이 다시 오지 않는다. (깜빡임 없음)
- 무엇을 할지(윤곽선, 메뉴 열기)는 이 부품이 정하지 않고 이벤트만 알린다.
- 잠긴 구역도 마우스 올림은 알린다. (잠김 안내·자물쇠 표시용) 받는 쪽이 IsInteractable을 보고 표시를 정하고, 클릭만 막는다.
TODO: [캠프 씬] 구역별 빈 부모와 마우스 판정용 콜라이더
      예: Zone_Elevator(빈 부모 + BoxCollider) 아래에 엘리베이터 관련 오브젝트 묶기
      연결: 구역 부모에 CHoverZone 추가, 캠프 씬 메인 카메라에 Physics Raycaster 추가
*/
#endregion
/// <summary>
/// 3D 구역(자식 오브젝트 묶음)의 마우스 올림·클릭을 이벤트로 알리는 용도
/// 사용 방법
///  - 구역 부모에 붙인다. 자식이나 자신에 콜라이더가 있어야 하고, 메인 카메라에 Physics Raycaster가 필요하다.
///  - 구역을 모아 연결하는 쪽(캠프 허브 등)이 OnHoverChanged / OnClicked를 구독해 윤곽선(COutlineView)·메뉴로 넘긴다. 잠김 여부는 IsInteractable
/// </summary>
public class CHoverZone : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    #region 인스펙터
    [Header("이 구역을 누를 수 있는지 (잠금 표시는 UI 쪽)")]
    [SerializeField] private bool _isInteractable = true;
    #endregion

    #region 프로퍼티
    public bool IsHovered { get; private set; }
    public bool IsInteractable => _isInteractable;
    #endregion

    #region 이벤트
    public event Action<CHoverZone, bool> OnHoverChanged;
    public event Action<CHoverZone> OnClicked;
    #endregion

    #region 이벤트 함수
    // 꺼질 때 올림 상태가 남지 않게
    private void OnDisable()
    {
        SetHovered(false);
    }
    #endregion

    /// <summary>
    /// 누를 수 있는지 바꾼다. 마우스가 올라가 있으면 표시를 다시 정하도록 한 번 더 알린다.
    /// </summary>
    /// <param name="isInteractable">누를 수 있으면 true</param>
    public void SetInteractable(bool isInteractable)
    {
        _isInteractable = isInteractable;

        if (IsHovered)
        {
            OnHoverChanged?.Invoke(this, true);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        SetHovered(true);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        SetHovered(false);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!_isInteractable || eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        OnClicked?.Invoke(this);
    }

    private void SetHovered(bool isHovered)
    {
        if (IsHovered == isHovered)
        {
            return;
        }

        IsHovered = isHovered;
        OnHoverChanged?.Invoke(this, isHovered);
    }
}
