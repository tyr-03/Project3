using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

#region 상세 설명
/*
[왜 Button.onClick을 쓰지 않나]
onClick은 "눌렀다 뗀 순간" 한 번만 알려 줘서 누르고 있는 시간을 알 수 없다.
그래서 EventSystem 인터페이스로 누름(Down) / 뗌(Up) / 벗어남(Exit) / 확인 키(Submit)를 직접 받고,
누르고 있는 시간은 Update에서 잰다. (인터페이스 함수는 반드시 public이어야 한다)
같은 오브젝트의 Button은 선택 표시·색 변화·패드 이동용으로 그대로 쓴다. onClick에는 연결하지 않는다.

- 마우스·터치: 버튼을 누르고 있는 동안. 떼거나 버튼 밖으로 나가면 멈춘다.
- 키보드·패드: 버튼이 선택된 상태에서 확인 키(Enter · A)를 누르고 있는 동안.
- Repeat(반복) 모드: 누르자마자 OnRepeat 한 번, _repeatDelay 뒤부터 반복하며 점점 빨라진다.
- 게이지 그리기는 CHoldGauge가 맡는다. 이 클래스는 시간만 잰다.
- 일시정지 중(timeScale 0)에도 동작하도록 unscaledDeltaTime을 쓴다.
*/
#endregion
/// <summary>
/// 길게 누르는 버튼. Confirm(끝까지 누르면 1번 실행)과 Repeat(누르는 동안 반복 실행) 두 가지 모드가 있다.
/// 사용 방법
///  - 프리팹 UIHoldButton을 쓰거나, Button이 있는 오브젝트에 붙이고 Submit Action(UI/Submit)을 연결한다.
///  - Confirm 모드는 OnHoldCompleted, Repeat 모드는 OnRepeat를 구독한다. (Button.onClick은 쓰지 않는다)
///  - 진행도는 Progress(0~1), 반복을 멈춰야 하면(재화 부족 등) StopHold()를 부른다.
/// </summary>
public class CHoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, ISubmitHandler
{
    #region 인스펙터
    [SerializeField] private EHoldMode _mode = EHoldMode.Confirm;

    [Tooltip("확인 키를 누르고 있는지 확인할 액션 (UI/Submit)")]
    [SerializeField] private InputActionReference _submitAction;

    [Header("확정 모드")]
    [SerializeField] private float _holdTime = 1.2f;            // 이만큼 누르면 실행 (초)

    [Header("반복 모드")]
    [SerializeField] private float _repeatDelay = 0.4f;         // 첫 실행 뒤 반복을 시작하기까지 (초)
    [SerializeField] private float _repeatInterval = 0.15f;     // 처음 반복 간격 (초)
    [SerializeField] private float _minRepeatInterval = 0.05f;  // 가장 빠른 반복 간격 (초)
    [SerializeField] private float _repeatAcceleration = 0.85f; // 반복할 때마다 간격에 곱하는 값 (1보다 작으면 빨라짐)
    #endregion

    #region 내부 변수
    private Button _button;             // 같은 오브젝트의 Button (없어도 동작한다)
    private bool _isHolding;            // 지금 누르고 있는 중인지
    private bool _isSubmitHolding;      // 확인 키로 누르고 있는지 (아니면 마우스·터치)
    private float _holdElapsed;         // 누르고 있은 시간 (확정 모드)
    private float _nextRepeatTime;      // 다음 반복까지 남은 시간 (반복 모드)
    private float _currentInterval;     // 지금 반복 간격 (반복 모드)
    #endregion

    #region 프로퍼티
    // 확정 모드 진행도 (0 ~ 1). 반복 모드는 항상 0
    public float Progress => _isHolding && _mode == EHoldMode.Confirm ? Mathf.Clamp01(_holdElapsed / _holdTime) : 0.0f;
    public bool IsHolding => _isHolding;
    #endregion

