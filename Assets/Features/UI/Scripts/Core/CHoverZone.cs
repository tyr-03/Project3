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
- 잠긴 구역은 마우스를 올려도 알리지 않고 클릭도 막는다. 잠긴 동안 끌 오브젝트(NPC 등)는 _hideWhenLocked에 넣는다.
- 마우스가 올라가 있는 동안 해금되면 그때 올림을 알린다. (마우스가 안에 있는지는 따로 기억함)
TODO: [캠프 씬] 구역별 빈 부모와 마우스 판정용 콜라이더
      예: Zone_Elevator(빈 부모 + BoxCollider) 아래에 엘리베이터 관련 오브젝트 묶기
      연결: 구역 부모에 CHoverZone 추가, 캠프 씬 메인 카메라에 Physics Raycaster 추가
*/
#endregion
/// <summary>
/// 3D 구역(자식 오브젝트 묶음)의 마우스 올림·클릭을 이벤트로 알리는 용도
/// 사용 방법
///  - 구역 부모에 붙인다. 자식이나 자신에 콜라이더가 있어야 하고, 메인 카메라에 Physics Raycaster가 필요하다.
///  - 구역을 모아 연결하는 쪽(캠프 허브 등)이 OnHoverChanged / OnClicked를 구독해 윤곽선(COutlineView)·메뉴로 넘긴다.
///  - 잠김은 SetInteractable로 바꾼다. 잠긴 동안 끌 오브젝트(NPC 등)는 _hideWhenLocked에 연결한다.
/// </summary>
public class CHoverZone : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    #region 인스펙터
    [Header("이 구역을 누를 수 있는지 (해금 정보가 있으면 허브가 덮어씀)")]
    [SerializeField] private bool _isInteractable = true;
    [Tooltip("잠긴 동안 끌 오브젝트 (NPC 등)")]
    [SerializeField] private GameObject[] _hideWhenLocked;
    #endregion

    #region 내부 변수
    private bool _isPointerInside;      // 잠김과 상관없이 마우스가 구역 안에 있는지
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
    private void Awake()
    {
        SetHiddenObjects();
    }

    // 꺼질 때 올림 상태가 남지 않게
    private void OnDisable()
    {
        _isPointerInside = false;
        SetHovered(false);
    }
    #endregion

    /// <summary>
    /// 누를 수 있는지 바꾼다. 잠기면 _hideWhenLocked를 끄고 마우스 올림을 풀며, 열리면 다시 켠다.
    /// </summary>
    /// <param name="isInteractable">누를 수 있으면 true</param>
    public void SetInteractable(bool isInteractable)
    {
        _isInteractable = isInteractable;
        SetHiddenObjects();
        RefreshHover();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        _isPointerInside = true;
        RefreshHover();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        _isPointerInside = false;
        RefreshHover();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!_isInteractable || eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        OnClicked?.Invoke(this);
    }

    // 열린 구역에 마우스가 있을 때만 올림으로 봄
    private void RefreshHover()
    {
        SetHovered(_isPointerInside && _isInteractable);
    }

    private void SetHiddenObjects()
    {
        if (_hideWhenLocked == null)
        {
            return;
        }

        for (int i = 0; i < _hideWhenLocked.Length; i++)
        {
            if (_hideWhenLocked[i] != null)
            {
                _hideWhenLocked[i].SetActive(_isInteractable);
            }
        }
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
