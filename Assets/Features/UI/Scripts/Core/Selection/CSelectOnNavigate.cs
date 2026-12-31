using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 선택이 비어 있을 때 이동, 확인 입력이 오면 맨 위 창에서 UI 하나를 골라, 키보드와 패드 조작이 끊기지 않게 한다.
/// 사용 방법
///  - UISystems 프리팹에 하나만 둔다. _navigateAction(UI/Navigate), _submitAction(UI/Submit)을 연결한다.
///  - 창 쪽은 따로 할 일이 없다. (CBackKeyStack에 Push/Remove만 하면 됨)
///  - 마우스 강조와 맞추려면 강조가 바뀔 때 CSelectOnNavigate.SetPreferred(강조된 UI)를 부른다. (예: CCampHub)
///  - 열린 창이 없을 때 고를 UI가 있는 장면은 CSelectOnNavigate.SetBaseFallbacks(...)로 등록한다. (예: CCampHub)
/// </summary>
public class CSelectOnNavigate : MonoBehaviour
{
    #region 상수
    // 스틱이 이만큼 이상 기울었을 때만 이동 입력으로 봄 (손을 뗄 때의 작은 값 무시)
    private const float NavigateThreshold = 0.5f;
    #endregion

    #region 인스펙터
    [SerializeField] private InputActionReference _navigateAction;   // UI/Navigate
    [SerializeField] private InputActionReference _submitAction;     // UI/Submit
    #endregion

    #region 내부 변수
    // 장면 쪽에서 알려 주는 값은 static으로 받는다 (UISystems가 늦게 생겨도 값이 남도록)
    private static GameObject _preferred;           // 지금 강조 중인 UI (마우스 올림 등)
    private static Selectable[] _baseFallbacks;     // 장면이 등록한 기본 UI

    // 창마다 마지막으로 선택했던 UI. 열린 창이 없을 때는 _baseLast
    private readonly Dictionary<IBackHandler, GameObject> _lastByWindow = new Dictionary<IBackHandler, GameObject>();
    private GameObject _baseLast;
    private bool _isPending;            // 이번 프레임에 선택을 잡아야 하는지

    // 창 밖이라 이동 후보에서 뺀 UI와 원래 이동 방식 (되돌릴 때 씀)
    private readonly Dictionary<Selectable, Navigation.Mode> _excluded = new Dictionary<Selectable, Navigation.Mode>();
    private readonly List<Selectable> _restoreBuffer = new List<Selectable>();
    private readonly List<IBackHandler> _forgetBuffer = new List<IBackHandler>();
    private Selectable[] _selectableBuffer = new Selectable[64];
    private IBackHandler _excludedFor;  // 지금 뺀 기준이 된 창 (바뀌면 다시 계산)
    #endregion

    #region 이벤트 함수
    // 게임 시작 때 static 값 비우기 (에디터에서 도메인 리로드를 꺼도 이전 값이 남지 않게)
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Init()
    {
        _preferred = null;
        _baseFallbacks = null;
    }

