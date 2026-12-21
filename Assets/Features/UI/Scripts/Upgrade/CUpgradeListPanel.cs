using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

#region 상세 설명
/*
[강화·편성 화면이 같이 쓰는 오른쪽 보유 목록]
두 화면의 오른쪽 목록(제목, 정렬, 오름·내림차순, 카드)은 모양과 동작이 같아서 이 부품 하나로 모았다.
화면은 "무엇을 보여 줄지(제공자)"와 "카드를 고르거나 눌렀을 때 할 일"만 정한다.

- 정렬은 펼침 목록(CDropdownList)으로 고른다: 항목은 제공자(CListSource.SortOptions)가 정한다. 기본은 레벨.
  동료 = 기본 / 레벨 / 등급 / 획득순 / 속성, 총기 = 획득순 / 레벨 / 등급 / 종류
- 종류(속성)를 고르면 오른쪽에 종류 필터 펼침 목록(_kindFilterDropdown)이 열린다. (제공자의 KindFilterNames가 있을 때만, 동료 = 전체 / 힐러 / 딜러 / 에스퍼 / 오퍼레이터)
  필터 버튼은 종류 정렬인 동안만 보이고, 다른 정렬을 고르면 필터는 전체로 돌아간다.
  정렬 상태는 이 부품이 기억한다. 화면을 닫았다 열어도 유지되고 게임을 끄면 처음으로 돌아간다. (팀원 인벤토리 UI와 같은 방식)
- Gameplay/Target 입력: 정렬 목록을 펼치고 접는다. 이 부품이 들어 있는 화면이 맨 위 창일 때만 반응한다.
  (스탯 표·확인 창 등이 위에 떠 있으면 무시. 펼친 동안에는 목록이 맨 위라 Target 입력으로 다시 접힌다)
- 정렬이나 순서가 바뀌면 OnSortChanged로 알린다. 화면은 다시 그리기만 하면 된다.
- 카드는 목록이 바뀔 때마다 새로 만들지 않고 다시 채운다. 모자라면 더 만들고, 남으면 끈다. (패드 선택이 끊기지 않게)
*/
#endregion
/// <summary>
/// 강화·편성 화면의 오른쪽 보유 목록 (제목, 정렬 펼침 목록, 오름·내림차순, 카드)
/// 사용 방법
///  - UIUpgradeListPanel 프리팹을 화면에 넣고 화면 스크립트에 연결한다.
///  - 화면은 SetSource(제공자)로 목록을 정하고, GetList()로 정렬된 목록을 받아 Draw(목록, 고른 id, 골랐을 때, 눌렀을 때)로 그린다.
///  - OnSortChanged를 구독해 다시 그린다.
/// </summary>
public class CUpgradeListPanel : MonoBehaviour
{
    #region 상수
    private const string AcquiredText = "획득순";
    private const string DefaultText = "기본";
    private const string LevelText = "레벨";
    private const string GradeText = "등급";
    private const string AscendingIconText = "오름차순";
    private const string DescendingIconText = "내림차순";
    private const string DescendingText = "↓ 내림차순";
    private const string AscendingText = "↑ 오름차순";
    private const string CountFormat = "{0}  <size=22><color=#79D9FF>{1}</color></size>";
    private const string EmptyListText = "보유한 대상이 없습니다.";
    #endregion

    #region 인스펙터
    [SerializeField] private TMP_Text _titleLabel;
    [SerializeField] private CDropdownList _sortDropdown;
    [Tooltip("종류(속성) 정렬을 고르면 오른쪽에 여는 필터 목록. 비워 두면 필터 없이 종류 정렬만")]
    [SerializeField] private CDropdownList _kindFilterDropdown;
    [SerializeField] private Button _orderButton;
    [SerializeField] private TMP_Text _orderLabel;
    [SerializeField] private Transform _cardParent;
    [SerializeField] private CUpgradeCard _cardPrefab;
    [SerializeField] private TMP_Text _emptyLabel;
    #endregion

    #region 이벤트
    // 정렬 기준이나 오름·내림차순이 바뀌었을 때 (화면이 다시 그림)
    public event Action OnSortChanged;
    #endregion

