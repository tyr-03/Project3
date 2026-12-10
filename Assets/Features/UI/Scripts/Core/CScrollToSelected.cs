using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 세로 스크롤 목록에서, 선택된 항목이 보이는 영역 밖에 있으면 보이도록 목록을 움직인다.
/// - 패드나 키보드 방향키로 아래쪽에 가려진 항목을 고르면 목록이 따라 내려간다.
/// - 선택이 바뀔 때만 움직이므로 마우스 휠·드래그 스크롤은 그대로 동작한다.
/// - ScrollRect가 있는 오브젝트에 붙인다. (예: KeyBindingScroll)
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
    private GameObject _lastSelected;
    private float _targetY;
    private bool _isMoving;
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
        _lastSelected = null;
        _isMoving = false;
    }

    private void LateUpdate()
    {
        CheckSelection();
        MoveContent();
    }
    #endregion

    // 선택이 바뀌었고, 그 항목이 이 목록 안에 있으면 목표 위치를 정한다.
    private void CheckSelection()
    {
        if (EventSystem.current == null)
        {
            return;
        }

        GameObject selected = EventSystem.current.currentSelectedGameObject;

        if (selected == _lastSelected)
        {
            return;
        }

        _lastSelected = selected;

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

    private void SetTarget(RectTransform target)
    {
        RectTransform viewport = _scrollRect.viewport;
        RectTransform content = _scrollRect.content;

        // 항목의 위·아래 끝을 Viewport 기준 좌표로 바꾼다. (0: 왼쪽 아래, 1: 왼쪽 위)
        target.GetWorldCorners(_corners);
        float itemTop = viewport.InverseTransformPoint(_corners[1]).y + _padding;
        float itemBottom = viewport.InverseTransformPoint(_corners[0]).y - _padding;
        Rect view = viewport.rect;

        float move = 0.0f;

        if (itemBottom < view.yMin)
        {
            // 아래로 가려졌다: 목록을 위로 올린다.
            move = view.yMin - itemBottom;
        }
        else if (itemTop > view.yMax)
        {
            // 위로 가려졌다: 목록을 아래로 내린다.
            move = view.yMax - itemTop;
        }

        if (Mathf.Approximately(move, 0.0f))
        {
            return;
        }

        // 목록 끝을 넘어가지 않게 0 ~ (목록 높이 - 보이는 높이) 사이로 제한한다.
        float maxY = Mathf.Max(0.0f, content.rect.height - view.height);
        _targetY = Mathf.Clamp(content.anchoredPosition.y + move, 0.0f, maxY);

        // 휠·드래그로 남아 있던 관성을 멈춰야 목표 위치에 제대로 멈춘다.
        _scrollRect.velocity = Vector2.zero;

        if (_isSmooth)
        {
            _isMoving = true;
        }
        else
        {
            SetContentY(_targetY);
        }
    }

    private void MoveContent()
    {
        if (!_isMoving)
        {
            return;
        }

        float currentY = _scrollRect.content.anchoredPosition.y;
        // 일시정지 메뉴에서도 움직여야 하므로 timeScale의 영향을 받지 않는 시간을 쓴다.
        float nextY = Mathf.Lerp(currentY, _targetY, _smoothSpeed * Time.unscaledDeltaTime);

        if (Mathf.Abs(nextY - _targetY) < 0.5f)
        {
            nextY = _targetY;
            _isMoving = false;
        }

        SetContentY(nextY);
    }

    private void SetContentY(float y)
    {
        Vector2 position = _scrollRect.content.anchoredPosition;
        position.y = y;
        _scrollRect.content.anchoredPosition = position;
    }
}
