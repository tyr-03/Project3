using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 열고 닫히는 모든 창의 부모 클래스. 뒤로가기 목록 등록과 선택 기억, 되돌리기를 맡는다.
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
            EventSystem.current.SetSelectedGameObject(CUISelection.CanSelect(_previousSelected) ? _previousSelected : null);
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
        if (target != null && target.activeInHierarchy)
        {
            CUISelection.Select(target);
        }
    }
}
