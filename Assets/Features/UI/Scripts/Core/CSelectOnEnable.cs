using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 오브젝트가 켜질 때 키보드·게임패드로 바로 조작할 수 있도록 첫 UI를 선택한다.
/// - _first를 비워 두면 자식 중 처음으로 선택할 수 있는 UI를 고른다.
/// - _restoreOnDisable을 켜면 꺼질 때 열기 전에 선택돼 있던 UI로 되돌린다. (팝업처럼 위에 겹쳐 뜨는 창에 쓴다)
/// </summary>
public class CSelectOnEnable : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private Selectable _first;
    [SerializeField] private bool _restoreOnDisable;
    #endregion

    #region 내부 변수
    private GameObject _previous;
    #endregion

    #region 이벤트 함수
    private void OnEnable()
    {
        if (EventSystem.current == null)
        {
            return;
        }

        _previous = EventSystem.current.currentSelectedGameObject;

        Selectable target = CanSelect(_first) ? _first : FindFirst();

        if (target != null)
        {
            EventSystem.current.SetSelectedGameObject(target.gameObject);
        }
    }

    private void OnDisable()
    {
        if (!_restoreOnDisable || EventSystem.current == null)
        {
            return;
        }

        // 되돌릴 UI가 아직 화면에 있을 때만 (메뉴 전체가 닫히는 중이면 되돌리지 않는다)
        if (_previous != null && _previous.activeInHierarchy)
        {
            EventSystem.current.SetSelectedGameObject(_previous);
        }
    }
    #endregion

    private Selectable FindFirst()
    {
        Selectable[] selectables = GetComponentsInChildren<Selectable>();

        foreach (Selectable selectable in selectables)
        {
            if (CanSelect(selectable))
            {
                return selectable;
            }
        }

        return null;
    }

    private bool CanSelect(Selectable selectable)
    {
        return selectable != null && selectable.IsActive() && selectable.interactable;
    }
}
