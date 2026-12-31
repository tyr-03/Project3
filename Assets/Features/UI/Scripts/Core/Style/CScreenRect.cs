using UnityEngine;

/// <summary>
/// 3D 범위(Bounds)가 화면에서 차지하는 사각형을 구한다.
/// 사용 방법
///  - CScreenRect.TryGet(범위, 찍는 카메라, out 사각형). 좌표는 화면 픽셀이므로 UI에 쓸 때는
///    RectTransformUtility.ScreenPointToLocalPointInRectangle로 바꾼다.
/// </summary>
public static class CScreenRect
{
    #region 상수
    private const int CornerCount = 8;
    #endregion

    /// <summary>
    /// 상자의 꼭짓점 8개를 화면에 옮겨 모두 담는 사각형을 만든다. 하나라도 카메라 뒤에 있으면 false
    /// </summary>
    public static bool TryGet(Bounds bounds, Camera worldCamera, out Rect screenRect)
    {
        screenRect = new Rect();
        Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
        Vector2 max = new Vector2(float.MinValue, float.MinValue);

        for (int i = 0; i < CornerCount; i++)
        {
            Vector3 corner = new Vector3(
                (i & 1) == 0 ? bounds.min.x : bounds.max.x,
                (i & 2) == 0 ? bounds.min.y : bounds.max.y,
                (i & 4) == 0 ? bounds.min.z : bounds.max.z);

            Vector3 screen = worldCamera.WorldToScreenPoint(corner);

            // z가 0 이하면 카메라 뒤
            if (screen.z <= 0f)
            {
                return false;
            }

            min = Vector2.Min(min, screen);
            max = Vector2.Max(max, screen);
        }

        screenRect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        return true;
    }
}
