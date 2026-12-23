using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[화면 구성]
  위  : 제목, 최고 기록
  왼쪽: 층 목록. 맨 위가 다음 층(미도전), 그 아래로 최고 클리어 층부터 낮은 층 순서
  오른쪽: 고른 층의 상세 (목표 처치 수, 적 강도, 좀비 웨이브, 클리어 보상, 출현 적)
  아래: 입력 안내, [출발] 버튼
- 열면 커서가 최고 클리어 층에 있다. 클리어한 층이 없으면 다음 층(첫 층)에 있다.
- 0층은 아직 클리어하지 않았을 때만 다음 층으로 보인다. 클리어한 층 목록과 최고 기록에는 넣지 않는다. (FirstFloor부터)
- 출현 적은 클리어한 층만 공개하고, 다음 층은 "?"로 보여 준다.
- 출현 적은 종류(EnemyType)별로 한 칸에 묶고, 비중은 그 종류의 합이다. (전체 대비)
- 종류가 칸보다 많으면 일반 좀비를 빼고 특수 좀비만 비중이 큰 순서로 보여 준다.
  특수 좀비만으로도 넘치면 마지막 칸에 나머지 종류를 모아 "그 외 특수 좀비 N종"으로 보여 준다.

[출발]
고른 층으로 전투 씬에 들어간다. 클리어한 층이면 반복 사냥, 다음 층이면 도전이다.
씬 전환은 CSceneManager(SceneLoadManager 프리팹)가 맡는다. 씬에 없으면 이동하지 않고 경고만 남긴다.
출발 입력은 줄의 확인 입력·더블클릭, [출발] 버튼, 게임 단축키 NextFloor(CCampInputHandler) 세 가지다.

[데이터]
UI는 매니저가 주는 값만 보여 준다.
- 층 목록: CStageProgressManager.Stages
- 최고 클리어 층: CStageProgressManager.HighestClearedFloor
*/
#endregion
/// <summary>
/// 캠프 엘리베이터 구역에서 여는 층 선택 화면. 층 목록·상세를 보여 주고 고른 층으로 출발한다.
/// 사용 방법
///  - UIElevator 프리팹에 있다. 캠프 구역 줄(CCampSlot)의 _screen에 연결하면 그 구역을 열 때 열린다.
///  - 코드에서는 Open() / Close(). 층 줄은 UIElevatorFloorRow 프리팹을 _rowPrefab에 연결한다.
/// </summary>
public class CElevatorScreen : CCampScreen
{
    #region 상수
    // 층 이름 (줄과 상세가 같이 씀)
    public const string FloorFormat = "B{0}";
    public const string TopText = "최고 클리어";
    public const string ClearedText = "클리어";
    public const string NotClearedText = "미도전";

    // 클리어 기록으로 보여 주는 가장 얕은 층 (캠프 진행 패널과 같이 씀)
    public const int FirstFloor = 1;

    private const string TitleText = "엘리베이터";
    private const string RecordFormat = "최고 기록　<style=Gold>{0} 클리어</style>";
    private const string NoRecordText = "최고 기록　<style=Gold>없음</style>";
    private const string EmptyText = "층 정보가 없습니다.";
    private const string DetailTitleFormat = "{0} 상세";
    private const string StrengthFormat = "× {0:0.##}";
    private const string HordeFormat = "있음 (진행 {0:0}%부터 {1:0}초)";               // 게이지가 없을 때
    private const string HordeStartFormat = "{0:0}% <size=19>시작</size>";             // 게이지가 있을 때
    private const string HordeDurationFormat = "{0:0}초 지속";
    private const string NoHordeText = "없음";
    private const string RewardFormat = "복제 코어 {0}";
    private const string EnemyTitleText = "출현 적";
    private const string SpecialTitleText = "출현 적 · 특수 좀비";
    private const string DepartText = "출발";
    private const string RepeatFormat = "{0} 반복 사냥";
    private const string ChallengeFormat = "{0} 도전";
    private const string HintFormat = "{Menu/Back} 뒤로    {UI/Navigate:up} 층 선택    {Gameplay/NextFloor} 출발";

    private const int NoRecord = -1;        // 클리어한 층이 없을 때
    #endregion

