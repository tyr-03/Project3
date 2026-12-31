using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[화면 구성]
  맨 위  : 돌아가기
  그 아래: 가장 새 층. 목록을 내려도 항상 보인다. 아직 깨지 않은 다음 층, 다 깼으면 가장 깊은 층이다.
  나머지 : 클리어한 층. 깊은 층부터 놓고 스크롤한다.
- 고른 줄은 그 자리에서 펼쳐진다(CElevatorFloorRow). 한 번에 하나만 펼친다.
- 열면 가장 깊이 클리어한 층이 펼쳐져 있다. 클리어한 층이 없으면 다음 층이다.
- 0층은 아직 클리어하지 않았을 때만 다음 층으로 보인다. 클리어한 층 목록에는 넣지 않는다. (FirstFloor부터)
- 특징 칸에 커서가 오면 목록 오른쪽에 설명 창(CElevatorTraitPopup)을 띄운다.

[출발]
고른 층으로 전투 씬에 들어간다. 씬 전환은 CSceneManager(SceneLoadManager 프리팹)가 맡는다.
씬에 없으면 이동하지 않고 경고만 남긴다.
출발은 줄의 확인 입력과 더블클릭, 출발 버튼, 게임 단축키 NextFloor(CCampInputHandler)로 한다.

[데이터]
UI는 매니저가 주는 값만 보여 준다.
- 층 목록: CStageProgressManager.Stages
- 최고 클리어 층: CStageProgressManager.HighestClearedFloor
*/
#endregion
/// <summary>
/// 캠프 엘리베이터 구역에서 여는 층 선택 화면. 층 목록을 보여 주고 고른 층으로 출발한다.
/// 사용 방법
///  - UIElevator 프리팹에 있다. 캠프 구역 줄(CCampSlot)의 _screen에 연결하면 그 구역을 열 때 열린다.
///  - 코드에서는 Open() / Close(). 층 줄은 UIElevatorFloorRow 프리팹을 _rowPrefab에 연결한다.
/// </summary>
public class CElevatorScreen : CCampScreen
{
    #region 상수
    // 층 이름 (캠프 진행 패널과 같이 씀)
    public const string FloorFormat = "B{0}";
    // 클리어 기록으로 보여 주는 가장 얕은 층 (캠프 진행 패널과 같이 씀)
    public const int FirstFloor = 1;

    private const string EmptyText = "층 정보가 없습니다.";
    private const int NoRecord = -1;        // 클리어한 층이 없을 때
    #endregion

    #region 인스펙터
    [SerializeField] private Button _backButton;

    [Header("층 목록")]
    [SerializeField] private CElevatorFloorRow _rowPrefab;
    [Tooltip("층 줄이 들어 있는 전체 칸. 줄을 펼친 뒤 자리를 다시 잡는다")]
    [SerializeField] private RectTransform _listRoot;
    [Tooltip("가장 새 층 한 줄이 들어가는 칸")]
    [SerializeField] private Transform _pinnedParent;
    [Tooltip("나머지 층이 들어가는 스크롤 목록")]
    [SerializeField] private Transform _rowParent;
    [SerializeField] private TMP_Text _emptyLabel;

    [Header("설명 창")]
    [SerializeField] private CElevatorTraitPopup _traitPopup;
    #endregion

    #region 내부 변수
    private readonly List<CElevatorFloorRow> _rows = new List<CElevatorFloorRow>();     // 첫 줄은 항상 위에 고정된 줄
    private int _rowCount;                  // 지금 쓰는 줄 수 (뒤의 줄은 꺼 둠)
    private CElevatorFloorRow _chosen;      // 펼친 줄
    #endregion

