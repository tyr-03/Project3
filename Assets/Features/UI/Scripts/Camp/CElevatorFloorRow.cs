using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[줄과 펼친 칸]
줄 하나는 층 이름이 있는 머리와, 고른 줄에서만 보이는 상세(출현 적, 적 강도, 특징, 출발)로 되어 있다.
펼치면 줄의 높이(LayoutElement)가 커지고 목록이 아래 줄을 밀어낸다.
화면은 열 때마다 줄을 지우고 만들지 않고, 있는 줄을 Setup으로 다시 채운 뒤 남는 줄은 끈다.

[입력별로 하는 일]
- 줄이 선택되면(OnSelect) → 고르기. 방향 입력으로 옮기거나 마우스로 한 번 누르면 펼쳐진다.
- 확인 입력(Submit), 머리를 더블클릭 → 출발
- 마우스를 올리기만 해서는 펼치지 않는다. 줄이 밀려 내려가 다른 줄 위로 커서가 가기 때문이다.

[방향 입력]
위아래는 다른 층, 오른쪽은 상세의 특징 칸과 출발 버튼이다. 없는 특징은 건너뛴다.

[출현 적]
적 데이터가 칸 합치기 기준(SeparateLimit) 이하면 하나씩 보여 주고, 넘으면 일반 좀비를 한 칸으로 합친다.
*/
#endregion
/// <summary>
/// 엘리베이터 화면의 층 한 줄. 고르면 펼쳐져 출현 적, 적 강도, 특징, 출발 버튼을 보여 준다.
/// 사용 방법
///  - UIElevatorFloorRow 프리팹에 있다. 엘리베이터 화면(CElevatorScreen)이 Setup으로 채우고 SetExpanded로 펼친다.
///  - 줄이 골라졌을 때, 출발을 눌렀을 때, 특징 칸에 커서가 왔을 때를 이벤트로 알린다.
/// </summary>
[RequireComponent(typeof(Button))]
public class CElevatorFloorRow : MonoBehaviour, ISelectHandler, ISubmitHandler, IPointerClickHandler
{
    #region 상수
    private const int SeparateLimit = 3;
    #endregion

    #region 인스펙터
    [Header("머리")]
    [SerializeField] private RectTransform _header;
    [SerializeField] private Image _stateIcon;
    [SerializeField] private Sprite _nextIcon;
    [SerializeField] private Sprite _clearedIcon;
    [SerializeField] private TMP_Text _floorLabel;
    [SerializeField] private TMP_Text _rewardLabel;
    [SerializeField] private CUICellView _cellView;

    [Header("펼친 칸")]
    [SerializeField] private GameObject _detail;
    [SerializeField] private LayoutElement _layout;
    [SerializeField] private float _foldedHeight = 56.0f;
    [SerializeField] private float _expandedHeight = 360.0f;
    [SerializeField] private CEnemyArtData _enemyArt;
    [SerializeField] private CElevatorEnemySlot[] _enemySlots;
    [SerializeField] private CStrengthStarView _strengthStars;
    [SerializeField] private CElevatorTraitButton[] _traits;
    [SerializeField] private Button _departButton;
    #endregion

    #region 내부 변수
    private Button _button;
    private CStageDataSO _stage;
    private EElevatorFloorState _state;
    private CFloorTraitInfo _traitInfo;
    private readonly List<CEnemyDataSO> _enemies = new List<CEnemyDataSO>();    // 출현 적 (종류 순서, 같은 적은 한 번)
    #endregion

    #region 프로퍼티
    public CStageDataSO Stage => _stage;
    public CFloorTraitInfo TraitInfo => _traitInfo;
    // 적의 정체를 보여 줄지. 클리어한 층만 보여 준다
    public bool IsRevealed => _state == EElevatorFloorState.Cleared;

    // 화면을 켜기 전에 줄을 채우므로 Awake보다 먼저 불릴 수 있어 쓸 때 찾는다
    public Button Button
    {
        get
        {
            if (_button == null)
            {
                _button = GetComponent<Button>();
            }

            return _button;
        }
    }
    #endregion

