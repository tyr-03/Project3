using UnityEngine;
using UnityEngine.UI;

#region 상세 설명
/*
Image의 Filled(Horizontal)는 채움 끝이 세로로 잘린다. 기울어진 칸으로 된 게이지에서는 끝도 같은 기울기로 잘려야 한다.
BaseMeshEffect는 Image가 만든 사각형의 꼭짓점을 그리기 직전에 고칠 수 있는 유니티 UI 부품이다.
여기서는 채움 끝의 위 꼭짓점을 아래 꼭짓점보다 _slant만큼 오른쪽에 놓는다.
꼭짓점을 옮긴 만큼 그림 좌표(uv)도 같이 옮겨서 그림은 늘어나지 않는다.
*/
#endregion
/// <summary>
/// 가로로 차는 Image(Filled)의 채움 끝을 비스듬하게 자른다.
/// 사용 방법
///  - Image Type이 Filled, Horizontal, Left인 Image에 붙이고 _slant에 기울기(위쪽이 오른쪽으로 나간 픽셀)를 넣는다.
///  - 채우는 정도는 지금처럼 Image의 fillAmount로 바꾼다. 다른 코드에서 부를 것은 없다.
/// </summary>
[RequireComponent(typeof(Image))]
public class CSlantedFill : BaseMeshEffect
{
    #region 인스펙터
    [Tooltip("채움 끝의 위쪽이 아래쪽보다 오른쪽으로 나가는 정도(픽셀)")]
    [SerializeField] private float _slant = 8.0f;
    #endregion

    /// <summary>
    /// Image가 사각형을 만들 때마다 유니티가 부른다. 오른쪽 꼭짓점 두 개를 비스듬하게 옮긴다.
    /// </summary>
    public override void ModifyMesh(VertexHelper vertexHelper)
    {
        Image image = graphic as Image;

        // 채움이 0이면 꼭짓점이 없음
        if (!IsActive() || image == null || vertexHelper.currentVertCount == 0)
        {
            return;
        }

        UIVertex left = new UIVertex();
        UIVertex right = new UIVertex();
        FindEnds(vertexHelper, ref left, ref right);
        float width = right.position.x - left.position.x;

        if (width <= 0.0f)
        {
            return;
        }

        Rect rect = image.rectTransform.rect;
        // 가득 찼을 때 위 꼭짓점이 오른쪽 끝에 닿도록 기울기만큼 뺀 폭을 채움
        float bottomX = rect.xMin + (rect.width - _slant) * image.fillAmount;
        float uvPerPixel = (right.uv0.x - left.uv0.x) / width;
        UIVertex vertex = new UIVertex();

        for (int i = 0; i < vertexHelper.currentVertCount; i++)
        {
            vertexHelper.PopulateUIVertex(ref vertex, i);

            // 왼쪽 꼭짓점은 그대로
            if (vertex.position.x < right.position.x)
            {
                continue;
            }

            float x = vertex.position.y > rect.center.y ? bottomX + _slant : bottomX;
            vertex.uv0.x = left.uv0.x + (x - left.position.x) * uvPerPixel;
            vertex.position.x = x;
            vertexHelper.SetUIVertex(vertex, i);
        }
    }

    // 가장 왼쪽과 가장 오른쪽 꼭짓점
    private static void FindEnds(VertexHelper vertexHelper, ref UIVertex left, ref UIVertex right)
    {
        vertexHelper.PopulateUIVertex(ref left, 0);
        right = left;
        UIVertex vertex = new UIVertex();

        for (int i = 1; i < vertexHelper.currentVertCount; i++)
        {
            vertexHelper.PopulateUIVertex(ref vertex, i);

            if (vertex.position.x < left.position.x)
            {
                left = vertex;
            }

            if (vertex.position.x > right.position.x)
            {
                right = vertex;
            }
        }
    }
}
