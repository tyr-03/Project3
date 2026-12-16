using UnityEngine;

#region 상세 설명
/*
[3D 묶음을 화면의 사각 테두리로 감싸기]
1. 묶음 아래 콜라이더(없으면 렌더러)들의 범위(Bounds)를 하나로 합친다.
2. 범위 상자의 꼭짓점 8개를 카메라로 화면 좌표로 바꾼다.
3. 화면 좌표의 최솟값·최댓값으로 테두리 이미지의 위치와 크기를 정한다.

- 보이는 동안 LateUpdate에서 다시 맞춘다. → 카메라나 오브젝트가 움직여도 따라간다.
- 범위는 월드 축 기준 상자라 회전한 오브젝트는 실제보다 조금 크게 감싼다.
- 테두리 모양은 이미지(9-slice 스프라이트)로 정한다. 디자인이 바뀌면 스프라이트만 바꾼다.
- 왜 콜라이더 기준인가: 실제 맵의 구역에는 바닥·파티클·큰 메시가 섞일 수 있어 렌더러를 다 합치면 테두리가 지나치게 커진다.
  구역마다 마우스 판정용 콜라이더(CHoverZone)를 어차피 두므로, 그 크기를 맵에서 조절하면 테두리 크기도 같이 정해진다.
  콜라이더가 하나도 없으면 렌더러 범위를 쓴다.
*/
#endregion
/// <summary>
/// 3D 묶음 전체를 감싸는 사각 테두리 이미지를 화면에 띄우는 윤곽선 부품 (셰이더 없음)
/// 사용 방법
///  - 캔버스 아래 테두리 Image(Sliced, Raycast Target 끔)를 만들어 _frame에 연결한다.
///  - 카메라를 비우면 Camera.main을 쓴다.
/// </summary>
public class CFrameOutlineView : COutlineView
{
    #region 인스펙터
    [Header("테두리 이미지 / 찍는 카메라 (비우면 Camera.main)")]
    [SerializeField] private RectTransform _frame;
    [SerializeField] private Camera _camera;

    [Header("묶음과 테두리 사이 여백 (UI 단위)")]
    [SerializeField] private float _padding = 12f;
    #endregion

    #region 내부 변수
    private RectTransform _parent;
    private Camera _canvasCamera;     // Overlay 캔버스면 null
    private Collider[] _colliders;    // 범위를 잴 콜라이더 (있으면 이쪽을 씀)
    private Renderer[] _renderers;    // 콜라이더가 없을 때 쓸 렌더러
    private bool _isShowing;          // 보이는 중인지 (LateUpdate 갱신용)
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_frame == null || _frame.parent == null)
        {
            Debug.LogError("[FrameOutlineView] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        _parent = (RectTransform)_frame.parent;

        // 가운데 기준으로 위치·크기를 넣기 위해
        _frame.anchorMin = new Vector2(0.5f, 0.5f);
        _frame.anchorMax = new Vector2(0.5f, 0.5f);
        _frame.pivot = new Vector2(0.5f, 0.5f);

        Canvas canvas = _frame.GetComponentInParent<Canvas>();

        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
        {
            _canvasCamera = canvas.worldCamera;
        }

        _frame.gameObject.SetActive(false);
    }

    // 보이는 동안 위치 갱신
    private void LateUpdate()
    {
        if (_isShowing)
        {
            UpdateFrame();
        }
    }
    #endregion

    public override void Show(Transform root)
    {
        if (!enabled || root == null)
        {
            return;
        }

        if (_camera == null)
        {
            _camera = Camera.main;
        }

        // 콜라이더가 있으면 콜라이더, 없으면 렌더러 범위를 씀
        _colliders = root.GetComponentsInChildren<Collider>();
        _renderers = _colliders.Length == 0 ? root.GetComponentsInChildren<Renderer>() : null;

        bool hasTarget = _colliders.Length > 0 || _renderers.Length > 0;

        if (_camera == null || !hasTarget)
        {
            Hide();
            return;
        }

        _isShowing = true;
        UpdateFrame();
    }

    public override void Hide()
    {
        _isShowing = false;
        _colliders = null;
        _renderers = null;

        if (_frame != null)
        {
            _frame.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// 묶음 범위를 화면 사각형으로 바꿔 테두리에 반영한다. 카메라 뒤로 가면 숨긴다.
    /// </summary>
    private void UpdateFrame()
    {
        if (!TryGetBounds(out Bounds bounds))
        {
            _frame.gameObject.SetActive(false);
            return;
        }

        Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
        Vector2 max = new Vector2(float.MinValue, float.MinValue);

        for (int i = 0; i < 8; i++)
        {
            Vector3 corner = new Vector3(
                (i & 1) == 0 ? bounds.min.x : bounds.max.x,
                (i & 2) == 0 ? bounds.min.y : bounds.max.y,
                (i & 4) == 0 ? bounds.min.z : bounds.max.z);

            Vector3 screen = _camera.WorldToScreenPoint(corner);

            // z가 음수면 카메라 뒤
            if (screen.z < 0f)
            {
                _frame.gameObject.SetActive(false);
                return;
            }

            min = Vector2.Min(min, screen);
            max = Vector2.Max(max, screen);
        }

        RectTransformUtility.ScreenPointToLocalPointInRectangle(_parent, min, _canvasCamera, out Vector2 localMin);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(_parent, max, _canvasCamera, out Vector2 localMax);

        _frame.localPosition = (localMin + localMax) * 0.5f;
        _frame.sizeDelta = (localMax - localMin) + Vector2.one * (_padding * 2f);
        _frame.gameObject.SetActive(true);
    }

    /// <summary>
    /// 켜져 있는 콜라이더(없으면 렌더러)들의 범위를 하나로 합친다. 하나도 없으면 false
    /// </summary>
    private bool TryGetBounds(out Bounds bounds)
    {
        bounds = default;
        bool hasBounds = false;

        if (_colliders != null && _colliders.Length > 0)
        {
            for (int i = 0; i < _colliders.Length; i++)
            {
                // 그 사이 지워졌거나 꺼진 콜라이더는 건너뜀
                if (_colliders[i] == null || !_colliders[i].enabled || !_colliders[i].gameObject.activeInHierarchy)
                {
                    continue;
                }

                AddBounds(ref bounds, ref hasBounds, _colliders[i].bounds);
            }

            return hasBounds;
        }

        for (int i = 0; i < _renderers.Length; i++)
        {
            // 그 사이 지워졌거나 꺼진 렌더러는 건너뜀
            if (_renderers[i] == null || !_renderers[i].enabled || !_renderers[i].gameObject.activeInHierarchy)
            {
                continue;
            }

            AddBounds(ref bounds, ref hasBounds, _renderers[i].bounds);
        }

        return hasBounds;
    }

    /// <summary>
    /// 첫 범위면 그대로 쓰고, 아니면 기존 범위에 합친다.
    /// (ref: 함수 안에서 바꾼 값이 부른 쪽 변수에도 반영됨)
    /// </summary>
    private void AddBounds(ref Bounds bounds, ref bool hasBounds, Bounds add)
    {
        if (!hasBounds)
        {
            bounds = add;
            hasBounds = true;
        }
        else
        {
            bounds.Encapsulate(add);
        }
    }
}