    #region 이벤트
    public event Action<CElevatorFloorRow> OnSelected;
    public event Action<CElevatorFloorRow> OnDepartRequested;
    // 특징 칸에 커서가 오면 true, 떠나면 false
    public event Action<CElevatorFloorRow, CElevatorTraitButton, bool> OnTraitFocused;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_header == null || _stateIcon == null || _floorLabel == null || _rewardLabel == null || _cellView == null
            || _detail == null || _layout == null || _enemyArt == null || _enemySlots == null || _enemySlots.Length == 0
            || _strengthStars == null || _traits == null || _traits.Length == 0 || _departButton == null)
        {
            Debug.LogError("[ElevatorFloorRow] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        _departButton.onClick.AddListener(OnClickDepart);

        for (int i = 0; i < _traits.Length; i++)
        {
            _traits[i].OnFocused += HandleTraitFocused;
        }
        #endregion
    }
    #endregion

    /// <summary>
    /// 줄을 채운다. 접힌 모습으로 시작한다.
    /// </summary>
    public void Setup(CStageDataSO stage, EElevatorFloorState state)
    {
        _stage = stage;
        _state = state;
        _traitInfo = new CFloorTraitInfo(stage);

        _stateIcon.sprite = state == EElevatorFloorState.Next ? _nextIcon : _clearedIcon;
        _floorLabel.text = string.Format(CElevatorScreen.FloorFormat, stage.FloorIndex);
        _rewardLabel.text = stage.ClearCoreReward.ToString();

        _strengthStars.Draw(stage.EnemyStatMultiplier);
        ShowEnemies();

        for (int i = 0; i < _traits.Length; i++)
        {
            _traits[i].SetOn(_traitInfo.Has(_traits[i].Trait));
        }

        SetExpanded(false);
    }

    public void SetExpanded(bool isExpanded)
    {
        _detail.SetActive(isExpanded);
        _layout.preferredHeight = isExpanded ? _expandedHeight : _foldedHeight;
        _cellView.SetSelected(isExpanded);
    }

    /// <summary>
    /// 방향 입력으로 옮겨 갈 위아래 UI를 정한다. 상세 안의 칸도 같은 위아래를 쓴다.
    /// </summary>
    public void SetNavigation(Selectable up, Selectable down)
    {
        Selectable left = Button;
        Button.navigation = CUINavigation.Make(up, down, null, GetNextTrait(0));

        for (int i = 0; i < _traits.Length; i++)
        {
            if (!_traits[i].IsOn)
            {
                continue;
            }

            _traits[i].Button.navigation = CUINavigation.Make(Button, down, left, GetNextTrait(i + 1));
            left = _traits[i].Button;
        }

        _departButton.navigation = CUINavigation.Make(Button, down, left, null);
    }

    public void OnSelect(BaseEventData eventData)
    {
        OnSelected?.Invoke(this);
    }

    // 확인 입력(Submit)
    public void OnSubmit(BaseEventData eventData)
    {
        OnDepartRequested?.Invoke(this);
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        bool isDoubleClick = eventData.button == PointerEventData.InputButton.Left && eventData.clickCount == 2;

        if (isDoubleClick && RectTransformUtility.RectangleContainsScreenPoint(_header, eventData.position, eventData.pressEventCamera))
        {
            OnDepartRequested?.Invoke(this);
        }
    }

    // 버튼을 눌렀을 때
    private void OnClickDepart()
    {
        OnDepartRequested?.Invoke(this);
    }

    private void HandleTraitFocused(CElevatorTraitButton trait, bool isFocused)
    {
        OnTraitFocused?.Invoke(this, trait, isFocused);
    }

    // index번째부터 켜져 있는 첫 특징. 없으면 출발 버튼
    private Selectable GetNextTrait(int index)
    {
        for (int i = index; i < _traits.Length; i++)
        {
            if (_traits[i].IsOn)
            {
                return _traits[i].Button;
            }
        }

        return _departButton;
    }

    /// <summary>
    /// 출현 적 칸을 채운다. 남는 칸은 끈다.
    /// </summary>
    private void ShowEnemies()
    {
        CollectEnemies();

        bool isMerged = _enemies.Count > SeparateLimit;
        bool isNormalShown = false;
        int used = 0;

        for (int i = 0; i < _enemies.Count && used < _enemySlots.Length; i++)
        {
            bool isNormal = _enemies[i].EnemyType == EEnemyType.Normal;

            // 합친 칸은 일반 좀비 중 처음 하나만 그린다
            if (isMerged && isNormal && isNormalShown)
            {
                continue;
            }

            isNormalShown = isNormalShown || isNormal;
            _enemySlots[used].gameObject.SetActive(true);
            _enemySlots[used].Show(GetEnemyArt(_enemies[i], isMerged && isNormal), !IsRevealed);
            used++;
        }

        for (int i = used; i < _enemySlots.Length; i++)
        {
            _enemySlots[i].gameObject.SetActive(false);
        }
    }

    private Sprite GetEnemyArt(CEnemyDataSO enemy, bool isGroup)
    {
        if (!IsRevealed)
        {
            return _enemyArt.Unknown;
        }

        if (isGroup)
        {
            return _enemyArt.NormalGroup;
        }

        // 적이 적으면 칸이 옆으로 넓어져 넓은 그림을 쓴다
        return _enemies.Count < SeparateLimit ? _enemyArt.FindBust(enemy) : _enemyArt.FindCard(enemy);
    }

    // 출현 표의 적을 종류 순서대로 모은다
    private void CollectEnemies()
    {
        IReadOnlyList<EnemySpawnWeight> table = _stage.SpawnTable;
        _enemies.Clear();

        for (int i = 0; i < table.Count; i++)
        {
            CEnemyDataSO enemy = table[i].EnemyData;

            if (enemy == null || _enemies.Contains(enemy))
            {
                continue;
            }

            int index = _enemies.Count;

            while (index > 0 && _enemies[index - 1].EnemyType > enemy.EnemyType)
            {
                index--;
            }

            _enemies.Insert(index, enemy);
        }
    }
}
