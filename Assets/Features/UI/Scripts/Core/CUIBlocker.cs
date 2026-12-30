using System.Collections.Generic;
using UnityEngine;

#region 상세 설명
/*
[여러 창이 같은 UI를 막을 때]
캠프 구역 목록은 메뉴 창(CCampMenu)이 열려도, 강화 화면(CCampScreen)이 열려도 막아야 한다.
각 창이 CanvasGroup.interactable을 직접 true/false로 바꾸면,
"강화 화면 위에 메뉴를 열었다 닫는" 순간 메뉴가 막기를 풀어 버려 강화 화면 뒤의 목록이 다시 눌린다.

그래서 막는 쪽 목록(_sources)을 들고, 하나라도 남아 있으면 계속 막는다.
(전투 입력을 막는 CCombatInputHandler.AddInputBlock과 같은 방식)

- 막는 쪽은 서로 다른 타입(CCampMenu, CCampScreen 등)이라 공통 타입이 없어 object로 받는다.
*/
#endregion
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