    private void Awake()
    {
        #region NullCheck
        if (_navigateAction == null || _submitAction == null)
        {
            Debug.LogError("[SelectOnNavigate] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion
    }

    private void OnEnable()
    {
        _navigateAction.action.performed += HandleNavigatePerformed;
        _submitAction.action.performed += HandleSubmitPerformed;
        SceneManager.sceneUnloaded += HandleSceneUnloaded;
    }

    private void OnDisable()
    {
        _navigateAction.action.performed -= HandleNavigatePerformed;
        _submitAction.action.performed -= HandleSubmitPerformed;
        SceneManager.sceneUnloaded -= HandleSceneUnloaded;
        _isPending = false;
        RestoreAll();
    }

    private void LateUpdate()
    {
        if (EventSystem.current == null)
        {
            return;
        }

        IBackHandler top = CBackKeyStack.Top;
        Transform scope = GetScope(top);

        // 맨 위 창이 바뀌었으면 창 밖 UI를 다시 뺀다 (닫혀서 창이 없으면 모두 되돌림)
        if (top != _excludedFor)
        {
            ExcludeOutsideWindow(top, scope);
        }
        GameObject selected = EventSystem.current.currentSelectedGameObject;

        // 선택된 UI가 꺼졌거나(눌러서 사라진 × 버튼 등) 누를 수 없게 됐으면 선택이 없는 것으로 본다.
        // (Unity는 꺼진 오브젝트도 선택된 채로 두어, 그대로면 방향키가 계속 버려진다)
        if (selected != null && !CanSelect(selected, null))
        {
            selected = null;
        }

        // 선택이 맨 위 창 밖으로 나갔으면(길게 눌러 반복 이동한 경우 등) 창 안으로 되돌림
        if (selected != null && scope != null && !selected.transform.IsChildOf(scope))
        {
            GameObject back = FindTarget(top, scope);

            if (back != null)
            {
                EventSystem.current.SetSelectedGameObject(back);
            }

            _isPending = false;
            return;
        }

        // 선택이 있으면 지금 창의 "마지막 선택"으로 기억
        if (selected != null)
        {
            Remember(top, scope, selected);
        }

        if (!_isPending)
        {
            return;
        }

        _isPending = false;

        // 이미 선택이 있으면 할 일 없음 (입력 모듈이 이번 입력을 처리함)
        if (selected != null)
        {
            return;
        }

        GameObject target = FindTarget(top, scope);

        if (target != null)
        {
            EventSystem.current.SetSelectedGameObject(target);
        }
    }
    #endregion

    /// <summary>
    /// 씬이 내려가면 함께 지워진 창의 "마지막 선택" 기억을 버린다.
    /// 이 오브젝트는 씬이 바뀌어도 남으므로, 지우지 않으면 씬을 오갈 때마다 기억이 쌓인다.
    /// </summary>
    private void HandleSceneUnloaded(Scene scene)
    {
        _forgetBuffer.Clear();

        foreach (KeyValuePair<IBackHandler, GameObject> pair in _lastByWindow)
        {
            // 창은 모두 MonoBehaviour. 지워진 창은 Unity에서 null로 보인다.
            MonoBehaviour window = pair.Key as MonoBehaviour;

            if (window == null)
            {
                _forgetBuffer.Add(pair.Key);
            }
        }

        for (int i = 0; i < _forgetBuffer.Count; i++)
        {
            _lastByWindow.Remove(_forgetBuffer[i]);
        }

        _forgetBuffer.Clear();
    }

    /// <summary>
    /// 지금 강조 중인 UI를 알려 준다. 선택을 잡을 때 가장 먼저 고른다. 강조가 꺼지면 null.
    /// </summary>
    /// <param name="preferred">강조 중인 UI (마우스를 올려 둔 줄 등)</param>
    public static void SetPreferred(GameObject preferred)
    {
        _preferred = preferred;
    }

    /// <summary>
    /// 장면의 기본 UI를 등록한다. 열린 창이 없을 때, 또는 기억한 선택이 없을 때 앞에서부터 고른다.
    /// 장면을 떠날 때(OnDisable 등) null로 지운다.
    /// </summary>
    /// <param name="fallbacks">고를 UI 순서 (예: 엘리베이터 줄, 게임 설정 줄, 펴기 버튼)</param>
    public static void SetBaseFallbacks(Selectable[] fallbacks)
    {
        _baseFallbacks = fallbacks;
    }

    private void HandleNavigatePerformed(InputAction.CallbackContext context)
    {
        Vector2 move = context.ReadValue<Vector2>();

        // 스틱을 놓을 때 들어오는 작은 값은 무시
        if (move.sqrMagnitude < NavigateThreshold * NavigateThreshold)
        {
            return;
        }

        _isPending = true;

        // 입력 모듈이 이동을 처리하기 전에 오는 알림이라, 그 사이 새로 생긴 창 밖 UI도 여기서 뺀다
        IBackHandler top = CBackKeyStack.Top;
        ExcludeOutsideWindow(top, GetScope(top));
        BlockMoveOutOfWindow(move);
    }

    /// <summary>
    /// 맨 위 창 밖의 UI를 이동 후보에서 뺀다. (이동 방식을 None으로 바꾸고 원래 값을 기억)
    /// 창 안으로 들어온 UI, 창이 없어진 경우는 원래대로 되돌린다.
    /// </summary>
    private void ExcludeOutsideWindow(IBackHandler top, Transform scope)
    {
        _excludedFor = top;

        // 열린 창이 없으면(캠프 목록이 접힘, 전투 중) 모두 되돌림
        if (scope == null)
        {
            RestoreAll();
            return;
        }

        // 창 안에 들어온 것(또는 사라진 것)은 되돌림
        _restoreBuffer.Clear();

        foreach (KeyValuePair<Selectable, Navigation.Mode> pair in _excluded)
        {
            if (pair.Key == null || pair.Key.transform.IsChildOf(scope))
            {
                _restoreBuffer.Add(pair.Key);
            }
        }

        for (int i = 0; i < _restoreBuffer.Count; i++)
        {
            Restore(_restoreBuffer[i]);
        }

        // 지금 켜져 있는 모든 UI 중 창 밖인 것을 뺌
        int count = Selectable.allSelectableCount;

        if (_selectableBuffer.Length < count)
        {
            _selectableBuffer = new Selectable[count * 2];
        }

        count = Selectable.AllSelectablesNoAlloc(_selectableBuffer);

        for (int i = 0; i < count; i++)
        {
            Selectable selectable = _selectableBuffer[i];

            if (selectable == null || selectable.transform.IsChildOf(scope))
            {
                continue;
            }

            Navigation navigation = selectable.navigation;

            // 이미 None (원래 None이었거나 이미 뺀 것)
            if (navigation.mode == Navigation.Mode.None)
            {
                continue;
            }

            // 뺀 뒤에 다른 코드가 이동 방식을 다시 정했으면, 그 값을 원래 값으로 새로 기억하고 다시 뺌
            _excluded[selectable] = navigation.mode;
            navigation.mode = Navigation.Mode.None;
            selectable.navigation = navigation;
        }

        Array.Clear(_selectableBuffer, 0, count);
    }

    // 뺐던 UI를 모두 원래 이동 방식으로
    private void RestoreAll()
    {
        _restoreBuffer.Clear();
        _restoreBuffer.AddRange(_excluded.Keys);

        for (int i = 0; i < _restoreBuffer.Count; i++)
        {
            Restore(_restoreBuffer[i]);
        }

        _excluded.Clear();
        _excludedFor = null;
    }

    private void Restore(Selectable selectable)
    {
        Navigation.Mode mode;

        if (selectable != null && _excluded.TryGetValue(selectable, out mode))
        {
            Navigation navigation = selectable.navigation;
            navigation.mode = mode;
            selectable.navigation = navigation;
        }

        _excluded.Remove(selectable);
    }

    /// <summary>
    /// 이번 이동이 맨 위 창 밖(아래에 깔린 화면의 버튼)으로 나가려 하면 막는다.
    /// Unity의 자동 이동은 화면에 보이는 모든 버튼 중 가까운 것을 고르기 때문에, 위에 뜬 창에서 아래 화면으로 빠져나갈 수 있다.
    /// 이 알림은 입력 모듈이 이동을 처리하기 전에 오므로, 여기서 선택을 잠시 비우면 이동이 일어나지 않고
    /// LateUpdate에서 같은 창의 마지막 선택으로 다시 잡힌다. (아래 화면 버튼의 선택 처리가 실행되지 않게)
    /// </summary>
    private void BlockMoveOutOfWindow(Vector2 move)
    {
        Transform scope = GetScope(CBackKeyStack.Top);

        if (scope == null || EventSystem.current == null)
        {
            return;
        }

        GameObject selected = EventSystem.current.currentSelectedGameObject;
        Selectable current = selected != null ? selected.GetComponent<Selectable>() : null;

        if (current == null || !current.transform.IsChildOf(scope))
        {
            return;
        }

        // 입력 모듈처럼 더 크게 기운 쪽(가로/세로)으로 다음 UI를 찾음
        Selectable next;

        if (Mathf.Abs(move.x) > Mathf.Abs(move.y))
        {
            next = move.x > 0.0f ? current.FindSelectableOnRight() : current.FindSelectableOnLeft();
        }
        else
        {
            next = move.y > 0.0f ? current.FindSelectableOnUp() : current.FindSelectableOnDown();
        }

        if (next != null && !next.transform.IsChildOf(scope))
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    private void HandleSubmitPerformed(InputAction.CallbackContext context)
    {
        _isPending = true;
    }

    /// <summary>
    /// 창의 범위(자식에서 고를 루트). 열린 창이 없거나 창이 오브젝트가 아니면 null
    /// </summary>
    private Transform GetScope(IBackHandler top)
    {
        // 창은 모두 MonoBehaviour라 그 오브젝트가 범위
        MonoBehaviour window = top as MonoBehaviour;
        return window != null ? window.transform : null;
    }

    /// <summary>
    /// 지금 창의 마지막 선택으로 기억한다. 창 밖의 UI면 기억하지 않는다.
    /// </summary>
    private void Remember(IBackHandler top, Transform scope, GameObject selected)
    {
        if (top == null)
        {
            _baseLast = selected;
            return;
        }

        if (scope != null && selected.transform.IsChildOf(scope))
        {
            _lastByWindow[top] = selected;
        }
    }

    /// <summary>
    /// 고를 UI를 정한다. 강조 중인 UI → 이 창의 마지막 선택 → 장면 기본 UI → 창 안의 첫 UI
    /// </summary>
    private GameObject FindTarget(IBackHandler top, Transform scope)
    {
        if (CanSelect(_preferred, scope))
        {
            return _preferred;
        }

        GameObject last = _baseLast;

        if (top != null)
        {
            _lastByWindow.TryGetValue(top, out last);
        }

        if (CanSelect(last, scope))
        {
            return last;
        }

        if (_baseFallbacks != null)
        {
            for (int i = 0; i < _baseFallbacks.Length; i++)
            {
                if (_baseFallbacks[i] != null && CanSelect(_baseFallbacks[i].gameObject, scope))
                {
                    return _baseFallbacks[i].gameObject;
                }
            }
        }

        // 열린 창이 없으면 장면 전체를 뒤지지 않음 (전투 HUD 등 엉뚱한 UI가 잡히지 않게)
        if (scope == null)
        {
            return null;
        }

        // Hierarchy 위에서 아래 순서 (꺼진 오브젝트는 빠짐)
        Selectable[] selectables = scope.GetComponentsInChildren<Selectable>();

        for (int i = 0; i < selectables.Length; i++)
        {
            if (CanSelect(selectables[i].gameObject, scope))
            {
                return selectables[i].gameObject;
            }
        }

        return null;
    }

    /// <summary>
    /// 지금 고를 수 있는 UI인지 확인한다. (존재, 켜짐, 눌릴 수 있음, 범위 안)
    /// 범위가 null이면(열린 창 없음) 범위 확인은 하지 않는다.
    /// </summary>
    private bool CanSelect(GameObject target, Transform scope)
    {
        if (target == null || !target.activeInHierarchy)
        {
            return false;
        }

        if (scope != null && !target.transform.IsChildOf(scope))
        {
            return false;
        }

        Selectable selectable = target.GetComponent<Selectable>();

        // IsInteractable: 자기 interactable과 부모 CanvasGroup(접힌 목록, 숨긴 창 등)을 함께 확인
        return selectable != null && selectable.IsInteractable();
    }
}
