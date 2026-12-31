using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 3D 구역(자식 오브젝트 묶음)의 마우스 올림, 클릭을 이벤트로 알리는 용도
/// 사용 방법
///  - 구역 부모에 붙인다. 자식이나 자신에 콜라이더가 있어야 하고, 메인 카메라에 Physics Raycaster가 필요하다.
///  - 구역을 모아 연결하는 쪽(캠프 허브 등)이 OnHoverChanged / OnClicked를 구독해 윤곽선(COutlineView), 메뉴로 넘긴다.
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
