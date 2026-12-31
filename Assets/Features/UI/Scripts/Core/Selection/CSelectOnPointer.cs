using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 마우스를 올리면 이 버튼을 선택한다. 마우스와 키보드, 패드 선택 표시가 두 군데로 갈리지 않게 한다.
/// 사용 방법
///  - Selectable(Button 등)이 있는 오브젝트에 붙인다.
/// </summary>
[RequireComponent(typeof(Selectable))]
public class CSelectOnPointer : MonoBehaviour, IPointerEnterHandler
{
    #region 내부 변수
    private Selectable _selectable;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        _selectable = GetComponent<Selectable>();
    }
    #endregion

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (EventSystem.current == null || !_selectable.IsInteractable())
        {
            return;
        }

        if (EventSystem.current.currentSelectedGameObject != gameObject)
        {
            EventSystem.current.SetSelectedGameObject(gameObject);
        }
    }
}
