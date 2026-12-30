using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 키보드, 패드의 선택(EventSystem)을 옮길 때 쓰는 도우미
/// 사용 방법
///  - CUISelection.Select(오브젝트)로 고른다. 오브젝트나 EventSystem이 없으면 아무것도 하지 않는다.
///  - 기억해 둔 UI로 되돌리기 전에는 CUISelection.CanSelect(오브젝트)로 지금 고를 수 있는지 확인한다.
/// </summary>
public static class CUISelection
{
    public static void Select(GameObject target)
    {
        if (target != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(target);
        }
    }

    /// <summary>
    /// 화면에 켜져 있고 누를 수 있는 UI인지 확인한다. Selectable이 없는 오브젝트는 켜져 있는지만 본다.
    /// </summary>
    public static bool CanSelect(GameObject target)
    {
        if (target == null || !target.activeInHierarchy)
        {
            return false;
        }

        Selectable selectable = target.GetComponent<Selectable>();
        return selectable == null || CanSelect(selectable);
    }

    /// <summary>
    /// 켜져 있고 누를 수 있는지 확인한다. 부모의 CanvasGroup이 막아 둔 경우도 누를 수 없는 것으로 본다.
    /// </summary>
    public static bool CanSelect(Selectable selectable)
    {
        return selectable != null && selectable.IsActive() && selectable.IsInteractable();
    }
}
