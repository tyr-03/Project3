using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

#region 상세 설명
/*
[강화, 편성, 알파 장비 화면이 같이 쓰는 오른쪽 보유 목록]
화면은 "무엇을 보여 줄지(제공자)"와 "카드를 눌렀을 때 할 일"만 정하고, 정렬과 카드 그리기는 이 부품이 맡는다.

[정렬]
- 기준은 펼침 목록(CDropdownList)으로 고른다. 레벨(처음 값), 등급, 획득순, 종류(동료는 속성, 총기는 총기 종류) 순서다.
- 화살표가 아래면 높은 순, 위면 낮은 순이다. 처음에는 높은 순이다.
- 고른 기준은 이 부품이 기억한다. 화면을 닫았다 열어도 유지되고 게임을 끄면 처음으로 돌아간다.
- Target 입력으로 펼치고 접는다. 이 부품이 들어 있는 화면이 맨 위 창일 때만 반응한다.

[카드]
- 목록이 바뀔 때마다 새로 만들지 않고 다시 채운다. 모자라면 더 만들고, 남으면 끈다. (패드 선택이 끊기지 않게)
- 커서가 카드가 아닌 곳(슬롯, 버튼)에 있거나 정렬 목록이 열려 있으면 카드를 어둡게 한다. 고른 카드는 밝게 남는다.
- 장비나 편성을 바꾼 직후에는 카드 순서가 섞이지 않게 KeepOrder로 순서를 붙잡는다. 정렬을 바꾸거나 목록에 없던 카드가 나타나면 풀린다.
*/
#endregion
/// <summary>
/// 오른쪽 보유 목록 (정렬 펼침 목록, 순서 화살표, 카드)
/// 사용 방법
///  - UIUpgradeListPanel 프리팹을 화면에 넣고 화면 스크립트에 연결한다.
///  - SetSource(제공자)로 목록을 정하고, GetList()로 받은 목록을 Draw로 그린다. OnSortChanged를 구독해 다시 그린다.
///  - 카드 끌기는 AllowDrag를 켜고 OnCardDragStarted / OnCardDragEnded로 받는다.
/// </summary>
public class CUpgradeListPanel : MonoBehaviour
{
    #region 상수
    private const string LevelText = "레벨";
    private const string GradeText = "등급";
    private const string AcquiredText = "획득순";
    #endregion

    #region 인스펙터
    [SerializeField] private CDropdownList _sortDropdown;
    [SerializeField] private Button _orderButton;
    [Tooltip("높은 순일 때 아래를 보는 화살표")]
    [SerializeField] private RectTransform _orderArrow;
    [Tooltip("목록이 비었을 때 함께 어두워지는 정렬 줄")]
    [SerializeField] private CanvasGroup _sortHead;
    [SerializeField, Range(0f, 1f)] private float _emptyHeadAlpha = 0.45f;
    [SerializeField] private GridLayoutGroup _cardGrid;
    [SerializeField] private CUpgradeCard _cardPrefab;
    [Tooltip("카드가 보이는 영역. 열 수에 맞춰 너비를 바꾼다")]
    [SerializeField] private RectTransform _viewport;
    #endregion

    #region 내부 변수
    // 펼침 목록의 항목 순서
    private EUpgradeSort[] _sortOrder =
    {
        EUpgradeSort.Level, EUpgradeSort.Grade, EUpgradeSort.Acquired, EUpgradeSort.Kind
    };
    private readonly List<string> _sortNames = new List<string>();
    private readonly List<CUpgradeCard> _cards = new List<CUpgradeCard>();
    private readonly List<string> _keptOrder = new List<string>();      // 붙잡아 둔 카드 순서 (비었으면 정렬 순서대로)
    private CListSource _source;
    private IBackHandler _owner;            // 이 목록이 들어 있는 화면 (단축키는 이 화면이 맨 위일 때만)
    private EUpgradeSort _sort = EUpgradeSort.Level;
    private bool _isAscending;
    private string _selectedId;
    private bool _isDimmed;
    #endregion

    #region 이벤트
    // 정렬 기준이나 순서가 바뀌었을 때 (화면이 다시 그림)
    public event Action OnSortChanged;
    // 카드를 끌기 시작했을 때 (카드 id) / 끝났을 때
    public event Action<string> OnCardDragStarted;
    public event Action OnCardDragEnded;
    #endregion

