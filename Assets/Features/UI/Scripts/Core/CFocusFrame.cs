using UnityEngine;

/// <summary>
/// 고른 버튼에 모서리 테두리를 옮겨 다는 공용 함수 모음
/// 사용 방법
///  - 창마다 "어떤 버튼을 내 것으로 볼지"를 정한 뒤, 보일 때는 Attach, 숨길 때는 SetVisible(false)를 부른다.
///  - padding은 버튼보다 얼마나 크게 둘지(가로·세로 합)이다. 0이면 버튼과 같은 크기.
/// </summary>
public static class CFocusFrame
{
    /// <summary>
    /// 테두리를 대상의 자식으로 옮겨 대상 크기에 맞추고 맨 위에 그린다.
    /// </summary>
    /// <param name="frame">모서리 테두리</param>
    /// <param name="target">테두리를 붙일 버튼</param>
    /// <param name="padding">버튼보다 크게 둘 크기</param>
    public static void Attach(RectTransform frame, Transform target, float padding)
    {
        frame.SetParent(target, false);
        frame.anchorMin = Vector2.zero;
        frame.anchorMax = Vector2.one;
        frame.anchoredPosition = Vector2.zero;
        frame.sizeDelta = Vector2.one * padding;
        frame.SetAsLastSibling();
        SetVisible(frame, true);
    }

    /// <summary>
    /// 테두리를 켜거나 끈다. 이미 그 상태면 아무것도 하지 않는다.
    /// </summary>
    public static void SetVisible(RectTransform frame, bool isVisible)
    {
        if (frame.gameObject.activeSelf != isVisible)
        {
            frame.gameObject.SetActive(isVisible);
        }
    }
}