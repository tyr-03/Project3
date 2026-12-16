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

- 정렬은 펼침 목록(CDropdownList)으로 고른다: 획득순 / 레벨 / 등급 / 종류(동료 속성, 총기 종류). 기본은 레벨.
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
    private const string LevelText = "레벨";
    private const string GradeText = "등급";
    private const string DescendingText = "↓ 내림차순";
    private const string AscendingText = "↑ 오름차순";
    private const string EmptyListText = "보유한 대상이 없습니다.";

    // 펼침 목록의 항목 순서 (번호 = 이 배열의 칸)
    private static readonly EUpgradeSort[] SortOrder =
    {
        EUpgradeSort.Acquired, EUpgradeSort.Level, EUpgradeSort.Grade, EUpgradeSort.Kind
    };
    #endregion

    #region 인스펙터
    [SerializeField] private TMP_Text _titleLabel;
    [SerializeField] private CDropdownList _sortDropdown;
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
    private CUpgradeSource _source;
    private IBackHandler _owner;        // 이 목록이 들어 있는 화면 (단축키는 이 화면이 맨 위일 때만)
    private EUpgradeSort _sort = EUpgradeSort.Level;
    private bool _isAscending;
    private readonly List<CUpgradeCard> _cards = new List<CUpgradeCard>();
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
    public bool IsAscending => _isAscending;
    // 카드를 마우스로 끌어다 놓을 수 있는지 (편성 파트만 켬. 다음 Draw부터 적용)
    public bool AllowDrag { get; set; }
    #endregion

    /// <summary>
    /// 보여 줄 목록 제공자를 정한다. 제목과 정렬 이름(종류 정렬 이름은 제공자마다 다름)을 바꾼다.
    /// </summary>
    public void SetSource(CUpgradeSource source)
    {
        _source = source;
        _titleLabel.text = source.ListTitle;

        _sortNames.Clear();

        for (int i = 0; i < SortOrder.Length; i++)
        {
            _sortNames.Add(GetSortName(SortOrder[i]));
        }

        _sortDropdown.SetOptions(_sortNames);
        _sortDropdown.SetValue(Array.IndexOf(SortOrder, _sort));
        _orderLabel.text = _isAscending ? AscendingText : DescendingText;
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
            _cards.Add(Instantiate(_cardPrefab, _cardParent));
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

            case EUpgradeSort.Kind:
                return _source != null ? _source.KindSortLabel : string.Empty;

            default:
                return LevelText;
        }
    }

    private void OnSortSelected(int index)
    {
        _sort = SortOrder[index];
        OnSortChanged?.Invoke();
    }

    private void ToggleOrder()
    {
        _isAscending = !_isAscending;
        _orderLabel.text = _isAscending ? AscendingText : DescendingText;
        OnSortChanged?.Invoke();
    }

    // Target 입력: 펼쳐져 있으면 접고, 화면이 맨 위 창이면 펼침
    private void HandleSortKey()
    {
        if (_sortDropdown.IsOpen)
        {
            _sortDropdown.Close();
        }
        else if (_owner != null && CBackKeyStack.IsTop(_owner))
        {
            _sortDropdown.Open();
        }
    }
}