    #region 인스펙터
    [Header("위")]
    [SerializeField] private TMP_Text _titleLabel;
    [SerializeField] private TMP_Text _recordLabel;

    [Header("왼쪽 층 목록")]
    [SerializeField] private CElevatorFloorRow _rowPrefab;
    [SerializeField] private Transform _rowParent;
    [SerializeField] private TMP_Text _emptyLabel;

    [Header("오른쪽 상세")]
    [SerializeField] private GameObject _detailRoot;
    [SerializeField] private TMP_Text _detailTitleLabel;
    [SerializeField] private TMP_Text _detailStateLabel;
    [Tooltip("목표 처치 수, 적 강도, 좀비 웨이브, 클리어 보상 순서")]
    [SerializeField] private TMP_Text[] _infoTitles;
    [SerializeField] private TMP_Text[] _infoValues;
    [SerializeField] private TMP_Text _enemyTitleLabel;
    [SerializeField] private CElevatorEnemySlot[] _enemySlots;

    [Header("상세 꾸밈 (없어도 됨)")]
    [Tooltip("상태 글자 테두리. 색은 _stateColors")]
    [SerializeField] private Graphic _detailStateFrame;
    [Tooltip("EElevatorFloorState 순서(Next, Top, Cleared). 상태 글자와 테두리 색")]
    [SerializeField] private Color[] _stateColors;
    [Tooltip("좀비 웨이브 시작 지점 게이지 (Filled). 있으면 웨이브 값을 '60% 시작'으로 줄여 쓴다")]
    [SerializeField] private Image _hordeGauge;
    [Tooltip("게이지 바탕까지 묶은 칸. 웨이브가 없는 층에서 끈다 (없으면 게이지만 끔)")]
    [SerializeField] private GameObject _hordeRoot;
    [Tooltip("게이지 위 시작 지점 표시 (가로 앵커를 진행도에 맞춤)")]
    [SerializeField] private RectTransform _hordeMarker;
    [SerializeField] private TMP_Text _hordeDurationLabel;

    [Header("아래")]
    [SerializeField] private CInputPromptLabel _hintLabel;
    [SerializeField] private Button _departButton;
    [SerializeField] private TMP_Text _departLabel;
    [SerializeField] private TMP_Text _departSubLabel;
    #endregion

    #region 내부 변수
    // 상세 줄 이름 (순서대로 _infoTitles / _infoValues)
    private readonly string[] _infoTitleTexts = { "목표 처치 수", "적 강도", "좀비 웨이브", "클리어 보상" };

    private readonly List<CElevatorFloorRow> _rows = new List<CElevatorFloorRow>();
    private int _rowCount;                  // 지금 쓰는 줄 수 (뒤의 줄은 꺼 둠)
    private CElevatorFloorRow _chosen;      // 오른쪽 상세에 보이는 줄

    // 출현 적을 종류별로 묶을 때 쓰는 목록 (같은 순번끼리 한 쌍)
    private readonly List<EEnemyType> _enemyTypes = new List<EEnemyType>();
    private readonly List<float> _enemyWeights = new List<float>();
    #endregion

    #region 프로퍼티
    // 이 화면이 맨 위 창인지 (위에 다른 창이 있으면 단축키 무시)
    private bool IsTop => CBackKeyStack.IsTop(this);
    #endregion

