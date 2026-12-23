using System;
using System.Threading;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Cysharp.Threading.Tasks;

#region 상세 설명
/*
[접었다 펴는 원리]
줄들(_items)은 항상 그대로 있고, 그 위의 창(_viewport)의 높이만 0 ↔ 줄 전체 높이로 바꾼다.
창에는 RectMask2D가 있어 창 밖으로 나간 줄은 잘려 보이지 않는다.
창 높이는 LayoutElement.preferredHeight로 정하므로, 부모의 VerticalLayoutGroup이 토글 버튼을 창 바로 아래로 따라 붙인다.

- 높이 변화는 UniTask로 _foldTime 동안 부드럽게 바꾼다. 도중에 다시 누르면 이전 흐름을 끊고 지금 높이에서 이어서 간다.
  같은 시간 동안 줄들의 투명도(CanvasGroup.alpha)와 화살표 각도도 함께 바꿔, 접힐 때 줄이 흐려지며 들어가고 화살표가 돌아간다.
- 접힌 동안에는 CanvasGroup으로 줄들을 막는다. 막지 않으면 패드 방향키가 숨은 줄로 들어간다.
  접을 때 숨는 줄이 선택돼 있었으면 선택을 토글 버튼으로 옮긴다.
- 펼친 상태에서 줄이 추가·제거되면(구역 해금) 창 높이를 매 프레임 줄 전체 높이에 맞춘다.

캠프에서는 메뉴 입력(Menu/Pause)이 이 목록을 접고 편다. 전투에서 같은 키가 일시정지 창을 여는 것과 같은 자리다.
- 키로 펼치면 줄 하나를 바로 선택해 방향 입력으로 곧장 움직일 수 있게 한다. (마지막으로 골랐던 줄, 없으면 첫 줄)
- 펼친 동안 뒤로가기 목록(CBackKeyStack)에 올라가 뒤로가기로 접힌다.
- 다른 창(강화 화면, 캠프 메뉴 등)이 위에 떠 있으면 메뉴 키를 무시한다. 그 창을 닫은 뒤에 쓴다.
*/
#endregion
/// <summary>
/// 화살표 버튼이나 메뉴 키로 접었다 펴는 세로 목록 (캠프 왼쪽 구역 목록)
/// 사용 방법
///  - 목록 루트에 붙이고 창(RectMask2D + LayoutElement + CanvasGroup), 줄 부모(VerticalLayoutGroup), 토글 버튼, 화살표를 연결한다.
///  - 코드에서는 SetExpanded(true/false)나 Toggle()로 접고 편다. 메뉴 키는 CMenuInputHandler.OnPause를 스스로 구독한다.
/// </summary>
public class CSideMenu : CUIWindow
{
    #region 인스펙터
    [SerializeField] private LayoutElement _viewport;       // 높이가 바뀌는 창 (RectMask2D 필요)
    [SerializeField] private CanvasGroup _viewportGroup;    // 접힌 동안 줄들을 막음
    [SerializeField] private RectTransform _items;          // 줄들의 부모 (VerticalLayoutGroup)
    [SerializeField] private Button _toggleButton;
    [SerializeField] private RectTransform _arrow;          // 펼치면 위(접기), 접으면 아래(펴기)를 가리킴

    [SerializeField, Range(0.05f, 1.0f)] private float _foldTime = 0.2f;
    [SerializeField] private bool _startExpanded = true;
    #endregion

    #region 상수
    private const float ExpandedAngle = 0.0f;       // 펼친 상태: 화살표 위(접기)
    private const float CollapsedAngle = 180.0f;    // 접힌 상태: 화살표 아래(펴기)
    #endregion

    #region 내부 변수
    private bool _isExpanded;
    private bool _isAnimating;
    private bool _isStarted;            // Start가 불렸는지 (켜질 때 모양 맞추기용)
    private GameObject _lastSelectedRow; // 마지막으로 골랐던 줄 (키로 펼칠 때 여기로 돌아감)
    private CancellationTokenSource _foldCts;
    #endregion

    #region 프로퍼티
    public bool IsExpanded => _isExpanded;
    #endregion

