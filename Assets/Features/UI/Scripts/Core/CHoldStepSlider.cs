using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

#region 상세 설명
/*
기본 Slider도 방향키로 값이 바뀌지만, 누르고 있으면 같은 빠르기로만 반복된다. (입력 모듈의 반복 간격)
레벨이 수십 단계일 때도 빨리 올릴 수 있게 "누르고 있으면 점점 빠르게"를 직접 한다.

- 왼쪽, 오른쪽 이동(OnMove)은 기본 처리를 막고 한 칸만 움직인 뒤, 누르고 있는 동안 Update에서 반복한다.
  반복 간격은 CHoldButton의 반복 모드와 같은 방식이다. (처음 잠깐 쉬고, 반복할 때마다 간격에 _repeatAcceleration을 곱함)
- 누르고 있는지는 UI/Navigate 액션 값으로 본다. (입력 모듈이 보내는 반복 OnMove는 무시)
- 위, 아래 이동은 기본 처리 그대로라 다른 버튼으로 옮겨 갈 수 있다.
- 슬라이더가 선택된 채 확인 입력(Submit)을 누르면 OnSubmitted로 알린다. (예: 레벨업 창에서 바로 강화)
- 마우스로 손잡이를 끄는 것은 기본 Slider 그대로다.
- 일시정지 중(timeScale 0)에도 동작하도록 unscaledDeltaTime을 쓴다.
*/
#endregion
/// <summary>
/// 방향키, 스틱을 누르고 있으면 점점 빠르게 한 칸씩 움직이는 슬라이더 (정수 값용)
/// 사용 방법
///  - Slider 대신 이 컴포넌트를 붙이고, 인스펙터는 Slider와 같게 채운 뒤 _navigateAction에 UI/Navigate를 연결한다.
///  - 값은 Slider처럼 value / onValueChanged로 쓴다. 확인 키는 OnSubmitted를 구독한다.
/// </summary>
public class CHoldStepSlider : Slider, ISubmitHandler
{
    #region 상수
    private const float StickDeadZone = 0.5f;   // 스틱을 이만큼 넘게 밀어야 누른 것으로 봄
    #endregion

    #region 인스펙터
    [Header("누르고 있을 때 반복")]
    [Tooltip("누르고 있는지 확인할 액션 (UI/Navigate)")]
    [SerializeField] private InputActionReference _navigateAction;
    [SerializeField] private float _repeatDelay = 0.35f;        // 첫 칸 뒤 반복을 시작하기까지 (초)
    [SerializeField] private float _repeatInterval = 0.12f;     // 처음 반복 간격 (초)
    [SerializeField] private float _minRepeatInterval = 0.02f;  // 가장 빠른 반복 간격 (초)
    [SerializeField] private float _repeatAcceleration = 0.85f; // 반복할 때마다 간격에 곱하는 값 (1보다 작으면 빨라짐)
    #endregion

    #region 내부 변수
    private int _holdDirection;         // 누르고 있는 방향 (오른쪽 1, 왼쪽 -1, 없음 0)
    private float _nextRepeatTime;      // 다음 반복까지 남은 시간
    private float _currentInterval;     // 지금 반복 간격
    #endregion

    #region 이벤트
    // 슬라이더가 선택된 채 확인 키를 눌렀을 때
    public event Action OnSubmitted;
    #endregion

    #region 이벤트 함수
    protected override void OnDisable()
    {
        base.OnDisable();
        _holdDirection = 0;
    }

    protected override void Update()
    {
        base.Update();

        if (_holdDirection == 0)
        {
            return;
        }

        // 뗐거나, 선택이 다른 곳으로 가면 멈춤
        if (!IsHeld(_holdDirection) || !IsSelected())
        {
            _holdDirection = 0;
            return;
        }

        _nextRepeatTime -= Time.unscaledDeltaTime;

        if (_nextRepeatTime > 0.0f)
        {
            return;
        }

        Step(_holdDirection);

        // 갈수록 빠르게, 최소 간격까지
        _currentInterval = Mathf.Max(_minRepeatInterval, _currentInterval * _repeatAcceleration);
        _nextRepeatTime = _currentInterval;
    }
    #endregion

    /// <summary>
    /// 방향 입력. 왼쪽, 오른쪽은 직접 처리하고(누르자마자 한 칸 + 반복 시작), 위와 아래는 기본 이동
    /// </summary>
    public override void OnMove(AxisEventData eventData)
    {
        if (!IsActive() || !IsInteractable()
            || (eventData.moveDir != MoveDirection.Left && eventData.moveDir != MoveDirection.Right))
        {
            base.OnMove(eventData);
            return;
        }

        int direction = eventData.moveDir == MoveDirection.Right ? 1 : -1;

        // 같은 방향을 누르고 있는 중이면 입력 모듈의 반복은 무시 (반복은 Update가 함)
        if (direction == _holdDirection)
        {
            return;
        }

        _holdDirection = direction;
        _currentInterval = _repeatInterval;
        _nextRepeatTime = _repeatDelay;
        Step(direction);
    }

    public void OnSubmit(BaseEventData eventData)
    {
        OnSubmitted?.Invoke();
    }

    /// <summary>
    /// 한 칸 움직인다. (끝이면 그대로. value가 범위 안으로 맞추고 onValueChanged를 부름)
    /// </summary>
    /// <param name="direction">오른쪽(늘림) 1, 왼쪽(줄임) -1</param>
    public void Step(int direction)
    {
        value += direction;
    }

    // 그 방향으로 아직 누르고 있는지 (액션이 없으면 반복 없이 한 칸씩만)
    private bool IsHeld(int direction)
    {
        if (_navigateAction == null || _navigateAction.action == null)
        {
            return false;
        }

        float x = _navigateAction.action.ReadValue<Vector2>().x;
        return direction > 0 ? x > StickDeadZone : x < -StickDeadZone;
    }

    private bool IsSelected()
    {
        return EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
    }
}