    #region 내부 변수
    // 제공자가 없을 때 펼침 목록의 항목 순서 (번호 = 이 배열의 칸). 있으면 제공자의 SortOptions
    private EUpgradeSort[] _fallbackSortOrder =
    {
        EUpgradeSort.Acquired, EUpgradeSort.Level, EUpgradeSort.Grade, EUpgradeSort.Kind
    };

    private CListSource _source;
    private IBackHandler _owner;        // 이 목록이 들어 있는 화면 (단축키는 이 화면이 맨 위일 때만)
    private EUpgradeSort _sort = EUpgradeSort.Level;
    private bool _isAscending;
    private Image _orderArrow;
    private readonly List<CUpgradeCard> _sharedCards = new List<CUpgradeCard>();
    private readonly List<CUpgradeCard> _companionCards = new List<CUpgradeCard>();
    private CUpgradeCard _companionPrefab;
    private bool _skillLayout;
    private Vector2 _scrollPosition;
    private List<CUpgradeCard> _cards => _companionPrefab != null ? _companionCards : _sharedCards;
    private readonly List<string> _sortNames = new List<string>();
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_titleLabel == null || _sortDropdown == null || _orderButton == null || _orderLabel == null
            || _cardParent == null || _cardPrefab == null || _emptyLabel == null)
        {
            Debug.LogError("[UpgradeListPanel] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        // 부모 중에서 화면(CCampManageScreen 등 뒤로가기를 받는 창)을 찾음
        _owner = GetComponentInParent<IBackHandler>();

        _orderButton.onClick.AddListener(ToggleOrder);
        _sortDropdown.OnValueChanged += OnSortSelected;

        if (_kindFilterDropdown != null)
        {
            _kindFilterDropdown.OnValueChanged += OnKindFilterSelected;
        }
    }

    // 화면이 열릴 때 켜지므로, 열려 있는 동안만 단축키를 받음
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
    #endregion

    #region 프로퍼티
    public EUpgradeSort Sort => _sort;
    private EUpgradeSort[] SortOrder => _source != null ? _source.SortOptions : _fallbackSortOrder;
    public bool IsAscending => _isAscending;
    // 카드를 마우스로 끌어다 놓을 수 있는지 (편성 파트만 켬. 다음 Draw부터 적용)
    public bool AllowDrag { get; set; }
    #endregion

    /// <summary>
    /// 보여 줄 목록 제공자를 정한다. 제목과 정렬 이름(종류 정렬 이름은 제공자마다 다름)을 바꾼다.
    /// </summary>
    public void SetSource(CListSource source)
    {
        _source = source;
        _titleLabel.text = source.ListTitle;

        _sortNames.Clear();

        for (int i = 0; i < SortOrder.Length; i++)
        {
            _sortNames.Add(GetSortName(SortOrder[i]));
        }

        // 이 제공자에 없는 정렬이었으면 레벨로
        if (Array.IndexOf(SortOrder, _sort) < 0)
        {
            _sort = EUpgradeSort.Level;
        }

        _sortDropdown.SetOptions(_sortNames);
        _sortDropdown.SetValue(Array.IndexOf(SortOrder, _sort));
        RefreshKindFilter();
        DrawOrder();
    }

    /// <summary>
    /// 지금 정렬로 정렬한 목록. 제공자가 없으면 빈 목록
    /// </summary>
    public List<CUpgradeEntry> GetList()
    {
        return _source != null ? _source.GetList(_sort, _isAscending) : new List<CUpgradeEntry>();
    }

    /// <summary>
    /// 카드를 그린다.
    /// </summary>
    /// <param name="list">그릴 목록 (GetList로 받은 것, 화면이 표시를 덮어써도 됨)</param>
    /// <param name="selectedId">선택 테두리를 켤 대상</param>
    /// <param name="onSelected">카드가 골라졌을 때 (패드로 옮김, 마우스 클릭)</param>
    /// <param name="onClicked">눌렀을 때 (확인 입력, 마우스 더블클릭). 없으면 null → 눌러도 onSelected</param>
    public void Draw(List<CUpgradeEntry> list, string selectedId, Action<string> onSelected, Action<string> onClicked)
    {
        while (_cards.Count < list.Count)
        {
            _cards.Add(Instantiate(_companionPrefab != null ? _companionPrefab : _cardPrefab, _cardParent));
        }

        for (int i = 0; i < _cards.Count; i++)
        {
            bool isUsed = i < list.Count;
            _cards[i].gameObject.SetActive(isUsed);

            if (isUsed)
            {
                _cards[i].Setup(list[i], list[i].id == selectedId, onSelected, onClicked);
                _cards[i].CanDrag = AllowDrag;
            }
        }

        if (_skillLayout)
        {
            ArrangeSkills(list.Count);
        }
        else if (_companionPrefab != null && _source != null)
        {
            _titleLabel.text = string.Format(CountFormat, _source.ListTitle, list.Count);
        }

        _emptyLabel.gameObject.SetActive(list.Count == 0);
        _emptyLabel.text = EmptyListText;
    }

    /// <summary>
    /// 카드 없이 제목과 안내 문구만 보인다. (스킬 편성처럼 아직 목록이 없을 때). 다음 SetSource·Draw에서 원래대로 돌아온다.
    /// </summary>
    public void ShowMessage(string title, string message)
    {
        for (int i = 0; i < _cards.Count; i++)
        {
            _cards[i].gameObject.SetActive(false);
        }

        _titleLabel.text = title;
        _emptyLabel.gameObject.SetActive(true);
        _emptyLabel.text = message;
    }

    /// <summary>
    /// 선택 테두리만 옮긴다. (카드를 패드로 고르기만 했을 때)
    /// </summary>
    public void SetSelected(string id)
    {
        for (int i = 0; i < _cards.Count; i++)
        {
            _cards[i].SetSelected(_cards[i].gameObject.activeSelf && _cards[i].Id == id);
        }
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

        if (_kindFilterDropdown != null && _kindFilterDropdown.IsOpen)
        {
            _kindFilterDropdown.Close();
        }
    }

    /// <summary>
    /// 그 id의 카드. 없으면 첫 카드, 목록이 비었으면 null (키보드·패드 선택을 옮길 때)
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

    private string GetSortName(EUpgradeSort sort)
    {
        switch (sort)
        {
            case EUpgradeSort.Acquired:
                return AcquiredText;

            case EUpgradeSort.Grade:
                return GradeText;

            case EUpgradeSort.Default:
                return DefaultText;

            case EUpgradeSort.Kind:
                return _source != null ? _source.KindSortLabel : string.Empty;

            default:
                return LevelText;
        }
    }

    private void OnSortSelected(int index)
    {
        _sort = SortOrder[index];

        // 다른 정렬을 고르면 필터는 전체로
        if (_sort != EUpgradeSort.Kind && _source != null)
        {
            _source.KindFilter = 0;
        }

        RefreshKindFilter();
        OnSortChanged?.Invoke();

        // 종류(속성)를 고르면 오른쪽 필터 목록을 바로 펼침
        if (HasKindFilter && _sort == EUpgradeSort.Kind)
        {
            _kindFilterDropdown.Open();
        }
    }

    private void OnKindFilterSelected(int index)
    {
        if (_source != null)
        {
            _source.KindFilter = index;
        }

        OnSortChanged?.Invoke();
    }

    private bool HasKindFilter => _kindFilterDropdown != null && _source != null && _source.KindFilterNames != null;

    // 필터 버튼은 종류 정렬이고 제공자에 필터가 있을 때만 보임
    private void RefreshKindFilter()
    {
        if (_kindFilterDropdown == null)
        {
            return;
        }

        bool isVisible = !_skillLayout && HasKindFilter && _sort == EUpgradeSort.Kind;
        _kindFilterDropdown.gameObject.SetActive(isVisible);

        if (isVisible)
        {
            _kindFilterDropdown.SetOptions(_source.KindFilterNames);
            _kindFilterDropdown.SetValue(_source.KindFilter);
        }
    }

    #region 스킬 선택
    // 기존 카드와 입력을 유지하고 스킬을 고르는 동안만 격자 대신 직접 배치한다.
    public void SetSkillLayout(bool active)
    {
        if (_skillLayout == active)
        {
            return;
        }

        CloseSortList();
        _skillLayout = active;
        _sortDropdown.gameObject.SetActive(!active);
        _orderButton.gameObject.SetActive(!active);
        RefreshKindFilter();

        RectTransform content = (RectTransform)_cardParent;
        ScrollRect scroll = content.GetComponentInParent<ScrollRect>(true);
        scroll.StopMovement();
        if (active)
        {
            _scrollPosition = content.anchoredPosition;
        }

        content.GetComponent<GridLayoutGroup>().enabled = !active;
        content.GetComponent<ContentSizeFitter>().enabled = !active;
        content.anchoredPosition = active ? Vector2.zero : _scrollPosition;
        if (active)
        {
            content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, scroll.viewport.rect.height);
        }
        else
        {
            LayoutRebuilder.MarkLayoutForRebuild(content);
        }
    }

    private void ArrangeSkills(int count)
    {
        GridLayoutGroup grid = _cardParent.GetComponent<GridLayoutGroup>();
        Vector2 size = grid.cellSize;
        Vector2 step = size + grid.spacing;
        for (int i = 0; i < count; i++)
        {
            Vector2 position = Vector2.zero;
            if (count == 2)
            {
                position.x = (i - 0.5f) * step.x;
            }
            else if (count > 4)
            {
                // 에스퍼 5성은 액티브 효과가 다섯 개이므로 두 줄에 나눠 가운데 정렬한다.
                int columns = (count + 1) / 2;
                bool first = i < columns;
                int width = first ? columns : count - columns;
                int column = first ? i : i - columns;
                position.x = (column - (width - 1) * 0.5f) * step.x;
                position.y = (first ? 0.5f : -0.5f) * step.y;
            }
            else if (count >= 3)
            {
                switch (i)
                {
                    case 0:
                        position.y = step.y * 0.5f;
                        break;
                    case 1:
                        position.x = -step.x;
                        break;
                    case 2:
                        position.x = step.x;
                        break;
                    default:
                        position.y = -step.y * 0.5f;
                        break;
                }
            }

            RectTransform rect = (RectTransform)_cards[i].transform;
            rect.anchorMin = rect.anchorMax = Vector2.one * 0.5f;
            rect.sizeDelta = size;
            rect.anchoredPosition = position + Vector2.Scale(rect.pivot - Vector2.one * 0.5f, size);
        }
    }
    #endregion

    // 동료·총기 강화와 편성에서 같은 전용 카드 풀을 쓴다. 전환할 때 이전 풀은 숨겨서 재사용한다.
    public void SetCompanionCard(CUpgradeCard prefab)
    {
        if (_companionPrefab == prefab)
        {
            return;
        }

        foreach (CUpgradeCard card in _cards)
        {
            card.gameObject.SetActive(false);
        }
        _companionPrefab = prefab;
    }

    public void SetOrderArrow(Image arrow)
    {
        if (_orderArrow != null)
        {
            _orderArrow.gameObject.SetActive(false);
        }
        _orderArrow = arrow;
        DrawOrder();
    }

    private void DrawOrder()
    {
        if (_orderArrow == null)
        {
            _orderLabel.text = _isAscending ? AscendingText : DescendingText;
            return;
        }

        _orderArrow.gameObject.SetActive(true);
        _orderArrow.rectTransform.localRotation = Quaternion.Euler(0f, 0f, _isAscending ? 180f : 0f);
        _orderLabel.text = _isAscending ? AscendingIconText : DescendingIconText;
    }

    private void ToggleOrder()
    {
        _isAscending = !_isAscending;
        DrawOrder();
        OnSortChanged?.Invoke();
    }

    // Target 입력: 펼쳐져 있으면 접고, 화면이 맨 위 창이면 펼침
    private void HandleSortKey()
    {
        if (_skillLayout)
        {
            return;
        }

        if (_kindFilterDropdown != null && _kindFilterDropdown.IsOpen)
        {
            _kindFilterDropdown.Close();
        }
        else if (_sortDropdown.IsOpen)
        {
            _sortDropdown.Close();
        }
        else if (_owner != null && CBackKeyStack.IsTop(_owner))
        {
            _sortDropdown.Open();
        }
    }
}
