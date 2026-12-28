using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 마우스가 누를 수 있는 대상 위에 있는지, 눌렀는지, 뗐는지를 C# 이벤트로 알리는 용도
/// 사용 방법
///  - UISystems 프리팹에 하나만 둔다. _pointAction(UI/Point), _clickAction(UI/Click)을 연결한다.
///  - 어디서든 CPointerInputHandler.Instance로 접근해 OnHoverChanged / OnPressed / OnReleased를 구독한다.
/// </summary>
// 구독하는 쪽이 OnEnable에서 바로 Instance를 찾을 수 있게 먼저 깨어난다
[DefaultExecutionOrder(-100)]
public class CPointerInputHandler : MonoBehaviour
{
    #region 싱글톤
    // 값은 Awake에서 넣고, 파괴될 때 OnDestroy에서 비운다.
    public static CPointerInputHandler Instance { get; private set; }
    #endregion

    #region 인스펙터
    [SerializeField] private InputActionReference _pointAction;   // UI/Point
    [SerializeField] private InputActionReference _clickAction;   // UI/Click
    #endregion

    #region 내부 변수
    private readonly List<RaycastResult> _raycastResults = new List<RaycastResult>();
    private PointerEventData _pointerData;      // RaycastAll에 마우스 위치를 넘길 때 씀
    private bool _isHover;
    private bool _isPressed;
    #endregion

    #region 이벤트
    // 누를 수 있는 대상 위로 들어가면 true, 벗어나면 false
    public event Action<bool> OnHoverChanged;
    // 왼쪽 버튼을 누른 순간. 누를 수 있는 대상을 눌렀으면 true
    public event Action<bool> OnPressed;
    // 왼쪽 버튼을 뗀 순간
    public event Action OnReleased;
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
        if (_pointAction == null || _clickAction == null)
        {
            Debug.LogError("[PointerInputHandler] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion
    }

    private void OnEnable()
    {
        _pointAction.action.performed += HandlePointPerformed;
        _clickAction.action.performed += HandleClickPerformed;
    }

    private void OnDisable()
    {
        // 연결이 빠졌거나 중복이라 구독하지 않은 경우
        if (Instance != this || _pointAction == null || _clickAction == null)
        {
            return;
        }

        _pointAction.action.performed -= HandlePointPerformed;
        _clickAction.action.performed -= HandleClickPerformed;
        _isHover = false;
        _isPressed = false;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }
    #endregion

    private void HandlePointPerformed(InputAction.CallbackContext context)
    {
        RefreshHover();
    }

    // UI/Click은 누를 때와 뗄 때 모두 알림이 온다
    private void HandleClickPerformed(InputAction.CallbackContext context)
    {
        bool isPressed = context.ReadValueAsButton();

        if (_isPressed == isPressed)
        {
            return;
        }

        _isPressed = isPressed;

        if (isPressed)
        {
            // 마우스가 멈춘 사이 화면이 바뀌었을 수 있어 누른 순간 다시 확인
            RefreshHover();
            OnPressed?.Invoke(_isHover);
        }
        else
        {
            OnReleased?.Invoke();
        }
    }

    // 마우스 아래를 확인하고, 달라졌을 때만 알림
    private void RefreshHover()
    {
        bool isHover = IsClickable(FindTarget());

        if (_isHover == isHover)
        {
            return;
        }

        _isHover = isHover;
        OnHoverChanged?.Invoke(isHover);
    }

    // 마우스 아래에서 가장 앞에 보이는 오브젝트. 없으면 null
    private GameObject FindTarget()
    {
        EventSystem eventSystem = EventSystem.current;

        if (eventSystem == null)
        {
            return null;
        }

        if (_pointerData == null)
        {
            _pointerData = new PointerEventData(eventSystem);
        }

        _pointerData.position = _pointAction.action.ReadValue<Vector2>();
        eventSystem.RaycastAll(_pointerData, _raycastResults);

        return _raycastResults.Count > 0 ? _raycastResults[0].gameObject : null;
    }

    private bool IsClickable(GameObject target)
    {
        if (target == null)
        {
            return false;
        }

        Selectable selectable = target.GetComponentInParent<Selectable>();

        if (selectable != null)
        {
            return selectable.IsInteractable();
        }

        CHoverZone zone = target.GetComponentInParent<CHoverZone>();
        return zone != null && zone.IsInteractable;
    }
}
