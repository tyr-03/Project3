using UnityEngine;
using UnityEngine.EventSystems;

#region 상세 설명
/*
[끌어다 놓기 사본]
마우스로 카드나 슬롯을 끄는 동안 그 모양 그대로 작은 사본이 마우스를 따라오게 한다.
원본은 제자리에 두고, 사본은 맨 위 캔버스에 올린다.
- 사본은 클릭을 막지 않는다(blocksRaycasts = false). 그래야 마우스가 사본 너머의 놓을 곳(IDropHandler)을 본다.
- 사본은 누를 수 없다(interactable = false). 그래서 키보드, 패드 이동 후보에도 들지 않는다.
- 사본에서는 원본 스크립트만 지운다. (끌기, 클릭 처리가 사본에서 또 일어나지 않게)
카드(CUpgradeCard)와 편성 슬롯(CFormationSlot)이 같이 쓴다. 슬롯을 끌 때도 목록 카드의 사본을 보여 준다.
캔버스 방식(Overlay / Camera / World Space)과 상관없이 마우스를 따라오도록 화면 좌표를 캔버스 좌표로 바꿔 옮긴다.
사본이 있는 동안은 마우스 커서도 끌기 모습으로 바뀐다. (CCursorView)
*/
#endregion
/// <summary>
/// 끄는 동안 마우스를 따라오는 사본을 만들고 옮기고 지우는 공용 함수 모음
/// 사용 방법
///  - OnBeginDrag에서 _ghost = CDragGhost.Create(this, 크기, 투명도)
///  - OnDrag에서 CDragGhost.Move(_ghost, eventData), OnEndDrag와 OnDisable에서 CDragGhost.Destroy(ref _ghost)
/// </summary>
public static class CDragGhost
{
    /// <summary>
    /// source가 붙은 오브젝트의 사본을 맨 위 캔버스에 만든다. 캔버스가 없으면 null
    /// </summary>
    /// <param name="source">끄는 원본 스크립트 (사본에서는 이 스크립트를 지움)</param>
    /// <param name="scale">사본 크기 (1 = 원본 크기)</param>
    /// <param name="alpha">사본 투명도 (1 = 불투명)</param>
    public static GameObject Create(MonoBehaviour source, float scale, float alpha)
    {
        // 끄는 그림으로만 쓰는 꺼 둔 원본도 받는다
        Canvas canvas = source.GetComponentInParent<Canvas>(true);

        if (canvas == null)
        {
            return null;
        }

        // 빈 틀 오브젝트(크기, 투명도 담당)를 맨 위 캔버스에 만들고
        RectTransform sourceRect = (RectTransform)source.transform;
        GameObject ghost = new GameObject(source.name + "_Drag", typeof(RectTransform), typeof(CanvasGroup));
        RectTransform ghostRect = (RectTransform)ghost.transform;
        ghostRect.SetParent(canvas.rootCanvas.transform, false);
        ghostRect.sizeDelta = sourceRect.rect.size;
        // 놓을 곳이 가려지지 않게 마우스 아래에 매단다
        ghostRect.pivot = new Vector2(0.5f, 1f);
        ghostRect.localScale = Vector3.one * scale;

        // 원본을 복사해 틀에 채움
        GameObject copy = Object.Instantiate(source.gameObject, ghostRect);
        Object.Destroy(copy.GetComponent(source.GetType()));
        copy.SetActive(true);
        RectTransform copyRect = (RectTransform)copy.transform;
        copyRect.anchorMin = Vector2.zero;
        copyRect.anchorMax = Vector2.one;
        copyRect.offsetMin = Vector2.zero;
        copyRect.offsetMax = Vector2.zero;

        CanvasGroup group = ghost.GetComponent<CanvasGroup>();
        group.alpha = alpha;
        group.blocksRaycasts = false;
        group.interactable = false;
        ghostRect.SetAsLastSibling();
        CCursorView.SetDragging(true);

        return ghost;
    }

    /// <summary>
    /// 사본을 마우스 위치로 옮긴다. (사본이 없으면 아무것도 안 함)
    /// </summary>
    public static void Move(GameObject ghost, PointerEventData eventData)
    {
        if (ghost == null)
        {
            return;
        }

        // 마우스 화면 좌표(픽셀) → 캔버스 위의 위치
        // Overlay 캔버스는 둘이 같지만, Camera, World Space 캔버스는 달라서 바꿔 줘야 사본이 마우스 위에 뜬다.
        RectTransform canvasRect = ghost.transform.parent as RectTransform;
        Vector3 worldPoint;

        if (canvasRect != null
            && RectTransformUtility.ScreenPointToWorldPointInRectangle(canvasRect, eventData.position, eventData.pressEventCamera, out worldPoint))
        {
            ghost.transform.position = worldPoint;
        }
    }

    /// <summary>
    /// 사본을 지우고 변수를 비운다.
    /// </summary>
    public static void Destroy(ref GameObject ghost)
    {
        if (ghost != null)
        {
            Object.Destroy(ghost);
            ghost = null;
            CCursorView.SetDragging(false);
        }
    }
}
