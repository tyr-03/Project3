using System;
using UnityEngine;

#region 상세 설명
/*
- 건너뛰기 버튼(CHoldButton)을 마우스로 끝까지 누르거나, 뒤로가기(키보드, 패드)를 같은 시간 동안 누르고 있으면 알린다.
  뒤로가기로 누른 정도는 게이지(CHoldGauge)의 ExternalProgress로 넘겨 같은 칸에 그린다.
- 창이 열리기 전부터 누르고 있던 뒤로가기는 세지 않는다. 한 번 뗀 뒤 다시 눌러야 한다.
- 안내 창이 맨 위에 있을 때만 보이고 누를 수 있다. 일시정지 메뉴가 위에 열리면 감춘다.
*/
#endregion
/// <summary>
/// 안내를 건너뛰는 버튼. 버튼이나 뒤로가기를 꾹 누르면 건너뛴다.
/// 사용 방법
///  - 안내 창이 열릴 때 Show(this), 닫힐 때 Hide(this)를 부른다. 다 누르면 OnCompleted가 온다.
///  - 누르는 시간은 CHoldButton의 Hold Time에서 정한다.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class CGuideSkipHold : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private CHoldButton _holdButton;
    [SerializeField] private CHoldGauge _holdGauge;
    #endregion

    #region 내부 변수
    private CanvasGroup _group;
    private CUIWindow _window;      // 지금 열린 안내 창 (없으면 null)
    private bool _isReleased;       // 창이 열린 뒤 뒤로가기를 한 번이라도 뗀 상태였는지
    private float _heldSeconds;     // 뒤로가기를 누르고 있은 시간
    #endregion

    #region 이벤트
    public event Action OnCompleted;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        _group = GetComponent<CanvasGroup>();
        SetShown(false);

        #region NullCheck
        if (_holdButton == null || _holdGauge == null)
        {
            Debug.LogError("[GuideSkipHold] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        _holdButton.OnHoldCompleted += Complete;
    }

    private void Update()
    {
        bool isActive = _window != null && CBackKeyStack.IsTop(_window);
        SetShown(isActive);

        bool isHeld = CMenuInputHandler.Instance != null && CMenuInputHandler.Instance.IsBackHeld;

        if (!isHeld)
        {
            _isReleased = true;
        }

        _heldSeconds = isActive && isHeld && _isReleased ? _heldSeconds + Time.unscaledDeltaTime : 0f;
        _holdGauge.ExternalProgress = _heldSeconds / _holdButton.HoldTime;

        if (_heldSeconds >= _holdButton.HoldTime)
        {
            Complete();
        }
    }
    #endregion

    public void Show(CUIWindow window)
    {
        _window = window;
        _isReleased = false;
        // 앞 창에서 누르던 것은 이어서 세지 않음
        _holdButton.StopHold();
    }

    public void Hide(CUIWindow window)
    {
        if (_window == window)
        {
            _window = null;
        }
    }

    private void Complete()
    {
        _heldSeconds = 0f;
        _isReleased = false;
        OnCompleted?.Invoke();
    }

    private void SetShown(bool isShown)
    {
        _group.alpha = isShown ? 1f : 0f;
        _group.interactable = isShown;
        _group.blocksRaycasts = isShown;
    }
}
