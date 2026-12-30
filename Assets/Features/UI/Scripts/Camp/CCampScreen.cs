using System;
using UnityEngine;

#region 상세 설명
/*
[캠프 구역 화면의 공통 부모]
캠프에서 구역을 누르면 열리는 화면(강화, 편성, 소환, 엘리베이터 등)은 열고 닫는 방식이 모두 같다.
  - 열리면 뒤로가기 목록(CBackKeyStack)에 올라가고, 캠프 구역 목록을 막는다.
  - 닫히면 목록을 다시 풀고, 열기 전에 선택돼 있던 줄로 선택을 돌려 패드 조작이 이어지게 한다.
이 공통 부분을 여기 모으고, 화면마다 다른 내용은 OnOpened / OnClosed를 덮어써서(override) 채운다.

- 구역 목록 줄(CCampSlot)이 이 타입으로 화면을 들고 있다가 허브(CCampHub)가 Open(그 줄)을 부른다.
  그래서 허브는 어떤 화면인지 몰라도 된다. (윤곽선 COutlineView와 같은 갈아 끼우는 구조)
- 닫히면 OnScreenClosed로 "돌아갈 구역 줄"을 알린다. 기본은 연 구역이고, 화면 안에서 다른 구역의 내용으로
  옮겨 갈 수 있는 화면(연구실 ↔ 무기고)은 GetReturnSlot을 덮어써서 지금 내용이 속한 구역을 돌려준다.
- 이 부품이 붙은 오브젝트는 켜 두고, 실제로 보이는 화면은 자식(_screenRoot)을 켜고 끈다.
*/
#endregion
/// <summary>
/// 캠프 구역에서 열리는 전체 화면의 부모 클래스. 열기와 닫기, 캠프 화면 막기를 맡는다. (뒤로가기 등록, 선택 되돌리기는 CUIWindow)
/// 사용 방법
///  - 직접 붙이지 않고 상속한 화면(CCampManageScreen 등)을 붙인다. 구역 줄(CCampSlot)의 _screen에 연결하면 그 구역을 열 때 열린다.
///  - 코드에서는 Open(연 구역 줄) / Close(). 상속한 클래스는 OnOpened / OnClosed에서 화면 내용을 채우고 정리한다.
///  - 닫힐 때 OnScreenClosed(돌아갈 구역 줄)를 알린다. 허브가 받아 그 구역을 고른다.
/// </summary>
public abstract class CCampScreen : CUIWindow
{
    #region 인스펙터
    [SerializeField] private GameObject _screenRoot;   // 실제로 보이는 화면 (처음엔 꺼 둠)
    [Header("열린 동안 막을 캠프 화면 UI (없어도 된다)")]
    [SerializeField] private CUIBlocker _blockWhileOpen;
    [Tooltip("열린 동안 감출 캠프 화면 UI. 없어도 된다")]
    [SerializeField] private CanvasGroup _hideWhileOpen;
    [Header("시설 카메라 전환 (선택)")]
    [SerializeField] private CCampCameraTransition _transition;
    [SerializeField] private CanvasGroup _transitionContent;
    [SerializeField] private CanvasGroup _transitionScreen;
    #endregion

    #region 내부 변수
    private CCampSlot _openSlot;            // 이 화면을 연 구역 줄 (코드에서 바로 열었으면 null)
    #endregion

    #region 프로퍼티
    // 이 화면을 연 구역 줄. 상속한 클래스가 OnOpened에서 읽는다. (null일 수 있음)
    protected CCampSlot OpenSlot => _openSlot;
    protected CanvasGroup TransitionScreen => _transitionScreen;
    protected bool IsTransitioning => _transition != null && _transition.IsMoving;
    #endregion

    #region 이벤트
    // 화면이 닫힌 뒤 (돌아갈 구역 줄, 없으면 null)
    public event Action<CCampSlot> OnScreenClosed;
    #endregion

