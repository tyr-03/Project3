using UnityEngine;
using UnityEngine.UI;

#region 상세 설명
/*
능력치 다섯 개를 다각형 하나로 보여 주는 그래프다. 꼭짓점 하나가 능력치 하나이고, 바깥쪽일수록 높다.
- 바깥 테두리는 모든 대상 중 가장 높은 값이다. 값이 0이어도 도형이 점으로 줄지 않도록 가운데를 조금 띄운다. (_minRatio)
- 겹쳐 그리는 도형: 지금 값(카키색), 바뀐 뒤 값(흰 선), 지금 성급에서 올릴 수 있는 한계(회색)
- 한계를 넘는 강화(돌파)면 바뀐 뒤 도형이 한계보다 크므로 먼저 그린다.

Graphic을 상속해 OnPopulateMesh에서 삼각형을 직접 채운다. 선 가장자리는 1픽셀을 투명하게 이어 계단처럼 보이지 않게 한다.
꼭짓점의 아이콘과 이름은 프리팹에 놓여 있다.
*/
#endregion
/// <summary>
/// 능력치 그래프. 지금 값, 바뀐 뒤 값, 한계를 다각형으로 겹쳐 그린다.
/// 사용 방법
///  - UIStatGraph 프리팹에 있다. _kinds에 꼭짓점 순서(왼쪽 위부터 시계 방향)대로 능력치를 정한다.
///  - Draw(지금, 바뀐 뒤, 한계, 최고값)을 부른다. 바뀐 뒤와 한계는 없으면 null을 넣는다.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class CStatGraph : MaskableGraphic
{
    #region 상수
    private const float FullTurn = 360f;
    private const float EdgeSoftness = 1f;      // 선 가장자리를 흐리게 잇는 폭
    private const float MinMiter = 0.25f;       // 뾰족한 꼭짓점에서 선이 길게 튀어나가지 않게 막는 값
    private const int GridCount = 4;            // 바깥 테두리까지의 눈금 칸 수
    #endregion

    #region 인스펙터
    [Tooltip("꼭짓점 순서대로 (왼쪽 위부터 시계 방향)")]
    [SerializeField] private EStatKind[] _kinds;
    [Tooltip("첫 꼭짓점의 각도 (오른쪽이 0, 위가 90)")]
    [SerializeField] private float _startAngle = 162f;
    [Tooltip("값이 0일 때 가운데에서 떨어진 정도")]
    [SerializeField, Range(0f, 0.5f)] private float _minRatio = 0.12f;

    [Header("선 두께")]
    [SerializeField] private float _gridWidth = 1.5f;
    [SerializeField] private float _lineWidth = 2f;
    [SerializeField] private float _afterWidth = 3f;

    [Header("색")]
    [SerializeField] private Color _backCenter = new Color(0.17f, 0.18f, 0.18f, 0.95f);
    [SerializeField] private Color _backEdge = new Color(0.04f, 0.05f, 0.04f, 0.95f);
    [SerializeField] private Color _outlineColor = new Color(0.42f, 0.44f, 0.44f, 1f);
    [SerializeField] private Color _gridColor = new Color(1f, 1f, 1f, 0.08f);
    [SerializeField] private Color _nowFill = new Color(0.55f, 0.52f, 0.43f, 1f);
    [SerializeField] private Color _nowLine = new Color(0.85f, 0.81f, 0.71f, 1f);
    [SerializeField] private Color _afterFill = new Color(1f, 1f, 1f, 0.22f);
    [SerializeField] private Color _afterLine = Color.white;
    [SerializeField] private Color _limitFill = new Color(1f, 1f, 1f, 0.06f);
    [SerializeField] private Color _limitLine = new Color(0.65f, 0.66f, 0.66f, 1f);
    #endregion

    #region 프로퍼티
    // 꼭짓점 순서의 능력치
    public EStatKind[] Kinds => _kinds;
    #endregion

    #region 내부 변수
    private float[] _now;
    private float[] _after;
    private float[] _limit;
    #endregion

    /// <summary>
    /// 그래프를 그린다.
    /// </summary>
    /// <param name="now">지금 값. null이면 바탕만 그린다</param>
    /// <param name="after">바뀐 뒤 값. 없으면 null</param>
    /// <param name="limit">지금 성급의 한계. 없으면 null</param>
    /// <param name="max">바깥 테두리가 되는 최고값</param>
    public void Draw(CStatValues now, CStatValues after, CStatValues limit, CStatValues max)
    {
        _now = ToRatios(now, max);
        _after = ToRatios(after, max);
        _limit = ToRatios(limit, max);
        SetVerticesDirty();
    }

    // 최고값을 1로 본 비율. 최고값이 0인 능력치는 가장 안쪽에 둔다.
    private float[] ToRatios(CStatValues values, CStatValues max)
    {
        if (values == null || max == null)
        {
            return null;
        }

        float[] ratios = new float[_kinds.Length];

        for (int i = 0; i < _kinds.Length; i++)
        {
            float highest = max.Get(_kinds[i]);
            float ratio = highest > 0f ? Mathf.Clamp01(values.Get(_kinds[i]) / highest) : 0f;
            ratios[i] = Mathf.Lerp(_minRatio, 1f, ratio);
        }

        return ratios;
    }

    protected override void OnPopulateMesh(VertexHelper helper)
    {
        helper.Clear();

        if (_kinds == null || _kinds.Length < 3)
        {
            return;
        }

        Vector2[] outer = GetPoints(null, 1f);
        AddFill(helper, outer, _backCenter, _backEdge);

        if (IsOverLimit())
        {
            AddShape(helper, _after, _afterFill, _afterLine, _afterWidth);
            AddShape(helper, _limit, _backEdge, _limitLine, _lineWidth);
        }
        else
        {
            AddShape(helper, _limit, _limitFill, _limitLine, _lineWidth);
            AddShape(helper, _after, _afterFill, _afterLine, _afterWidth);
        }

        if (_now != null)
        {
            AddFill(helper, GetPoints(_now, 1f), _backCenter, _nowFill);
        }

        AddGrid(helper, outer);

        if (_now != null)
        {
            AddOutline(helper, GetPoints(_now, 1f), _nowLine, _lineWidth);
        }

        // 지금 값과 같은 꼭짓점에서도 흰 선이 보이도록 마지막에 한 번 더 그림
        if (_after != null)
        {
            AddOutline(helper, GetPoints(_after, 1f), _afterLine, _afterWidth);
        }
    }

    // 바뀐 뒤 값이 한계보다 큰 능력치가 있는지 (돌파)
    private bool IsOverLimit()
    {
        if (_after == null || _limit == null)
        {
            return false;
        }

        for (int i = 0; i < _after.Length; i++)
        {
            if (_after[i] > _limit[i])
            {
                return true;
            }
        }

        return false;
    }

    private void AddShape(VertexHelper helper, float[] ratios, Color fill, Color line, float width)
    {
        if (ratios == null)
        {
            return;
        }

        Vector2[] points = GetPoints(ratios, 1f);
        AddFill(helper, points, fill, fill);
        AddOutline(helper, points, line, width);
    }

    private void AddGrid(VertexHelper helper, Vector2[] outer)
    {
        for (int i = 1; i < GridCount; i++)
        {
            AddOutline(helper, GetPoints(null, (float)i / GridCount), _gridColor, _gridWidth);
        }

        Vector2 center = rectTransform.rect.center;

        for (int i = 0; i < outer.Length; i++)
        {
            AddLine(helper, center, outer[i], _gridColor, _gridWidth);
        }

        AddOutline(helper, outer, _outlineColor, _lineWidth);
    }

    // 꼭짓점 위치. ratios가 null이면 모두 scale만큼 떨어진 정다각형
    private Vector2[] GetPoints(float[] ratios, float scale)
    {
        Rect rect = rectTransform.rect;
        float radius = Mathf.Min(rect.width, rect.height) * 0.5f * scale;
        Vector2[] points = new Vector2[_kinds.Length];

        for (int i = 0; i < points.Length; i++)
        {
            float angle = (_startAngle - FullTurn / points.Length * i) * Mathf.Deg2Rad;
            float distance = ratios != null ? radius * ratios[i] : radius;
            points[i] = rect.center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
        }

        return points;
    }

    #region 삼각형 채우기
    // 가운데에서 부채꼴로 채움. 가운데와 가장자리 색이 다르면 자연스럽게 섞인다.
    private void AddFill(VertexHelper helper, Vector2[] points, Color centerColor, Color edgeColor)
    {
        int start = helper.currentVertCount;
        helper.AddVert(rectTransform.rect.center, centerColor * color, Vector2.zero);

        for (int i = 0; i < points.Length; i++)
        {
            helper.AddVert(points[i], edgeColor * color, Vector2.zero);
        }

        for (int i = 0; i < points.Length; i++)
        {
            helper.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % points.Length);
        }
    }

    // 닫힌 테두리. 꼭짓점마다 안쪽부터 네 줄(투명, 진함, 진함, 투명)을 놓고 이웃 꼭짓점과 잇는다.
    private void AddOutline(VertexHelper helper, Vector2[] points, Color lineColor, float width)
    {
        int start = helper.currentVertCount;
        int count = points.Length;

        for (int i = 0; i < count; i++)
        {
            Vector2 before = GetNormal(points[(i + count - 1) % count], points[i]);
            Vector2 next = GetNormal(points[i], points[(i + 1) % count]);
            Vector2 miter = (before + next) / Mathf.Max(MinMiter, 1f + Vector2.Dot(before, next));
            AddEdge(helper, points[i], miter, lineColor, width);
        }

        for (int i = 0; i < count; i++)
        {
            AddStrip(helper, start + i * 4, start + (i + 1) % count * 4);
        }
    }

    private void AddLine(VertexHelper helper, Vector2 from, Vector2 to, Color lineColor, float width)
    {
        int start = helper.currentVertCount;
        Vector2 normal = GetNormal(from, to);
        AddEdge(helper, from, normal, lineColor, width);
        AddEdge(helper, to, normal, lineColor, width);
        AddStrip(helper, start, start + 4);
    }

    private void AddEdge(VertexHelper helper, Vector2 point, Vector2 normal, Color lineColor, float width)
    {
        Color solid = lineColor * color;
        Color clear = solid;
        clear.a = 0f;
        float half = width * 0.5f;

        helper.AddVert(point - normal * (half + EdgeSoftness), clear, Vector2.zero);
        helper.AddVert(point - normal * half, solid, Vector2.zero);
        helper.AddVert(point + normal * half, solid, Vector2.zero);
        helper.AddVert(point + normal * (half + EdgeSoftness), clear, Vector2.zero);
    }

    // 네 줄짜리 묶음 두 개 사이를 사각형 세 개로 채움
    private void AddStrip(VertexHelper helper, int from, int to)
    {
        for (int i = 0; i < 3; i++)
        {
            helper.AddTriangle(from + i, from + i + 1, to + i + 1);
            helper.AddTriangle(from + i, to + i + 1, to + i);
        }
    }

    private static Vector2 GetNormal(Vector2 from, Vector2 to)
    {
        Vector2 direction = (to - from).normalized;
        return new Vector2(-direction.y, direction.x);
    }
    #endregion
}