    #region 이벤트 함수
    protected override void Awake()
    {
        base.Awake();

        #region NullCheck
        if (_titleLabel == null || _recordLabel == null || _rowPrefab == null || _rowParent == null || _emptyLabel == null
            || _detailRoot == null || _detailTitleLabel == null || _detailStateLabel == null
            || _infoTitles == null || _infoTitles.Length != _infoTitleTexts.Length
            || _infoValues == null || _infoValues.Length != _infoTitleTexts.Length
            || _enemyTitleLabel == null || _enemySlots == null || _enemySlots.Length == 0
            || _hintLabel == null || _departButton == null || _departLabel == null || _departSubLabel == null)
        {
            Debug.LogError("[ElevatorScreen] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        _departButton.onClick.AddListener(OnClickDepart);

        // 바뀌지 않는 글자
        _titleLabel.text = TitleText;
        _emptyLabel.text = EmptyText;
        _enemyTitleLabel.text = EnemyTitleText;
        _departLabel.text = DepartText;
        _hintLabel.SetFormat(HintFormat);

        for (int i = 0; i < _infoTitleTexts.Length; i++)
        {
            _infoTitles[i].text = _infoTitleTexts[i];
        }
    }
    #endregion

    #region 열기·닫기
    protected override void OnOpened()
    {
        SubscribeInput();
        Refresh();
    }

    protected override GameObject GetFirstSelected()
    {
        return _chosen != null ? _chosen.gameObject : null;
    }

    protected override void OnClosed()
    {
        UnsubscribeInput();
    }
    #endregion

    /// <summary>
    /// 최고 기록과 층 목록을 다시 읽어 화면을 채운다.
    /// </summary>
    private void Refresh()
    {
        int highest = GetHighestClearedFloor();

        _recordLabel.text = highest >= FirstFloor
            ? string.Format(RecordFormat, string.Format(FloorFormat, highest))
            : NoRecordText;

        _rowCount = 0;
        _chosen = null;

        // 맨 위: 다음 층 (데이터가 없으면 마지막 층까지 깬 것)
        CStageDataSO next = FindStage(highest + 1);

        if (next != null)
        {
            AddRow(next, EElevatorFloorState.Next);
        }

        // 그 아래: 최고 클리어 층부터 낮은 층 순서
        for (int floor = highest; floor >= FirstFloor; floor--)
        {
            CStageDataSO stage = FindStage(floor);

            if (stage == null)
            {
                continue;
            }

            CElevatorFloorRow row = AddRow(stage, floor == highest ? EElevatorFloorState.Top : EElevatorFloorState.Cleared);

            // 처음 고를 줄 = 최고 클리어 층
            if (floor == highest)
            {
                _chosen = row;
            }
        }

        // 남는 줄은 끔 (지우지 않고 다음에 다시 씀)
        for (int i = _rowCount; i < _rows.Count; i++)
        {
            _rows[i].gameObject.SetActive(false);
        }

        bool hasRows = _rowCount > 0;
        _emptyLabel.gameObject.SetActive(!hasRows);
        _detailRoot.SetActive(hasRows);
        _departButton.interactable = hasRows;

        if (!hasRows)
        {
            _departSubLabel.text = string.Empty;
            return;
        }

        // 클리어한 층이 없으면 맨 위(다음 층)를 고름
        ShowDetail(_chosen != null ? _chosen : _rows[0]);
    }

    /// <summary>
    /// 줄 하나를 꺼내 채운다. 모자라면 새로 만든다.
    /// </summary>
    private CElevatorFloorRow AddRow(CStageDataSO stage, EElevatorFloorState state)
    {
        if (_rowCount >= _rows.Count)
        {
            _rows.Add(Instantiate(_rowPrefab, _rowParent));
        }

        CElevatorFloorRow row = _rows[_rowCount];
        _rowCount++;

        row.gameObject.SetActive(true);
        row.transform.SetSiblingIndex(_rowCount - 1);
        row.Setup(stage, state, ShowDetail, HandleRowClicked);
        return row;
    }

    /// <summary>
    /// 고른 줄의 층을 오른쪽 상세에 보여 준다.
    /// </summary>
    private void ShowDetail(CElevatorFloorRow row)
    {
        if (_chosen != null)
        {
            _chosen.SetSelected(false);
        }

        _chosen = row;
        _chosen.SetSelected(true);

        CStageDataSO stage = row.Stage;
        string floorName = string.Format(FloorFormat, stage.FloorIndex);

        _detailTitleLabel.text = string.Format(DetailTitleFormat, floorName);
        _detailStateLabel.text = GetStateText(row.State);
        ApplyStateColor(row.State);

        _infoValues[0].text = stage.TargetKillCount.ToString();
        _infoValues[1].text = string.Format(StrengthFormat, stage.EnemyStatMultiplier);
        ShowHorde(stage);
        _infoValues[3].text = string.Format(RewardFormat, stage.ClearCoreReward);

        // 클리어한 층만 출현 적을 공개
        ShowEnemies(stage, row.State != EElevatorFloorState.Next);

        _departSubLabel.text = string.Format(row.State == EElevatorFloorState.Next ? ChallengeFormat : RepeatFormat, floorName);
    }

    /// <summary>
    /// 좀비 웨이브 줄. 게이지가 연결돼 있으면 "60% 시작 [게이지] 10초 지속", 없으면 한 줄 글자로 쓴다.
    /// </summary>
    private void ShowHorde(CStageDataSO stage)
    {
        bool hasHorde = stage.HordeDuration > 0.0f;
        bool hasGauge = _hordeGauge != null;
        float progress = Mathf.Clamp01(stage.HordeTriggerProgress);

        if (!hasHorde)
        {
            _infoValues[2].text = NoHordeText;
        }
        else if (hasGauge)
        {
            _infoValues[2].text = string.Format(HordeStartFormat, progress * 100.0f);
        }
        else
        {
            _infoValues[2].text = string.Format(HordeFormat, stage.HordeTriggerProgress * 100.0f, stage.HordeDuration);
        }

        if (hasGauge)
        {
            (_hordeRoot != null ? _hordeRoot : _hordeGauge.gameObject).SetActive(hasHorde);
            _hordeGauge.fillAmount = progress;
        }

        if (_hordeMarker != null)
        {
            _hordeMarker.anchorMin = new Vector2(progress, _hordeMarker.anchorMin.y);
            _hordeMarker.anchorMax = new Vector2(progress, _hordeMarker.anchorMax.y);
        }

        if (_hordeDurationLabel != null)
        {
            _hordeDurationLabel.gameObject.SetActive(hasHorde);
            _hordeDurationLabel.text = string.Format(HordeDurationFormat, stage.HordeDuration);
        }
    }

    // 상태 글자·테두리 색 (표가 없으면 프리팹 색 그대로)
    private void ApplyStateColor(EElevatorFloorState state)
    {
        int index = (int)state;

        if (_stateColors == null || index >= _stateColors.Length)
        {
            return;
        }

        _detailStateLabel.color = _stateColors[index];

        if (_detailStateFrame != null)
        {
            _detailStateFrame.color = _stateColors[index];
        }
    }

    /// <summary>
    /// 출현 적 칸을 채운다. 남는 칸은 끈다.
    /// </summary>
    private void ShowEnemies(CStageDataSO stage, bool isRevealed)
    {
        float totalWeight = GroupByType(stage.SpawnTable);

        // 종류가 칸보다 많으면 일반 좀비를 빼고 특수 좀비만 비중 순으로 보여 준다
        bool isSpecialOnly = _enemyTypes.Count > _enemySlots.Length;
        if (isSpecialOnly)
        {
            KeepSpecialByWeight();
        }

        _enemyTitleLabel.text = isSpecialOnly ? SpecialTitleText : EnemyTitleText;

        // 특수 좀비만으로도 넘치면 마지막 칸에 나머지를 모은다
        bool hasOthers = _enemyTypes.Count > _enemySlots.Length;
        int typeSlotCount = hasOthers ? _enemySlots.Length - 1 : _enemyTypes.Count;

        float othersWeight = 0.0f;
        for (int i = typeSlotCount; i < _enemyTypes.Count; i++)
        {
            othersWeight += _enemyWeights[i];
        }

        for (int i = 0; i < _enemySlots.Length; i++)
        {
            bool isOthers = hasOthers && i == typeSlotCount;
            bool isUsed = i < typeSlotCount || isOthers;
            _enemySlots[i].gameObject.SetActive(isUsed);

            if (!isUsed)
            {
                continue;
            }

            if (!isRevealed)
            {
                _enemySlots[i].ShowHidden();
            }
            else if (isOthers)
            {
                _enemySlots[i].ShowOthers(_enemyTypes.Count - typeSlotCount, ToPercent(othersWeight, totalWeight));
            }
            else
            {
                _enemySlots[i].ShowEnemy(_enemyTypes[i], ToPercent(_enemyWeights[i], totalWeight));
            }
        }
    }

    /// <summary>
    /// 출현 표를 종류별로 묶어 _enemyTypes / _enemyWeights에 담는다. 전체 비중 합을 돌려준다.
    /// </summary>
    private float GroupByType(IReadOnlyList<EnemySpawnWeight> table)
    {
        _enemyTypes.Clear();
        _enemyWeights.Clear();
        float totalWeight = 0.0f;

        for (int i = 0; i < table.Count; i++)
        {
            if (table[i].EnemyData == null)
            {
                continue;
            }

            EEnemyType type = table[i].EnemyData.EnemyType;
            int index = _enemyTypes.IndexOf(type);

            if (index < 0)
            {
                _enemyTypes.Add(type);
                _enemyWeights.Add(table[i].Weight);
            }
            else
            {
                _enemyWeights[index] += table[i].Weight;
            }

            totalWeight += table[i].Weight;
        }

        return totalWeight;
    }

    /// <summary>
    /// 일반 좀비를 빼고, 남은 특수 좀비를 비중이 큰 순서로 정렬한다.
    /// </summary>
    private void KeepSpecialByWeight()
    {
        int normalIndex = _enemyTypes.IndexOf(EEnemyType.Normal);
        if (normalIndex >= 0)
        {
            _enemyTypes.RemoveAt(normalIndex);
            _enemyWeights.RemoveAt(normalIndex);
        }

        // 선택 정렬: i번째 자리에 남은 것 중 가장 큰 비중을 가져온다
        for (int i = 0; i < _enemyTypes.Count - 1; i++)
        {
            int maxIndex = i;
            for (int j = i + 1; j < _enemyTypes.Count; j++)
            {
                if (_enemyWeights[j] > _enemyWeights[maxIndex])
                {
                    maxIndex = j;
                }
            }

            if (maxIndex == i)
            {
                continue;
            }

            EEnemyType tempType = _enemyTypes[i];
            _enemyTypes[i] = _enemyTypes[maxIndex];
            _enemyTypes[maxIndex] = tempType;

            float tempWeight = _enemyWeights[i];
            _enemyWeights[i] = _enemyWeights[maxIndex];
            _enemyWeights[maxIndex] = tempWeight;
        }
    }

    private float ToPercent(float weight, float totalWeight)
    {
        return totalWeight > 0.0f ? weight / totalWeight * 100.0f : 0.0f;
    }

    // 줄의 확인 입력·더블클릭: 그 층을 고르고 출발
    private void HandleRowClicked(CElevatorFloorRow row)
    {
        ShowDetail(row);
        Depart();
    }

    // 버튼을 눌렀을 때
    private void OnClickDepart()
    {
        Depart();
    }

    /// <summary>
    /// 고른 층으로 전투 씬에 들어간다. 씬 전환은 CSceneManager가 맡는다.
    /// </summary>
    private void Depart()
    {
        if (_chosen == null)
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
        CSceneManager.Instance.LoadScene(ESceneName.Stage);
    }

    /// <summary>
    /// 클리어한 가장 깊은 층. 없으면 NoRecord
    /// </summary>
    private int GetHighestClearedFloor()
    {
        CStageProgressManager progress = CStageProgressManager.Instance;

        if (progress == null)
        {
            return NoRecord;
        }

        return progress.HighestClearedFloor;
    }

    // 층 번호로 찾기. 없으면 null
    private CStageDataSO FindStage(int floor)
    {
        CStageProgressManager progress = CStageProgressManager.Instance;
        return progress != null ? progress.GetStageByFloor(floor) : null;
    }

    private string GetStateText(EElevatorFloorState state)
    {
        switch (state)
        {
            case EElevatorFloorState.Next:
                return NotClearedText;

            case EElevatorFloorState.Top:
                return TopText;

            default:
                return ClearedText;
        }
    }

    #region 입력
    private void SubscribeInput()
    {
        CCampInputHandler input = CCampInputHandler.Instance;

        if (input == null)
        {
            return;
        }

        input.OnNextFloor += HandleDepartKey;
    }

    private void UnsubscribeInput()
    {
        CCampInputHandler input = CCampInputHandler.Instance;

        if (input == null)
        {
            return;
        }

        input.OnNextFloor -= HandleDepartKey;
    }

    // NextFloor 입력: 출발
    private void HandleDepartKey()
    {
        if (IsTop)
        {
            Depart();
        }
    }
    #endregion
}