    #region 이벤트 함수
    protected virtual void Awake()
    {
        #region NullCheck
        if (_screenRoot == null)
        {
            Debug.LogError("[CampScreen] 화면 오브젝트(_screenRoot)가 연결되지 않았습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        _screenRoot.SetActive(false);
    }

    protected virtual void OnDisable()
    {
        if (IsOpen && _transition != null)
        {
            _transition.Cancel();
        }

        Close();
    }
    #endregion

    /// <summary>
    /// 화면을 연다. 이미 열려 있으면 아무것도 하지 않는다.
    /// </summary>
    /// <param name="slot">이 화면을 연 구역 줄 (닫을 때 돌아갈 구역, 화면 내용을 정하는 데도 씀). 없으면 null</param>
    public void Open(CCampSlot slot)
    {
        if (IsOpen || IsTransitioning || !isActiveAndEnabled)
        {
            return;
        }

        OnBeforeOpen();
        _openSlot = slot;

        // 먼저 열림으로 등록 (OnOpened 안에서 IsOpen을 보는 화면이 있음). 첫 선택은 화면을 켠 뒤에 한다.
        OpenWindow(null);
        SetBlocked(true);
        bool isEntering = _transition != null && _transition.TryPlay
        (
            slot, true, _hideWhileOpen, _transitionContent, _transitionScreen, SelectFirstOnOpen
        );
        if (!isEntering)
        {
            SetCampVisible(false);
        }

        // 내용을 먼저 채우고 켜야 CSelectOnEnable이 채워진 버튼을 고름
        OnOpened();
        _screenRoot.SetActive(true);

        // 패드로 바로 조작할 수 있게 처음 고를 UI를 선택 (목록처럼 열 때마다 바뀌는 화면은 상속한 클래스가 정함)
        if (!isEntering)
        {
            SelectFirstOnOpen();
        }
    }

    private void SelectFirstOnOpen()
    {
        SelectNow(GetFirstSelected());
    }

    /// <summary>
    /// 화면을 닫는다. 열려 있지 않으면 아무것도 하지 않는다.
    /// </summary>
    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        if (isActiveAndEnabled && _transition != null)
        {
            if (_transition.IsMoving || _transition.TryPlay
            (
                GetReturnSlot(), false, _hideWhileOpen, _transitionContent, _transitionScreen, FinishClose
            ))
            {
                return;
            }
        }

        FinishClose();
    }

    protected bool TryChangeZone
    (
        CCampSlot target,
        CanvasGroup cover,
        Action changeZone,
        Action onComplete
    )
    {
        return _transition != null && _transition.TryChangeZone(target, _transitionContent, cover, changeZone, onComplete);
    }

    private void FinishClose()
    {
        CCampSlot returnSlot = GetReturnSlot();

        OnClosed();
        _screenRoot.SetActive(false);
        SetBlocked(false);
        SetCampVisible(true);

        // 패드로 계속 조작할 수 있게, 열기 전에 선택돼 있던 UI로 되돌림 (돌아갈 구역은 받는 쪽이 다시 고름)
        CloseWindow(true);
        _openSlot = null;

        OnScreenClosed?.Invoke(returnSlot);
    }

    /// <summary>
    /// 뒤로가기. 기본은 화면을 닫는다. 화면 안에서 한 단계씩 돌아가야 하면 덮어쓴다.
    /// </summary>
    public override bool HandleBack()
    {
        if (!IsOpen)
        {
            return false;
        }

        Close();
        return true;
    }

    // 화면 등록과 카메라 전환 전에 대기 중인 준비 작업을 끝낸다.
    protected virtual void OnBeforeOpen()
    {
    }

    /// <summary>
    /// 화면이 켜지기 직전에 불린다. 화면 내용을 채운다.
    /// </summary>
    protected virtual void OnOpened()
    {
    }

    /// <summary>
    /// 화면이 켜진 뒤 처음 선택할 UI. null이면 선택하지 않는다. (고정된 버튼이면 CSelectOnEnable을 써도 된다)
    /// </summary>
    protected virtual GameObject GetFirstSelected()
    {
        return null;
    }

    /// <summary>
    /// 닫힐 때 돌아갈 구역 줄. 기본은 연 구역. 화면 안에서 다른 구역의 내용으로 옮겨 가는 화면은 덮어쓴다.
    /// </summary>
    protected virtual CCampSlot GetReturnSlot()
    {
        return _openSlot;
    }

    /// <summary>
    /// 화면이 꺼지기 직전에 불린다. 구독 해제 등 정리를 한다.
    /// </summary>
    protected virtual void OnClosed()
    {
    }

    // 화면 뒤로 캠프 화면 UI가 겹쳐 보이지 않게 감춘다
    private void SetCampVisible(bool isVisible)
    {
        if (_hideWhileOpen != null)
        {
            _hideWhileOpen.alpha = isVisible ? 1.0f : 0.0f;
        }
    }

    private void SetBlocked(bool isBlocked)
    {
        if (_blockWhileOpen == null)
        {
            return;
        }

        if (isBlocked)
        {
            _blockWhileOpen.AddBlock(this);
        }
        else
        {
            _blockWhileOpen.RemoveBlock(this);
        }
    }
}