    #region 이벤트
    public event Action OnHoldStarted;
    public event Action OnHoldCompleted;
    public event Action OnRepeat;
    // OnHoldStopped: 끝까지 누르기 전에 뗐거나 반복이 끝났을 때 (StopHold 포함)
    public event Action OnHoldStopped;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_submitAction == null)
        {
            Debug.LogError("[HoldButton] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        _button = GetComponent<Button>();
    }

    private void OnDisable()
    {
        // 누르는 중에 창이 닫히면 멈춤
        StopHold();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        // 다른 창으로 전환하면(Alt+Tab) 뗀 것을 놓칠 수 있어 멈춤
        if (!hasFocus)
        {
            StopHold();
        }
    }

    private void Update()
    {
        if (!_isHolding)
        {
            return;
        }

        // 확인 키를 뗐거나 선택에서 벗어나면 멈춤
        if (_isSubmitHolding && (!IsSubmitPressed() || !IsSelected()))
        {
            StopHold();
            return;
        }

        // 버튼이 막히면 멈춤
        if (!CanHold())
        {
            StopHold();
            return;
        }

        if (_mode == EHoldMode.Confirm)
        {
            UpdateConfirm();
        }
        else
        {
            UpdateRepeat();
        }
    }
    #endregion

    /// <summary>
    /// 마우스·터치 누름 (왼쪽 버튼만)
    /// </summary>
    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        BeginHold(false);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!_isSubmitHolding)
        {
            StopHold();
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (!_isSubmitHolding)
        {
            StopHold();
        }
    }

    /// <summary>
    /// 확인 키 누름. 이후 키를 누르고 있는지는 Update에서 확인
    /// </summary>
    public void OnSubmit(BaseEventData eventData)
    {
        BeginHold(true);
    }

    /// <summary>
    /// 누르기를 멈춘다. 반복 모드에서 더 실행할 수 없을 때(재화 부족 등) 직접 부른다.
    /// </summary>
    public void StopHold()
    {
        if (!_isHolding)
        {
            return;
        }

        _isHolding = false;
        _isSubmitHolding = false;
        _holdElapsed = 0.0f;
        OnHoldStopped?.Invoke();
    }

    // 이미 누르는 중이면 무시
    private void BeginHold(bool isSubmit)
    {
        if (_isHolding || !CanHold())
        {
            return;
        }

        _isHolding = true;
        _isSubmitHolding = isSubmit;
        _holdElapsed = 0.0f;
        _currentInterval = _repeatInterval;
        _nextRepeatTime = _repeatDelay;

        OnHoldStarted?.Invoke();

        // 반복 모드는 누르자마자 한 번 실행
        if (_mode == EHoldMode.Repeat)
        {
            OnRepeat?.Invoke();
        }
    }

    private void UpdateConfirm()
    {
        _holdElapsed += Time.unscaledDeltaTime;

        if (_holdElapsed < _holdTime)
        {
            return;
        }

        // 완료는 한 번만 알리고 OnHoldStopped는 부르지 않음
        _isHolding = false;
        _isSubmitHolding = false;
        _holdElapsed = 0.0f;
        OnHoldCompleted?.Invoke();
    }

    private void UpdateRepeat()
    {
        _nextRepeatTime -= Time.unscaledDeltaTime;

        if (_nextRepeatTime > 0.0f)
        {
            return;
        }

        OnRepeat?.Invoke();

        // 갈수록 빠르게, 최소 간격까지
        _currentInterval = Mathf.Max(_minRepeatInterval, _currentInterval * _repeatAcceleration);
        _nextRepeatTime = _currentInterval;
    }

    // 버튼이 없으면 항상 가능
    private bool CanHold()
    {
        return _button == null || _button.IsInteractable();
    }

    // 확인 키에 연결된 키 중 하나라도 눌려 있으면 true
    // (액션 상태만 보면 포커스를 잃어 뗀 것을 놓쳤을 때 눌린 채로 남음)
    private bool IsSubmitPressed()
    {
        var controls = _submitAction.action.controls;

        for (int i = 0; i < controls.Count; i++)
        {
            if (controls[i].IsActuated())
            {
                return true;
            }
        }

        return false;
    }

    private bool IsSelected()
    {
        return EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
    }
}