    #region 이벤트 함수
    protected override void Awake()
    {
        base.Awake();

        #region NullCheck
        if (_backButton == null || _rowPrefab == null || _listRoot == null || _pinnedParent == null
            || _rowParent == null || _emptyLabel == null || _traitPopup == null)
        {
            Debug.LogError("[ElevatorScreen] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        _backButton.onClick.AddListener(OnClickBack);
        _emptyLabel.text = EmptyText;
    }
    #endregion

    #region 열기, 닫기
    protected override void OnOpened()
    {
        SubscribeInput();
        Refresh();
    }

    protected override GameObject GetFirstSelected()
    {
        return _chosen != null ? _chosen.gameObject : _backButton.gameObject;
    }

    protected override void OnClosed()
    {
        UnsubscribeInput();
        _traitPopup.Hide();
    }
    #endregion

    /// <summary>
    /// 층 목록을 다시 읽어 화면을 채운다.
    /// </summary>
    private void Refresh()
    {
        int highest = GetHighestClearedFloor();
        CElevatorFloorRow first = null;

        _rowCount = 0;
        _chosen = null;
        _traitPopup.Hide();

        // 맨 위: 다음 층 (데이터가 없으면 마지막 층까지 깬 것)
        CStageDataSO next = FindStage(highest + 1);

        if (next != null)
        {
            first = AddRow(next, EElevatorFloorState.Next);
        }

        // 그 아래: 클리어한 층을 깊은 층부터
        for (int floor = highest; floor >= FirstFloor; floor--)
        {
            CStageDataSO stage = FindStage(floor);

            if (stage == null)
            {
                continue;
            }

            CElevatorFloorRow row = AddRow(stage, EElevatorFloorState.Cleared);

            // 처음 펼칠 줄 = 가장 깊이 클리어한 층
            if (floor == highest)
            {
                first = row;
            }
        }

        // 남는 줄은 끔 (지우지 않고 다음에 다시 씀)
        for (int i = _rowCount; i < _rows.Count; i++)
        {
            _rows[i].gameObject.SetActive(false);
        }

        LinkRows();
        _emptyLabel.gameObject.SetActive(_rowCount == 0);

        if (first != null)
        {
            Choose(first);
        }
    }

    /// <summary>
    /// 줄 하나를 꺼내 채운다. 모자라면 새로 만든다.
    /// </summary>
    private CElevatorFloorRow AddRow(CStageDataSO stage, EElevatorFloorState state)
    {
        if (_rowCount >= _rows.Count)
        {
            CElevatorFloorRow created = Instantiate(_rowPrefab, _rowCount == 0 ? _pinnedParent : _rowParent);
            created.OnSelected += HandleRowSelected;
            created.OnDepartRequested += HandleDepartRequested;
            created.OnTraitFocused += HandleTraitFocused;
            _rows.Add(created);
        }

        CElevatorFloorRow row = _rows[_rowCount];
        _rowCount++;

        row.gameObject.SetActive(true);
        row.Setup(stage, state);
        return row;
    }

    // 방향 입력으로 돌아가기와 층 줄 사이를 위아래로 옮겨 다니게 잇는다
    private void LinkRows()
    {
        for (int i = 0; i < _rowCount; i++)
        {
            Selectable up = i > 0 ? _rows[i - 1].Button : _backButton;
            Selectable down = i < _rowCount - 1 ? _rows[i + 1].Button : null;
            _rows[i].SetNavigation(up, down);
        }

        // 돌아가기 버튼은 아래쪽만 바꾸고 나머지 방향은 프리팹에서 정한 그대로 둔다
        Navigation back = _backButton.navigation;
        Selectable firstRow = _rowCount > 0 ? _rows[0].Button : null;
        _backButton.navigation = CUINavigation.Make(back.selectOnUp, firstRow, back.selectOnLeft, back.selectOnRight);
    }

    /// <summary>
    /// 줄을 골라 펼친다. 전에 펼친 줄은 접는다.
    /// </summary>
    private void Choose(CElevatorFloorRow row)
    {
        if (_chosen == row)
        {
            return;
        }

        if (_chosen != null)
        {
            _chosen.SetExpanded(false);
        }

        _chosen = row;
        _chosen.SetExpanded(true);
    }

    private void HandleRowSelected(CElevatorFloorRow row)
    {
        Choose(row);

        // 스크롤이 펼친 높이를 보고 따라오도록 자리를 바로 다시 잡는다
        LayoutRebuilder.ForceRebuildLayoutImmediate(_listRoot);
    }

    // 줄의 확인 입력, 더블클릭, 출발 버튼
    private void HandleDepartRequested(CElevatorFloorRow row)
    {
        Choose(row);
        Depart();
    }

    private void HandleTraitFocused(CElevatorFloorRow row, CElevatorTraitButton trait, bool isFocused)
    {
        if (isFocused)
        {
            _traitPopup.Show(row.TraitInfo, trait.Trait, row.IsRevealed, (RectTransform)trait.transform);
        }
        else
        {
            _traitPopup.Hide();
        }
    }

    // 버튼을 눌렀을 때
    private void OnClickBack()
    {
        Close();
    }

    /// <summary>
    /// 고른 층으로 전투 씬에 들어간다. 씬 전환은 CSceneManager가 맡는다.
    /// </summary>
    private void Depart()
    {
        // 이미 출발해 화면이 어두워지는 중이면 층을 바꾸지 않음
        if (_chosen == null || CSceneFadeCover.IsFading)
        {
            return;
        }

        int floor = _chosen.Stage.FloorIndex;

        if (CSceneManager.Instance == null)
        {
            Debug.LogWarning("[ElevatorScreen] CSceneManager가 없어 이동하지 않습니다. (고른 층: " + floor + ")");
            return;
        }

        Debug.Log("[ElevatorScreen] 출발: " + floor + "층");
        CCombatManager.SetPendingFloorIndex(floor);

        // 사운드 매니저는 타이틀 씬에서 시작해야 있으므로, 없으면 소리만 건너뛴다
        if (CSoundControllerUI.Instance != null)
        {
            CSoundControllerUI.Instance.PlayUISound(EUISound.Elevator);
        }

        CSceneManager.Instance.LoadScene(ESceneName.Stage);
    }

    /// <summary>
    /// 클리어한 가장 깊은 층. 없으면 NoRecord
    /// </summary>
    private int GetHighestClearedFloor()
    {
        CStageProgressManager progress = CStageProgressManager.Instance;
        return progress != null ? progress.HighestClearedFloor : NoRecord;
    }

    // 층 번호로 찾기. 없으면 null
    private CStageDataSO FindStage(int floor)
    {
        CStageProgressManager progress = CStageProgressManager.Instance;
        return progress != null ? progress.GetStageByFloor(floor) : null;
    }

    #region 입력
    private void SubscribeInput()
    {
        CCampInputHandler input = CCampInputHandler.Instance;

        if (input != null)
        {
            input.OnNextFloor += HandleDepartKey;
        }
    }

    private void UnsubscribeInput()
    {
        CCampInputHandler input = CCampInputHandler.Instance;

        if (input != null)
        {
            input.OnNextFloor -= HandleDepartKey;
        }
    }

    // NextFloor 입력: 출발. 위에 다른 창이 있으면 무시한다
    private void HandleDepartKey()
    {
        if (CBackKeyStack.IsTop(this))
        {
            Depart();
        }
    }
    #endregion
}
