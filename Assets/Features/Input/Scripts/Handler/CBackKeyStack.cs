using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 열린 창 목록. 뒤로가기 입력을 맨 위 창부터 넘기는 용도
/// 사용 방법
///  - 창(IBackHandler)이 열릴 때 CBackKeyStack.Push(this), 닫힐 때 Remove(this)를 부른다.
///  - 뒤로가기 입력은 CMenuInputHandler가 SendBack()으로 넘긴다.
/// </summary>
public static class CBackKeyStack
{
    #region 내부 변수
    // 열린 순서대로, 마지막이 맨 위 창
    private static readonly List<IBackHandler> _handlers = new List<IBackHandler>();
    #endregion

    #region 프로퍼티
    // 열려 있는 창 수
    public static int Count => _handlers.Count;
    // 맨 위 창. 열린 창이 없으면 null
    public static IBackHandler Top => _handlers.Count > 0 ? _handlers[_handlers.Count - 1] : null;
    #endregion

    // 게임 시작 때 목록 비우기
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Init()
    {
        _handlers.Clear();
    }

    /// <summary>
    /// 창을 맨 위에 올린다. 이미 있으면 맨 위로 옮긴다.
    /// </summary>
    /// <param name="handler">열린 창 (보통 this)</param>
    public static void Push(IBackHandler handler)
    {
        if (handler == null)
        {
            return;
        }

        _handlers.Remove(handler);
        _handlers.Add(handler);
    }

    /// <summary>
    /// 창을 목록에서 뺀다. 목록에 없으면 아무것도 하지 않는다.
    /// </summary>
    /// <param name="handler">닫힌 창 (보통 this)</param>
    public static void Remove(IBackHandler handler)
    {
        _handlers.Remove(handler);
    }

    /// <summary>
    /// 이 창이 맨 위 창인지 확인한다. 열린 창이 하나도 없으면 false
    /// (다른 창이 위에 떠 있는 동안 키 입력을 무시할 때 쓴다)
    /// </summary>
    /// <param name="handler">확인할 창 (보통 this)</param>
    public static bool IsTop(IBackHandler handler)
    {
        return _handlers.Count > 0 && _handlers[_handlers.Count - 1] == handler;
    }

    /// <summary>
    /// 뒤로가기를 맨 위 창부터 넘긴다. 처리한 창이 있으면 true
    /// </summary>
    public static bool SendBack()
    {
        for (int i = _handlers.Count - 1; i >= 0; i--)
        {
            // 처리한 창이 있으면 그 아래 창에는 넘기지 않음
            if (_handlers[i].HandleBack())
            {
                return true;
            }
        }

        return false;
    }
}
