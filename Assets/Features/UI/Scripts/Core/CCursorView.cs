using UnityEngine;

/// <summary>
/// 마우스 상태에 맞춰 커서 이미지를 바꾸는 용도 (기본, 버튼 위, 누름, 끌기)
/// 사용 방법
///  - UISystems 프리팹에 CPointerInputHandler와 함께 하나만 두고, 커서 이미지 네 개를 연결한다.
///  - 화면이나 버튼 쪽은 따로 할 일이 없다. 끌기는 CDragGhost를 쓰면 자동으로 적용된다.
/// </summary>
public class CCursorView : MonoBehaviour
{
    #region 싱글톤
    // 값은 Awake에서 넣고, 파괴될 때 OnDestroy에서 비운다.
    public static CCursorView Instance { get; private set; }
    #endregion

    #region 인스펙터
    [SerializeField] private Texture2D _defaultCursor;
    [SerializeField] private Texture2D _hoverCursor;
    [SerializeField] private Texture2D _pressedCursor;
    [SerializeField] private Texture2D _dragCursor;
    [Tooltip("이미지 왼쪽 위에서 잰 클릭 지점 (픽셀)")]
    [SerializeField] private Vector2 _hotspot = Vector2.one;
    #endregion

    #region 내부 변수
    private ECursorState _state;
    private bool _isHover;
    private bool _isPressed;
    private bool _isDragging;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        // 싱글톤
        if (Instance != null && Instance != this)
        {
            enabled = false;
            Destroy(this);
            return;
        }

        Instance = this;

        #region NullCheck
        if (_defaultCursor == null || _hoverCursor == null || _pressedCursor == null || _dragCursor == null)
        {
            Debug.LogError("[CursorView] 커서 이미지가 연결되지 않았습니다.", this);
            enabled = false;
            return;
        }
        #endregion
    }

    private void OnEnable()
    {
        if (CPointerInputHandler.Instance == null)
        {
            Debug.LogError("[CursorView] CPointerInputHandler가 없어 커서를 바꿀 수 없습니다.", this);
            return;
        }

        CPointerInputHandler.Instance.OnHoverChanged += HandleHoverChanged;
        CPointerInputHandler.Instance.OnPressed += HandlePressed;
        CPointerInputHandler.Instance.OnReleased += HandleReleased;
    }

    private void OnDisable()
    {
        if (CPointerInputHandler.Instance != null)
        {
            CPointerInputHandler.Instance.OnHoverChanged -= HandleHoverChanged;
            CPointerInputHandler.Instance.OnPressed -= HandlePressed;
            CPointerInputHandler.Instance.OnReleased -= HandleReleased;
        }

        // 꺼진 뒤 다른 커서가 남지 않게
        _isHover = false;
        _isPressed = false;
        _isDragging = false;
        RefreshCursor();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
    #endregion

    /// <summary>
    /// 끌기 시작과 끝을 알린다. (CDragGhost가 부름) 커서 담당이 없는 씬에서는 아무것도 하지 않는다.
    /// </summary>
    /// <param name="isDragging">끌기 시작이면 true, 끝이면 false</param>
    public static void SetDragging(bool isDragging)
    {
        if (Instance == null || !Instance.enabled)
        {
            return;
        }

        Instance._isDragging = isDragging;
        Instance.RefreshCursor();
    }

    private void HandleHoverChanged(bool isHover)
    {
        _isHover = isHover;
        RefreshCursor();
    }

    private void HandlePressed(bool isClickable)
    {
        _isPressed = isClickable;
        RefreshCursor();
    }

    private void HandleReleased()
    {
        _isPressed = false;
        RefreshCursor();
    }

    // 모습이 달라졌을 때만 이미지를 바꿈
    private void RefreshCursor()
    {
        ECursorState state = GetState();

        if (_state == state)
        {
            return;
        }

        _state = state;
        Cursor.SetCursor(GetTexture(state), _hotspot, CursorMode.Auto);
    }

    private ECursorState GetState()
    {
        if (_isDragging)
        {
            return ECursorState.Drag;
        }

        if (_isPressed)
        {
            return ECursorState.Pressed;
        }

        return _isHover ? ECursorState.Hover : ECursorState.Default;
    }

    private Texture2D GetTexture(ECursorState state)
    {
        switch (state)
        {
            case ECursorState.Hover:
                return _hoverCursor;

            case ECursorState.Pressed:
                return _pressedCursor;

            case ECursorState.Drag:
                return _dragCursor;

            default:
                return _defaultCursor;
        }
    }
}
