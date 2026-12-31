using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 막는 쪽이 하나라도 있으면 CanvasGroup을 막아 두는 부품 (메뉴, 화면이 겹쳐 열려도 안전하게)
/// 사용 방법
///  - 막을 UI 루트(CanvasGroup이 있는 곳)에 붙인다.
///  - 막을 때 AddBlock(this), 풀 때 RemoveBlock(this). 같은 쪽이 여러 번 Add해도 한 번으로 친다.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class CUIBlocker : MonoBehaviour
{
    #region 내부 변수
    private CanvasGroup _group;
    private readonly List<object> _sources = new List<object>();   // 지금 막고 있는 쪽들
    #endregion

    #region 프로퍼티
    public bool IsBlocked => _sources.Count > 0;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        _group = GetComponent<CanvasGroup>();
    }
    #endregion

    /// <summary>
    /// 막는 쪽을 추가한다.
    /// </summary>
    /// <param name="source">막는 쪽 (보통 this)</param>
    public void AddBlock(object source)
    {
        if (!_sources.Contains(source))
        {
            _sources.Add(source);
        }

        Apply();
    }

    /// <summary>
    /// 막는 쪽을 뺀다. 남은 쪽이 없으면 다시 누를 수 있다.
    /// </summary>
    /// <param name="source">AddBlock 때 넘긴 것</param>
    public void RemoveBlock(object source)
    {
        _sources.Remove(source);
        Apply();
    }

    private void Apply()
    {
        // Awake 전에 불려도 되도록
        if (_group == null)
        {
            _group = GetComponent<CanvasGroup>();
        }

        _group.interactable = !IsBlocked;
    }
}
