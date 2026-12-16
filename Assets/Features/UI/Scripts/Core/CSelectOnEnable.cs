using UnityEngine;
using System.Collections;
using UnityEngine.EventSystems;
using UnityEngine.UI;

#region 상세 설명
/*
[왜 선택이 필요한가]
마우스는 가리키는 곳을 누르면 되지만, 키보드·패드는 "지금 선택된 UI"가 있어야 방향키로 옮겨 다닐 수 있다.
선택이 하나도 없으면 패드로는 메뉴를 전혀 조작할 수 없으므로, 창이 열릴 때 하나를 골라 둔다.

- 같은 프레임에 켜진 자식 UI가 준비되도록 한 프레임 기다린 뒤 선택한다.

[한 프레임 대기를 코루틴으로 두는 이유]
프로젝트 기본은 UniTask지만, 여기는 코루틴이 더 단순하고 문제가 없다.
- 창이 꺼지면 코루틴이 저절로 멈춘다. → 닫힌 창에서 뒤늦게 선택하는 일이 없다.
  UniTask로 같은 동작을 하려면 꺼질 때 취소할 CancellationTokenSource를 따로 만들고 정리해야 한다.
- yield return null은 게임 시간(Time.timeScale = 0 일시정지)과 상관없이 다음 프레임에 이어진다.
- 대기가 한 프레임뿐이라 예외 처리·여러 단계 연결이 필요 없다.
대기가 길어지거나 여러 단계를 이어야 하면 UniTask로 바꾼다.
*/
#endregion
/// <summary>
/// 오브젝트가 켜질 때 키보드·게임패드로 바로 조작할 수 있도록 첫 UI를 선택한다.
/// 사용 방법
///  - 창(패널) 루트에 붙인다. _first에 처음 고를 UI를 넣고, 비우면 자식 중 처음으로 선택할 수 있는 UI를 고른다.
///  - 위에 겹쳐 뜨는 창이면 _restoreOnDisable을 켠다. 닫힐 때 열기 전 선택으로 되돌린다.
/// </summary>
public class CSelectOnEnable : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private Selectable _first;
    [SerializeField] private bool _restoreOnDisable;
    #endregion

    #region 내부 변수
    private GameObject _previous;   // 켜지기 직전에 선택돼 있던 UI
    #endregion

    #region 이벤트 함수
    private void OnEnable()
    {
        if (EventSystem.current == null)
        {
            return;
        }

        // 되돌릴 대상은 켜지는 순간의 선택
        _previous = EventSystem.current.currentSelectedGameObject;

        StartCoroutine(SelectNextFrame());
    }

    private void OnDisable()
    {
        // 코루틴은 오브젝트가 꺼지면 자동으로 멈춤
        if (!_restoreOnDisable || EventSystem.current == null)
        {
            return;
        }

        // 되돌릴 UI가 아직 보일 때만 (메뉴 전체가 닫히는 중이면 안 함)
        if (_previous != null && _previous.activeInHierarchy)
        {
            EventSystem.current.SetSelectedGameObject(_previous);
        }
    }
    #endregion

    /// <summary>
    /// 한 프레임 기다린 뒤 첫 UI를 선택한다.
    /// </summary>
    private IEnumerator SelectNextFrame()
    {
        // 같은 프레임에 켜진 자식 버튼들의 OnEnable이 끝나도록 한 프레임 대기
        yield return null;

        // 기다리는 사이 EventSystem이 사라졌을 수 있어 다시 확인
        if (EventSystem.current == null)
        {
            yield break;
        }

        // 인스펙터의 첫 UI를 쓸 수 있으면 그것, 아니면 자식 중에서
        Selectable target = CanSelect(_first) ? _first : FindFirst();

        if (target != null)
        {
            EventSystem.current.SetSelectedGameObject(target.gameObject);
        }
    }

    /// <summary>
    /// 자식 중에서 지금 선택할 수 있는 첫 번째 UI를 찾는다. 없으면 null.
    /// </summary>
    private Selectable FindFirst()
    {
        // Hierarchy 위에서 아래 순서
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

    /// <summary>
    /// 선택할 수 있는 상태인지 확인한다. (존재, 켜짐, 눌릴 수 있음)
    /// </summary>
    private bool CanSelect(Selectable selectable)
    {
        return selectable != null && selectable.IsActive() && selectable.interactable;
    }
}
