using UnityEngine;

/// <summary>
/// 육각형 칸의 누르는 영역을 보이는 육각형에 맞춘다. 좌우가 뾰족한 육각형 기준이다.
/// 사용 방법
///  - 육각형 그림이 있는 오브젝트에 붙인다. RectTransform의 크기가 육각형을 딱 감싸야 한다.
/// </summary>
public class CHexagonHitArea : MonoBehaviour, ICanvasRaycastFilter
{
    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
    {
        RectTransform rectTransform = (RectTransform)transform;
        Vector2 point;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, eventCamera, out point))
        {
            return false;
        }

        // 가운데에서 떨어진 정도 (가장자리가 1)
        Rect rect = rectTransform.rect;
        float x = Mathf.Abs(point.x - rect.center.x) / (rect.width * 0.5f);
        float y = Mathf.Abs(point.y - rect.center.y) / (rect.height * 0.5f);

        // 빗변은 (1, 0)에서 (0.5, 1)로 이어진다
        return y <= 1f && x + y * 0.5f <= 1f;
    }
}
