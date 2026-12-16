using UnityEngine;

#region 상세 설명
/*
[캠프 구역 화면의 공통 부모]
캠프에서 구역을 누르면 열리는 화면(강화, 나중에 가챠·편성 등)은 열고 닫는 방식이 모두 같다.
  - 열리면 뒤로가기 목록(CBackKeyStack)에 올라가고, 캠프 구역 목록을 막는다.
  - 닫히면 목록을 다시 풀고, 열기 전에 선택돼 있던 줄로 선택을 돌려 패드 조작이 이어지게 한다.
이 공통 부분을 여기 모으고, 화면마다 다른 내용은 OnOpened / OnClosed를 덮어써서(override) 채운다.

- 구역 목록 줄(CCampSlot)이 이 타입으로 화면을 들고 있다가 허브(CCampHub)가 Open()을 부른다.
  그래서 허브는 어떤 화면인지 몰라도 된다. (윤곽선 COutlineView와 같은 갈아 끼우는 구조)
- 이 부품이 붙은 오브젝트는 켜 두고, 실제로 보이는 화면은 자식(_screenRoot)을 켜고 끈다.
*/
#endregion
/// <summary>
/// 캠프 구역에서 열리는 전체 화면의 부모 클래스. 열기·닫기, 캠프 화면 막기를 맡는다. (뒤로가기 등록·선택 되돌리기는 CUIWindow)
/// 사용 방법
///  - 직접 붙이지 않고 상속한 화면(CCampManageScreen 등)을 붙인다. 구역 줄(CCampSlot)의 _screen에 연결하면 그 구역을 열 때 열린다.
///  - 코드에서는 Open() / Close(). 상속한 클래스는 OnOpened / OnClosed에서 화면 내용을 채우고 정리한다.
/// </summary>
public abstract class CCampScreen : CUIWindow
{
    #region 인스펙터
    [SerializeField] private GameObject _screenRoot;   // 실제로 보이는 화면 (처음엔 꺼 둠)
    [Header("열린 동안 막을 캠프 화면 UI (없어도 된다)")]
    [SerializeField] private CUIBlocker _blockWhileOpen;
    #endregion

    #region 내부 변수
    private int _openPage;                  // Open(page)로 받은 처음 파트 번호
    #endregion

    #region 프로퍼티
    // Open(page)로 받은 처음 파트 번호. 상속한 클래스가 OnOpened에서 읽는다.
    protected int OpenPage => _openPage;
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
        Close();
    }
    #endregion

    /// <summary>
    /// 화면을 연다. 이미 열려 있으면 아무것도 하지 않는다.
    /// </summary>
    public void Open()
    {
        Open(0);
    }

    /// <summary>
    /// 화면을 page번째 파트로 연다. (강화·편성처럼 한 화면 안에 파트가 여러 개인 화면용, 파트가 없는 화면은 무시)
    /// 이미 열려 있으면 아무것도 하지 않는다.
    /// </summary>
    /// <param name="page">처음 보여 줄 파트 번호 (0부터)</param>
    public void Open(int page)
    {
        if (IsOpen || !isActiveAndEnabled)
        {
            return;
        }

        _openPage = page;

        // 먼저 열림으로 등록 (OnOpened 안에서 IsOpen을 보는 화면이 있음). 첫 선택은 화면을 켠 뒤에 한다.
        OpenWindow(null);
        SetBlocked(true);

        // 내용을 먼저 채우고 켜야 CSelectOnEnable이 채워진 버튼을 고름
        OnOpened();
        _screenRoot.SetActive(true);

        // 패드로 바로 조작할 수 있게 처음 고를 UI를 선택 (목록처럼 열 때마다 바뀌는 화면은 상속한 클래스가 정함)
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

        OnClosed();
        _screenRoot.SetActive(false);
        SetBlocked(false);

        // 패드로 계속 조작할 수 있게, 열기 전에 선택돼 있던 UI로 되돌림
        CloseWindow(true);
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
    /// 화면이 꺼지기 직전에 불린다. 구독 해제 등 정리를 한다.
    /// </summary>
    protected virtual void OnClosed()
    {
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
