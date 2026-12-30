using UnityEngine;
using UnityEngine.EventSystems;

#region 상세 설명
/*
- 열려 있는 동안 맨 위 창(CBackKeyStack)이 되어 아래 화면의 조작을 막는다. 짧게 누른 뒤로가기는 아무 일도 하지 않는다.
  꾹 누르면 건너뛰는 일은 CGuideSkipHold가 맡는다.
- 전투에서는 게임 시간을 멈추고 전투 키를 막는다. 전투 입력 처리기(CCombatInputHandler)는 전투에만 있어 이것으로 구분한다.
- 일시정지 메뉴나 확인 창이 위에 열리면 그동안 스스로 감추고, 닫히면 다시 나온다.
- 선택이 풀리면(마우스로 빈 곳을 누르거나 위 창이 닫힌 뒤) 처음 고른 UI를 다시 고른다.
*/
#endregion
/// <summary>
/// 안내 화면(대사창, 말풍선, 가이드 창)의 부모. 열고 닫기, 멈춤, 감추기를 맡는다.
/// 사용 방법
///  - 상속해서 열 때 OpenGuide, 닫을 때 CloseGuide를 부른다.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public abstract class CGuideWindow : CUIWindow
{
    #region 인스펙터
    [SerializeField] private CGuideSkipHold _skipHold;
    #endregion

    #region 내부 변수
    private CanvasGroup _group;
    private GameObject _firstSelected;
    #endregion

    #region 이벤트 함수
    protected virtual void Awake()
    {
        _group = GetComponent<CanvasGroup>();
        SetShown(false);

        #region NullCheck
        if (_skipHold == null)
        {
            Debug.LogError("[GuideWindow] 인스펙터에 연결되지 않은 참조가 있습니다: " + name, this);
            enabled = false;
        }
        #endregion
    }

    protected virtual void OnDisable()
    {
        CloseGuide();
    }

    protected virtual void Update()
    {
        if (!IsOpen)
        {
            return;
        }

        bool isTop = CBackKeyStack.IsTop(this);
        SetShown(isTop);

        if (isTop && EventSystem.current != null && !CUISelection.CanSelect(EventSystem.current.currentSelectedGameObject))
        {
            SelectNow(_firstSelected);
        }
    }
    #endregion

    // 안내는 눌러서 닫지 않는다. 아래 창으로 넘어가지 않게 받기만 한다
    public override bool HandleBack()
    {
        return IsOpen;
    }

    /// <summary>
    /// 창을 열고 맨 위 창으로 올린다.
    /// </summary>
    /// <param name="firstSelected">확인 입력을 받을 UI</param>
    /// <param name="blocksKeys">전투 키를 막을지</param>
    protected void OpenGuide(GameObject firstSelected, bool blocksKeys)
    {
        _firstSelected = firstSelected;
        SetShown(true);
        OpenWindow(firstSelected);
        _skipHold.Show(this);

        if (CCombatInputHandler.Instance == null)
        {
            return;
        }

        CCombatTimeScale.AddPause(this);

        if (blocksKeys)
        {
            CCombatInputHandler.Instance.AddInputBlock(this);
        }
    }

    protected void CloseGuide()
    {
        if (!IsOpen)
        {
            return;
        }

        SetShown(false);
        _skipHold.Hide(this);
        // 다른 창이 이미 위에 열렸으면 그 창이 고른 것을 그대로 둠
        CloseWindow(CBackKeyStack.IsTop(this));
        CCombatTimeScale.RemovePause(this);

        if (CCombatInputHandler.Instance != null)
        {
            CCombatInputHandler.Instance.RemoveInputBlock(this);
        }
    }

    protected void SetShown(bool isShown)
    {
        _group.alpha = isShown ? 1f : 0f;
        _group.interactable = isShown;
        _group.blocksRaycasts = isShown;
    }
}
