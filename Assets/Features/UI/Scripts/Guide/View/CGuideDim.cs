using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

#region 상세 설명
/*
구멍의 가장자리를 기준으로 화면을 바둑판처럼 나누고, 구멍 안에 드는 칸만 빼고 그린다.
이미지 여러 장을 겹치지 않으므로 구멍이 둘이어도 어두움이 두 번 겹치지 않는다.
ICanvasRaycastFilter: UI가 마우스를 받을지 되묻는 인터페이스. 구멍 안이면 받지 않아 아래의 버튼, 3D 구역, 적이 눌린다.
*/
#endregion
/// <summary>
/// 가리키는 것만 밝게 남기고 나머지를 어둡게 덮는 판. 밝은 곳만 마우스가 통과한다.
/// 사용 방법
///  - 화면 전체 크기로 두고 SetHoles로 밝게 남길 자리를 정한다. 좌표는 이 RectTransform 기준이다.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class CGuideDim : MaskableGraphic, ICanvasRaycastFilter
{
    #region 내부 변수
    private readonly List<Rect> _holes = new List<Rect>();
    private readonly List<float> _xs = new List<float>();   // 나누는 세로선
    private readonly List<float> _ys = new List<float>();   // 나누는 가로선
    #endregion

    public void SetHoles(List<Rect> holes)
    {
        if (IsSame(holes))
        {
            return;
        }

        _holes.Clear();
        _holes.AddRange(holes);
        SetVerticesDirty();
    }

    public bool IsRaycastLocationValid(Vector2 screenPoint, Camera eventCamera)
    {
        Vector2 point;

        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, eventCamera, out point))
        {
            return true;
        }

        return !IsInHole(point);
    }

    protected override void OnPopulateMesh(VertexHelper vertexHelper)
    {
        vertexHelper.Clear();
        Rect area = GetPixelAdjustedRect();
        CollectLines(area);

        for (int x = 0; x < _xs.Count - 1; x++)
        {
            for (int y = 0; y < _ys.Count - 1; y++)
            {
                Rect cell = Rect.MinMaxRect(_xs[x], _ys[y], _xs[x + 1], _ys[y + 1]);

                if (cell.width > 0f && cell.height > 0f && !IsInHole(cell.center))
                {
                    AddQuad(vertexHelper, cell);
                }
            }
        }
    }

    private void CollectLines(Rect area)
    {
        _xs.Clear();
        _ys.Clear();
        _xs.Add(area.xMin);
        _xs.Add(area.xMax);
        _ys.Add(area.yMin);
        _ys.Add(area.yMax);

        for (int i = 0; i < _holes.Count; i++)
        {
            _xs.Add(Mathf.Clamp(_holes[i].xMin, area.xMin, area.xMax));
            _xs.Add(Mathf.Clamp(_holes[i].xMax, area.xMin, area.xMax));
            _ys.Add(Mathf.Clamp(_holes[i].yMin, area.yMin, area.yMax));
            _ys.Add(Mathf.Clamp(_holes[i].yMax, area.yMin, area.yMax));
        }

        _xs.Sort();
        _ys.Sort();
    }

    private void AddQuad(VertexHelper vertexHelper, Rect rect)
    {
        int start = vertexHelper.currentVertCount;
        vertexHelper.AddVert(new Vector3(rect.xMin, rect.yMin), color, Vector2.zero);
        vertexHelper.AddVert(new Vector3(rect.xMin, rect.yMax), color, Vector2.up);
        vertexHelper.AddVert(new Vector3(rect.xMax, rect.yMax), color, Vector2.one);
        vertexHelper.AddVert(new Vector3(rect.xMax, rect.yMin), color, Vector2.right);
        vertexHelper.AddTriangle(start, start + 1, start + 2);
        vertexHelper.AddTriangle(start + 2, start + 3, start);
    }

    private bool IsInHole(Vector2 point)
    {
        for (int i = 0; i < _holes.Count; i++)
        {
            if (_holes[i].Contains(point))
            {
                return true;
            }
        }

        return false;
    }

    private bool IsSame(List<Rect> holes)
    {
        if (_holes.Count != holes.Count)
        {
            return false;
        }

        for (int i = 0; i < holes.Count; i++)
        {
            if (_holes[i] != holes[i])
            {
                return false;
            }
        }

        return true;
    }
}