    #region 이벤트
    // 접힘·펼침이 바뀔 때 (true = 펼침)
    public event Action<bool> OnExpandedChanged;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_viewport == null || _viewportGroup == null || _items == null || _toggleButton == null || _arrow == null)
        {
            Debug.LogError("[SideMenu] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        _toggleButton.onClick.AddListener(OnClickToggle);
    }

    private void Start()
    {
        // 처음 상태는 애니메이션 없이 바로 맞춤
        _isExpanded = _startExpanded;
        ApplyState();
        SetFoldAmount(_isExpanded ? 1.0f : 0.0f, GetItemsHeight());
        // 처음 상태도 알림 (접기 버튼 모습 등이 따라오도록)
        OnExpandedChanged?.Invoke(_isExpanded);

        _isStarted = true;
    }

    private void OnEnable()
    {
        // 입력 처리기는 실행 순서가 앞서 있어 OnEnable에서 바로 구독할 수 있다
        SubscribeInput();

        if (_isStarted)
        {
            ApplyState();
        }
    }

    private void LateUpdate()
    {
        // 펼친 상태에서 줄이 늘거나 줄면 창 높이를 따라 맞춤
        if (_isExpanded && !_isAnimating)
        {
            _viewport.preferredHeight = GetItemsHeight();
        }

        // 지금 선택이 목록 줄이면 기억 (키로 다시 펼칠 때 돌아올 자리)
        if (EventSystem.current != null)
        {
            GameObject selected = EventSystem.current.currentSelectedGameObject;

            if (selected != null && selected.transform.IsChildOf(_items))
            {
                _lastSelectedRow = selected;
            }
        }
    }

    private void OnDisable()
    {
        UnsubscribeInput();
        CloseWindow(false);

        // 움직이던 중이면 끊고 최종 모습으로 맞춤
        CancelFold();
        SetFoldAmount(_isExpanded ? 1.0f : 0.0f, GetItemsHeight());
    }
    #endregion

    /// <summary>
    /// 뒤로가기. 펼쳐져 있으면 접는다. 접혀 있으면 처리하지 않는다.
    /// </summary>
    public override bool HandleBack()
    {
        if (!_isExpanded)
        {
            return false;
        }

        SetExpanded(false);
        return true;
    }

    // 버튼을 눌렀을 때
    private void OnClickToggle()
    {
        Toggle();
    }

    /// <summary>
    /// 접혀 있으면 펴고, 펴져 있으면 접는다. (화살표 버튼)
    /// </summary>
    public void Toggle()
    {
        SetExpanded(!_isExpanded);
    }

    /// <summary>
    /// 목록을 펴거나 접는다. 같은 상태면 아무것도 하지 않는다.
    /// </summary>
    /// <param name="isExpanded">펼치면 true</param>
    public void SetExpanded(bool isExpanded)
    {
        if (_isExpanded == isExpanded || !isActiveAndEnabled)
        {
            return;
        }

        _isExpanded = isExpanded;
        ApplyState();

        CancelFold();
        _foldCts = new CancellationTokenSource();
        float target = isExpanded ? 1.0f : 0.0f;
        FoldAsync(target, _foldCts.Token, this.GetCancellationTokenOnDestroy()).Forget();

        OnExpandedChanged?.Invoke(isExpanded);
    }

    /// <summary>
    /// 펼친 정도를 지금 값에서 target까지 _foldTime 동안 바꾼다. (0 = 다 접힘, 1 = 다 펼침)
    /// </summary>
    /// <param name="target">목표 펼친 정도 (0 또는 1)</param>
    /// <param name="localToken">다시 누르거나 꺼질 때 끊는 토큰</param>
    /// <param name="destroyToken">오브젝트가 파괴될 때 끊는 토큰 (안전 장치)</param>
    private async UniTask FoldAsync(float target, CancellationToken localToken, CancellationToken destroyToken)
    {
        using CancellationTokenSource linkedCts = CancellationTokenSource.CreateLinkedTokenSource(localToken, destroyToken);
        CancellationToken token = linkedCts.Token;

        // 도중에 다시 눌러도 끊긴 자리에서 이어 가도록, 시작 값은 지금 투명도로 정함
        float from = _viewportGroup.alpha;
        float time = 0.0f;
        _isAnimating = true;

        try
        {
            while (time < _foldTime)
            {
                // Time.timeScale이 바뀌어도(배속·멈춤) UI는 같은 속도로 움직이도록 unscaledDeltaTime
                time += Time.unscaledDeltaTime;
                SetFoldAmount(Mathf.Lerp(from, target, time / _foldTime), GetItemsHeight());
                await UniTask.Yield(PlayerLoopTiming.Update, token);
            }

            // 마지막에 목표 값으로 확실히 맞춤
            SetFoldAmount(target, GetItemsHeight());
        }
        catch (OperationCanceledException)
        {
            // 다시 눌렀거나 꺼진 경우: 새 흐름이 이어서 하거나 할 일이 없음
        }
        finally
        {
            _isAnimating = false;
        }
    }

    /// <summary>
    /// 접힘 상태에 맞춰 줄 막기, 화살표 방향, 선택 위치를 바로 바꾼다.
    /// </summary>
    private void ApplyState()
    {
        _viewportGroup.interactable = _isExpanded;
        _viewportGroup.blocksRaycasts = _isExpanded;

        // 펼친 동안만 뒤로가기로 접히도록 목록에 올림
        if (_isExpanded)
        {
            OpenWindow(null);
        }
        else
        {
            CloseWindow(false);
        }

        // 숨는 줄이 선택돼 있었으면 토글 버튼으로 옮겨 패드 조작이 끊기지 않게
        if (!_isExpanded && EventSystem.current != null)
        {
            GameObject selected = EventSystem.current.currentSelectedGameObject;

            if (selected != null && selected.transform.IsChildOf(_items))
            {
                EventSystem.current.SetSelectedGameObject(_toggleButton.gameObject);
            }
        }
    }

    /// <summary>
    /// 펼친 정도(0~1)에 맞춰 창 높이, 줄 투명도, 화살표 각도를 한 번에 맞춘다.
    /// </summary>
    /// <param name="amount">0 = 다 접힘, 1 = 다 펼침</param>
    /// <param name="itemsHeight">다 펼쳤을 때 높이</param>
    private void SetFoldAmount(float amount, float itemsHeight)
    {
        _viewport.preferredHeight = itemsHeight * amount;
        _viewportGroup.alpha = amount;
        // 펼친 상태는 위(접기), 접힌 상태는 아래(펴기)
        _arrow.localEulerAngles = new Vector3(0.0f, 0.0f, Mathf.Lerp(CollapsedAngle, ExpandedAngle, amount));
    }

    // 켜져 있는 줄 전체의 높이 (VerticalLayoutGroup이 계산한 값)
    private float GetItemsHeight()
    {
        return LayoutUtility.GetPreferredHeight(_items);
    }

    /// <summary>
    /// 메뉴 입력(Menu/Pause). 다른 창이 위에 떠 있으면 무시하고, 아니면 접고 편다.
    /// </summary>
    private void HandlePause()
    {
        // 열린 창이 있는데 맨 위가 이 목록이 아니면(강화 화면, 캠프 메뉴 등) 무시
        if (CBackKeyStack.Count > 0 && !CBackKeyStack.IsTop(this))
        {
            return;
        }

        SetExpanded(!_isExpanded);

        // 키로 펼쳤으면 바로 방향 입력으로 움직일 수 있게 줄 하나를 선택
        if (_isExpanded)
        {
            SelectRow();
        }
    }

    /// <summary>
    /// 마지막으로 골랐던 줄을, 없으면 첫 줄을 선택한다.
    /// </summary>
    private void SelectRow()
    {
        if (EventSystem.current == null)
        {
            return;
        }

        GameObject target = _lastSelectedRow;

        // 기억한 줄이 없거나 지금 고를 수 없으면(잠겨서 빠진 줄 등) 첫 줄
        if (target == null || !target.activeInHierarchy)
        {
            target = FindFirstRow();
        }

        if (target != null)
        {
            EventSystem.current.SetSelectedGameObject(target);
        }
    }

    // 목록에서 고를 수 있는 첫 줄 (위에서부터 확인)
    private GameObject FindFirstRow()
    {
        Selectable[] rows = _items.GetComponentsInChildren<Selectable>();

        for (int i = 0; i < rows.Length; i++)
        {
            if (rows[i].IsActive() && rows[i].interactable)
            {
                return rows[i].gameObject;
            }
        }

        return null;
    }

    private void SubscribeInput()
    {
        CMenuInputHandler input = CMenuInputHandler.Instance;

        if (input == null)
        {
            Debug.LogWarning("[SideMenu] CMenuInputHandler가 씬에 없습니다. UISystems 프리팹을 확인하세요.", this);
            return;
        }

        // Start와 OnEnable 양쪽에서 불릴 수 있어 -= 후 +=
        input.OnPause -= HandlePause;
        input.OnPause += HandlePause;
    }

    private void UnsubscribeInput()
    {
        CMenuInputHandler input = CMenuInputHandler.Instance;

        if (input == null)
        {
            return;
        }

        input.OnPause -= HandlePause;
    }

    // 진행 중인 흐름이 있으면 끊고 토큰 정리
    private void CancelFold()
    {
        if (_foldCts == null)
        {
            return;
        }

        _foldCts.Cancel();
        _foldCts.Dispose();
        _foldCts = null;
    }
}