    #region 프로퍼티
    // 카드를 마우스로 끌 수 있는지 (다음 Draw부터 적용)
    public bool AllowDrag { get; set; }
    // 카드에 성급을 보일지 (다음 Draw부터 적용)
    public bool ShowStar { get; set; }
    // 맨 왼쪽 카드에서 왼쪽 입력을 했을 때 갈 곳 (다음 Draw부터 적용. 없으면 null)
    public Selectable LeftTarget { get; set; }
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_sortDropdown == null || _orderButton == null || _orderArrow == null || _sortHead == null
            || _cardGrid == null || _cardPrefab == null || _viewport == null)
        {
            Debug.LogError("[UpgradeListPanel] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        // 부모 중에서 뒤로가기를 받는 화면을 찾음
        _owner = GetComponentInParent<IBackHandler>();

        #region BindEvents
        _orderButton.onClick.AddListener(OnClickOrder);
        _sortDropdown.OnValueChanged += HandleSortSelected;
        #endregion
    }

    // 화면이 열려 있는 동안만 단축키를 받음
    private void OnEnable()
    {
        CCampInputHandler input = CCampInputHandler.Instance;

        if (input != null)
        {
            input.OnTarget += HandleSortKey;
        }
    }

    private void OnDisable()
    {
        CCampInputHandler input = CCampInputHandler.Instance;

        if (input != null)
        {
            input.OnTarget -= HandleSortKey;
        }
    }

    private void Update()
    {
        bool isDimmed = IsCursorOutside();

        if (isDimmed != _isDimmed)
        {
            _isDimmed = isDimmed;
            RefreshDim();
        }
    }
    #endregion

    /// <summary>
    /// 보여 줄 목록 제공자를 정한다. 종류 정렬의 이름이 제공자마다 다르다.
    /// </summary>
    public void SetSource(CListSource source)
    {
        if (_source == source)
        {
            return;
        }

        _source = source;
        _keptOrder.Clear();
        _sortNames.Clear();

        for (int i = 0; i < _sortOrder.Length; i++)
        {
            _sortNames.Add(GetSortName(_sortOrder[i]));
        }

        _sortDropdown.SetOptions(_sortNames);
        _sortDropdown.SetValue(Array.IndexOf(_sortOrder, _sort));
        DrawOrder();
    }

    /// <summary>
    /// 한 줄에 놓을 카드 수를 정한다. 오른쪽 끝을 맞춘 채 너비가 바뀐다.
    /// </summary>
    public void SetColumns(int count)
    {
        float width = _cardGrid.cellSize.x * count + _cardGrid.spacing.x * (count - 1);
        _cardGrid.constraintCount = count;
        _viewport.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
    }

    /// <summary>
    /// 지금 정렬로 정렬한 목록. 제공자가 없으면 빈 목록
    /// </summary>
    public List<CUpgradeEntry> GetList()
    {
        return _source != null ? _source.GetList(_sort, _isAscending) : new List<CUpgradeEntry>();
    }

    /// <summary>
    /// 화면을 열기 전에 한 장씩 준비한다. 먼저 열리면 Draw가 남은 수량을 채운다.
    /// </summary>
    public void PrepareCard(int count)
    {
        if (_cards.Count < count && _cardPrefab != null && _cardGrid != null)
        {
            AddCard();
        }
    }

    private CUpgradeCard AddCard()
    {
        CUpgradeCard card = Instantiate(_cardPrefab, _cardGrid.transform);
        card.OnDragStarted += HandleCardDragStarted;
        card.OnDragEnded += HandleCardDragEnded;
        _cards.Add(card);
        return card;
    }

    /// <summary>
    /// 카드를 그린다.
    /// </summary>
    /// <param name="list">그릴 목록 (GetList로 받아 화면이 고친 것)</param>
    /// <param name="selectedId">고른 카드. 없으면 null</param>
    /// <param name="onClicked">카드를 눌렀을 때. id를 넘김</param>
    /// <param name="onFocused">커서가 왔을 때. id를 넘김. 필요 없으면 null</param>
    public void Draw(List<CUpgradeEntry> list, string selectedId, Action<string> onClicked, Action<string> onFocused)
    {
        ApplyKeptOrder(list);

        while (_cards.Count < list.Count)
        {
            AddCard();
        }

        for (int i = 0; i < _cards.Count; i++)
        {
            bool isUsed = i < list.Count;
            _cards[i].gameObject.SetActive(isUsed);

            if (isUsed)
            {
                _cards[i].Setup(list[i], ShowStar, onClicked, onFocused);
                _cards[i].CanDrag = AllowDrag;
            }
        }

        // 정렬할 카드가 없으면 정렬 줄을 막음
        _sortHead.interactable = list.Count > 0;
        _sortHead.alpha = list.Count > 0 ? 1f : _emptyHeadAlpha;

        LinkCards(list.Count);
        SetSelected(selectedId);
        RefreshDim();
    }

    /// <summary>
    /// 고른 카드 표시만 옮긴다. 아무것도 고르지 않으려면 null
    /// </summary>
    public void SetSelected(string id)
    {
        _selectedId = id;

        for (int i = 0; i < _cards.Count; i++)
        {
            _cards[i].SetSelected(!string.IsNullOrEmpty(id) && _cards[i].Id == id);
        }
    }

    /// <summary>
    /// 지금 카드 순서를 그대로 유지한다. 나간 카드의 자리에는 들어온 카드가 놓인다. 바꾸기 직전에 부른다.
    /// </summary>
    /// <param name="removedId">목록에서 빠질 카드</param>
    /// <param name="addedId">그 자리에 들어올 카드. 없으면 null</param>
    public void KeepOrder(string removedId, string addedId)
    {
        _keptOrder.Clear();

        for (int i = 0; i < _cards.Count; i++)
        {
            if (!_cards[i].gameObject.activeSelf)
            {
                continue;
            }

            string id = _cards[i].Id == removedId ? addedId : _cards[i].Id;

            if (!string.IsNullOrEmpty(id))
            {
                _keptOrder.Add(id);
            }
        }
    }

    /// <summary>
    /// 붙잡아 둔 순서를 풀고 정렬 순서로 돌아간다. (파트를 넘길 때)
    /// </summary>
    public void ResetOrder()
    {
        _keptOrder.Clear();
    }

    /// <summary>
    /// 정렬 목록이 펼쳐져 있으면 접는다. (화면을 닫거나 파트를 넘길 때)
    /// </summary>
    public void CloseSortList()
    {
        if (_sortDropdown.IsOpen)
        {
            _sortDropdown.Close();
        }
    }

    /// <summary>
    /// 그 id의 카드. 없으면 첫 카드, 목록이 비었으면 null (키보드와 패드 선택을 옮길 때)
    /// </summary>
    public GameObject FindCard(string id)
    {
        GameObject first = null;

        for (int i = 0; i < _cards.Count; i++)
        {
            if (!_cards[i].gameObject.activeSelf)
            {
                continue;
            }

            if (_cards[i].Id == id)
            {
                return _cards[i].gameObject;
            }

            if (first == null)
            {
                first = _cards[i].gameObject;
            }
        }

        return first;
    }

    /// <summary>
    /// 그 오브젝트가 이 목록의 카드인지
    /// </summary>
    public bool IsCard(GameObject target)
    {
        return target != null && target.transform.parent == _cardGrid.transform;
    }

    // 붙잡아 둔 순서대로 다시 놓는다. 순서에 없는 카드가 있으면 풀고 정렬 순서를 쓴다.
    private void ApplyKeptOrder(List<CUpgradeEntry> list)
    {
        if (_keptOrder.Count == 0)
        {
            return;
        }

        for (int i = 0; i < list.Count; i++)
        {
            if (!_keptOrder.Contains(list[i].id))
            {
                _keptOrder.Clear();
                return;
            }
        }

        list.Sort((a, b) => _keptOrder.IndexOf(a.id).CompareTo(_keptOrder.IndexOf(b.id)));
    }

    // 방향 이동을 직접 잇는다. 맨 윗줄에서 위는 정렬, 맨 왼쪽에서 왼쪽은 LeftTarget
    private void LinkCards(int count)
    {
        int columns = _cardGrid.constraintCount;

        for (int i = 0; i < count; i++)
        {
            bool isLastRow = i / columns == (count - 1) / columns;
            int below = Mathf.Min(i + columns, count - 1);
            Selectable up = i >= columns ? GetSelectable(i - columns) : _sortDropdown.ToggleButton;
            Selectable down = isLastRow ? null : GetSelectable(below);
            Selectable left = i % columns > 0 ? GetSelectable(i - 1) : LeftTarget;
            Selectable right = i % columns < columns - 1 && i + 1 < count ? GetSelectable(i + 1) : null;
            GetSelectable(i).navigation = CUINavigation.Make(up, down, left, right);
        }
    }

    private Selectable GetSelectable(int index)
    {
        return _cards[index].GetComponent<Selectable>();
    }

    // 커서가 카드 밖에 있는지. 선택이 비어 있으면 마지막 상태를 유지한다.
    private bool IsCursorOutside()
    {
        if (_sortDropdown.IsOpen)
        {
            return true;
        }

        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        return selected != null ? !IsCard(selected) : _isDimmed;
    }

    private void RefreshDim()
    {
        for (int i = 0; i < _cards.Count; i++)
        {
            _cards[i].SetListDimmed(_isDimmed);
        }
    }

    private string GetSortName(EUpgradeSort sort)
    {
        switch (sort)
        {
            case EUpgradeSort.Grade:
                return GradeText;

            case EUpgradeSort.Acquired:
                return AcquiredText;

            case EUpgradeSort.Kind:
                return _source.KindSortLabel;

            default:
                return LevelText;
        }
    }

    private void DrawOrder()
    {
        _orderArrow.localRotation = Quaternion.Euler(0f, 0f, _isAscending ? 180f : 0f);
    }

    private void OnClickOrder()
    {
        _isAscending = !_isAscending;
        _keptOrder.Clear();
        DrawOrder();
        OnSortChanged?.Invoke();
    }

    private void HandleSortSelected(int index)
    {
        _sort = _sortOrder[index];
        _keptOrder.Clear();
        OnSortChanged?.Invoke();
    }

    private void HandleCardDragStarted(string id)
    {
        OnCardDragStarted?.Invoke(id);
    }

    private void HandleCardDragEnded()
    {
        OnCardDragEnded?.Invoke();
    }

    // Target 입력: 펼쳐져 있으면 접고, 화면이 맨 위 창이면 펼침
    private void HandleSortKey()
    {
        if (_sortDropdown.IsOpen)
        {
            _sortDropdown.Close();
        }
        else if (_sortHead.interactable && _owner != null && CBackKeyStack.IsTop(_owner))
        {
            _sortDropdown.Open();
        }
    }
}
