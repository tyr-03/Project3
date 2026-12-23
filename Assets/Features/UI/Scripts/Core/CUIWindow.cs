using System;
using UnityEngine;
using UnityEngine.EventSystems;

#region 상세 설명
/*
[창의 공통 부모]
창(팝업, 메뉴, 전체 화면, 펼치는 목록)은 열고 닫을 때 하는 일이 같다.
  열 때 : 열기 전에 선택돼 있던 UI를 기억한다 → 뒤로가기 목록(CBackKeyStack)에 올린다 → 처음 고를 UI를 선택한다
  닫을 때: 뒤로가기 목록에서 내린다 → 기억해 둔 UI로 선택을 되돌린다 (패드 조작이 끊기지 않게)
하나라도 빠뜨리면(예: 되돌리기를 잊음) 패드 조작이 끊기므로 이 순서는 여기서만 맡는다.
"무엇을 켜고 끌지"(창 오브젝트, 배경, 내용 채우기)는 창마다 정한다.

- 상속한 창은 열 때 OpenWindow(처음 고를 UI), 닫을 때 CloseWindow(선택 되돌릴지)를 부른다.
- 이미 열려 있으면 OpenWindow는 아무것도 하지 않고 false를 돌려준다. (닫기도 같음) → 두 번 열기·두 번 닫기 걱정이 없다.
- 선택 되돌리기를 하지 않는 경우
  · 꺼지는 중(OnDisable)일 때: 꺼지는 화면의 UI를 고를 수 없으므로 false로 부른다.
  · 닫은 뒤 다른 곳을 고르는 창(정렬 목록은 펼치기 버튼으로)은 false로 부르고 직접 고른다.
- 기억해 둔 UI가 그사이 꺼졌으면 선택을 비운다. (꺼진 UI가 선택된 채 남으면 패드 입력이 사라짐)
- 뒤로가기(HandleBack)는 창마다 다르다(한 단계씩 돌아가기, 멈춘 상태면 넘기기 등). 그래서 상속한 창이 꼭 만든다(abstract).
*/
#endregion
/// <summary>
/// 열고 닫히는 모든 창의 부모 클래스. 뒤로가기 목록 등록과 선택 기억·되돌리기를 맡는다.
/// 사용 방법
///  - 직접 붙이지 않는다. 창 스크립트가 MonoBehaviour 대신 CUIWindow를 상속한다.
///  - 열 때 OpenWindow(첫 선택), 닫을 때 CloseWindow(true)를 부르고, HandleBack을 override로 만든다.
/// </summary>
public abstract class CUIWindow : MonoBehaviour, IBackHandler
{
    #region 내부 변수
    private bool _isOpen;                   // 뒤로가기 목록에 올라가 있는지 (= 창이 열려 있는지)
    private GameObject _previousSelected;   // 열기 전에 선택돼 있던 UI (닫을 때 되돌림)
    #endregion

    #region 프로퍼티
    public bool IsOpen => _isOpen;
    #endregion

    /// <summary>
    /// 뒤로가기. 처리했으면 true, 지금 처리할 수 없으면 false (아래 창으로 넘어감)
    /// </summary>
    public abstract bool HandleBack();

    /// <summary>
    /// 창이 열렸다고 등록한다. 이전 선택 기억 → 뒤로가기 목록에 올림 → firstSelected 선택
    /// 창 오브젝트를 켜는 일은 부르는 쪽이 한다. (보통 켠 뒤에 부름: 꺼진 UI는 선택할 수 없어서)
    /// </summary>
    /// <param name="firstSelected">처음 고를 UI. null이면 고르지 않는다 (CSelectOnEnable이 고르는 창 등)</param>
    /// <returns>새로 열렸으면 true, 이미 열려 있었으면 false</returns>
    protected bool OpenWindow(GameObject firstSelected)
    {
        if (_isOpen)
        {
            return false;
        }

        _isOpen = true;

        if (EventSystem.current != null)
        {
            _previousSelected = EventSystem.current.currentSelectedGameObject;
        }

        CBackKeyStack.Push(this);
        SelectNow(firstSelected);
        return true;
    }

    /// <summary>
    /// 창이 닫혔다고 등록한다. 뒤로가기 목록에서 내림 → (restoreSelection이면) 이전 선택으로 되돌림
    /// 창 오브젝트를 끄는 일은 부르는 쪽이 한다.
    /// </summary>
    /// <param name="restoreSelection">이전 선택으로 되돌릴지 (꺼지는 중이거나 직접 고를 거면 false)</param>
    /// <returns>닫혔으면 true, 이미 닫혀 있었으면 false</returns>
    protected bool CloseWindow(bool restoreSelection)
    {
        if (!_isOpen)
        {
            return false;
        }

        _isOpen = false;
        CBackKeyStack.Remove(this);

        if (restoreSelection && EventSystem.current != null)
        {
            bool canRestore = _previousSelected != null && _previousSelected.activeInHierarchy;
            EventSystem.current.SetSelectedGameObject(canRestore ? _previousSelected : null);
        }

        _previousSelected = null;
        return true;
    }

    /// <summary>
    /// 뒤로가기로 창 하나를 그대로 닫기만 하는 창이 HandleBack에서 쓴다.
    /// </summary>
    /// <param name="close">창을 닫는 함수 (보통 Close)</param>
    /// <returns>열려 있어 닫았으면 true, 닫혀 있었으면 false</returns>
    protected bool CloseOnBack(Action close)
    {
        if (!_isOpen)
        {
            return false;
        }

        close();
        return true;
    }

    /// <summary>
    /// 지금 바로 그 UI를 선택한다. null이거나 꺼져 있으면 아무것도 하지 않는다.
    /// </summary>
    protected static void SelectNow(GameObject target)
    {
        if (target != null && target.activeInHierarchy && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(target);
        }
    }
}
