using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

#region 상세 설명
/*
ScrollRect ─ Viewport(보이는 창, 마스크) ─ Content(실제 목록, 길다)
스크롤은 Content를 위아래로 옮기는 것이다. Content의 anchoredPosition.y가 커질수록 목록이 위로 올라가
아래쪽 항목이 보인다. 이 스크립트는 선택된 항목이 Viewport 밖이면 그만큼 Content를 옮긴다.

- 선택이 바뀔 때만 움직이므로 마우스 휠, 드래그 스크롤은 그대로 동작한다.
*/
#endregion
/// <summary>
/// 세로 스크롤 목록에서 패드, 방향키로 고른 항목이 가려져 있으면 보이도록 목록을 움직인다.
/// 사용 방법
///  - ScrollRect가 있는 오브젝트에 붙이기만 하면 된다. (예: KeyBindingScroll) 부를 것은 없다.
/// </summary>
[RequireComponent(typeof(ScrollRect))]
public class CScrollToSelected : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private float _padding = 8.0f;         // 항목 위아래로 남길 여유 공간
    [SerializeField] private bool _isSmooth = true;          // 끄면 바로 이동한다
    [SerializeField] private float _smoothSpeed = 15.0f;     // 클수록 빨리 도착한다
    #endregion

    #region 내부 변수
    private ScrollRect _scrollRect;
    private GameObject _lastSelected;   // 지난 프레임에 선택돼 있던 UI. 바뀌었는지 비교하는 데 쓴다.
    private float _targetY;             // Content가 도착해야 할 y 위치
    private bool _isMoving;             // 부드럽게 이동하는 중인지

    // GetWorldCorners용 배열 (재사용)
    private readonly Vector3[] _corners = new Vector3[4];
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        _scrollRect = GetComponent<ScrollRect>();

        #region NullCheck
        if (_scrollRect.content == null || _scrollRect.viewport == null)
        {
            Debug.LogError("[CScrollToSelected] ScrollRect에 Content 또는 Viewport가 연결되지 않았습니다.", this);
            enabled = false;
            return;
        }
        #endregion
    }

    private void OnDisable()
    {
        // 다시 켜졌을 때 첫 선택을 놓치지 않도록 초기화
        _lastSelected = null;
        _isMoving = false;
    }

    // 모든 Update가 끝난 뒤 그 프레임의 선택을 반영
    private void LateUpdate()
    {
        CheckSelection();
        MoveContent();
    }
    #endregion

    // 선택이 바뀌었고 이 목록 안의 항목이면 목표 위치를 정함
    private void CheckSelection()
    {
        if (EventSystem.current == null)
        {
            return;
        }

        GameObject selected = EventSystem.current.currentSelectedGameObject;

        // 선택이 그대로면 무시 (휠로 스크롤해도 되돌아가지 않게)
        if (selected == _lastSelected)
        {
            return;
        }

        _lastSelected = selected;

        // 이 목록(Content)의 자식이 아니면 무시
        if (selected == null || !selected.transform.IsChildOf(_scrollRect.content))
        {
            return;
        }

        RectTransform target = selected.transform as RectTransform;

        if (target != null)
        {
            SetTarget(target);
        }
    }

    /// <summary>
    /// 항목이 Viewport 안에 들어오도록 Content의 목표 위치(_targetY)를 정한다.
    /// </summary>
    private void SetTarget(RectTransform target)
    {
        RectTransform viewport = _scrollRect.viewport;
        RectTransform content = _scrollRect.content;

        // 항목의 위, 아래 끝을 Viewport 기준 좌표로 변환
        target.GetWorldCorners(_corners);
        float itemTop = viewport.InverseTransformPoint(_corners[1]).y + _padding;
        float itemBottom = viewport.InverseTransformPoint(_corners[0]).y - _padding;
        Rect view = viewport.rect;

        float move = 0.0f;

        if (itemBottom < view.yMin)
        {
            // 아래로 가려짐: 목록을 위로
            move = view.yMin - itemBottom;
        }
        else if (itemTop > view.yMax)
        {
            // 위로 가려짐: 목록을 아래로
            move = view.yMax - itemTop;
        }

        // 이미 다 보이면 끝
        if (Mathf.Approximately(move, 0.0f))
        {
            return;
        }

        // 목록 끝을 넘지 않게 제한
        float maxY = Mathf.Max(0.0f, content.rect.height - view.height);
        _targetY = Mathf.Clamp(content.anchoredPosition.y + move, 0.0f, maxY);

        // 휠, 드래그 관성 멈춤
        _scrollRect.velocity = Vector2.zero;

        if (_isSmooth)
        {
            // 실제 이동은 MoveContent에서
            _isMoving = true;
        }
        else
        {
            SetContentY(_targetY);
        }
    }

    /// <summary>
    /// 부드러운 이동 중이면 Content를 목표 쪽으로 조금 옮긴다. 매 프레임 호출
    /// </summary>
    private void MoveContent()
    {
        if (!_isMoving)
        {
            return;
        }

        float currentY = _scrollRect.content.anchoredPosition.y;
        // 일시정지 중에도 움직이도록 unscaledDeltaTime, Lerp로 도착할수록 느리게
        float nextY = Mathf.Lerp(currentY, _targetY, _smoothSpeed * Time.unscaledDeltaTime);

        // 충분히 가까우면 딱 맞추고 멈춤
        if (Mathf.Abs(nextY - _targetY) < 0.5f)
        {
            nextY = _targetY;
            _isMoving = false;
        }

        SetContentY(nextY);
    }

    /// <summary>
    /// Content의 y 위치만 바꾼다.
    /// </summary>
    private void SetContentY(float y)
    {
        // 구조체 프로퍼티라 꺼내서 고친 뒤 다시 넣음
        Vector2 position = _scrollRect.content.anchoredPosition;
        position.y = y;
        _scrollRect.content.anchoredPosition = position;
    }
}
