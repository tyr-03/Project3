using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
- 대기 시간은 ‹ › 버튼(또는 값 버튼)으로 즉시 / 5초 / 10초 중에서 고른다.
- 패널이 켜질 때마다 저장된 값을 UI에 채우고, 꺼질 때 바뀐 값을 저장한다.
- 값을 바꾸면 CCombatSettings.OnChanged가 나가고, CCombatUIBinder가 받아 전투 매니저(SetAutoAdvance·SetAutoAdvanceDelay)에 넘긴다.
*/
#endregion
/// <summary>
/// 전투 설정 패널(자동 진행 켜기·끄기, 다음 스테이지까지 대기 시간).
/// 사용 방법
///  - CombatPauseUI 프리팹 안에 있고, 뒤로·닫기는 OnBackRequested / OnCloseRequested로 CPauseMenu에 알린다.
///  - 고른 값은 Shared/Settings의 CCombatSettings.AutoAdvance / AutoAdvanceDelay에 저장된다. 값이 필요한 쪽은 거기서 읽는다.
///    (바뀐 값은 CCombatUIBinder가 전투 매니저에 넘긴다)
/// </summary>
public class CCombatSettingsPanel : MonoBehaviour
{
    #region 상수
    // 대기 시간 글자 (0초는 "즉시", 나머지는 "5초")
    private const string ImmediateText = "즉시";
    private const string SecondsFormat = "{0}초";

    // 설정에 따른 승리 후 동작 설명
    // 바뀌는 부분은 하늘색으로 강조
    private const string RepeatDescription = "승리하면 <style=Accent>현재 스테이지를 반복</style>합니다.";
    private const string ImmediateDescription = "승리하면 <style=Accent>바로 다음 스테이지</style>로 이동합니다.";
    private const string DelayDescriptionFormat = "승리하면 확인 창이 열리고 <style=Accent>{0}초 후</style> 다음 스테이지로 이동합니다.";
    #endregion

    #region 인스펙터
    [Header("버튼")]
    [SerializeField] private Button _backButton;
    [SerializeField] private Button _closeButton;

    [Header("자동 진행")]
    [SerializeField] private Toggle _autoAdvanceToggle;
    [SerializeField] private Button _previousDelayButton;   // ‹ 버튼
    [SerializeField] private Button _nextDelayButton;       // › 버튼
    [SerializeField] private Button _delayValueButton;      // 가운데 값 자체도 누르면 다음 값으로 넘어간다
    [SerializeField] private TMP_Text _delayValue;
    [SerializeField] private TMP_Text _delayDescription;
    [Tooltip("자동 진행이 꺼지면 흐리게 만들 대기 시간 줄. 없어도 된다")]
    [SerializeField] private CanvasGroup _delayRowGroup;
    [Tooltip("자동 진행이 꺼졌을 때 대기 시간 줄의 투명도")]
    [SerializeField, Range(0f, 1f)] private float _disabledRowAlpha = 0.45f;
    #endregion

    #region 내부 변수
    // 고른 대기 시간의 AutoAdvanceDelays 번호
    private int _delayIndex;
    #endregion

    #region 이벤트
    public event Action OnBackRequested;
    public event Action OnCloseRequested;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_backButton == null || _closeButton == null || _autoAdvanceToggle == null || _previousDelayButton == null
            || _nextDelayButton == null || _delayValueButton == null || _delayValue == null || _delayDescription == null)
        {
            Debug.LogError("[CombatSettingsPanel] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        _backButton.onClick.AddListener(OnClickBack);
        _closeButton.onClick.AddListener(OnClickClose);
        _autoAdvanceToggle.onValueChanged.AddListener(OnAutoAdvanceChanged);
        _previousDelayButton.onClick.AddListener(OnClickPreviousDelay);
        _nextDelayButton.onClick.AddListener(OnClickNextDelay);
        _delayValueButton.onClick.AddListener(OnClickNextDelay);
        #endregion
    }

    private void OnEnable()
    {
        // 변경 이벤트 없이 값만 설정
        _autoAdvanceToggle.SetIsOnWithoutNotify(CCombatSettings.AutoAdvance);

        // 저장된 초가 배열 몇 번째인지 (못 찾으면 0번째)
        _delayIndex = Mathf.Max(0, Array.IndexOf(CCombatSettings.AutoAdvanceDelays, CCombatSettings.AutoAdvanceDelay));
        RefreshDelayRow();
    }

    private void OnDisable()
    {
        // 닫힐 때 디스크에 저장
        CCombatSettings.Save();
    }
    #endregion

    private void OnClickBack()
    {
        OnBackRequested?.Invoke();
    }

    private void OnClickClose()
    {
        OnCloseRequested?.Invoke();
    }

    /// <summary>
    /// 자동 진행 토글 변경. 값을 기록하고 대기 시간 줄을 켜거나 막는다.
    /// </summary>
    private void OnAutoAdvanceChanged(bool isOn)
    {
        CCombatSettings.AutoAdvance = isOn;
        RefreshDelayRow();
    }

    private void OnClickPreviousDelay()
    {
        SelectDelay(-1);
    }

    private void OnClickNextDelay()
    {
        SelectDelay(1);
    }

    // 앞뒤로 순환하며 고름
    private void SelectDelay(int direction)
    {
        int count = CCombatSettings.AutoAdvanceDelays.Length;

        /*
        순환 인덱스: (현재 + 방향 + 개수) % 개수
        - 마지막에서 +1 → 처음, 처음에서 -1 → 마지막
        - 개수를 더해 음수가 되지 않게 함
        */
        _delayIndex = (_delayIndex + direction + count) % count;
        CCombatSettings.AutoAdvanceDelay = CCombatSettings.AutoAdvanceDelays[_delayIndex];
        RefreshDelayRow();
    }

    // 대기 시간 줄과 설명 갱신. 자동 진행이 꺼져 있으면 대기 시간을 막음
    private void RefreshDelayRow()
    {
        bool isOn = CCombatSettings.AutoAdvance;
        int delay = CCombatSettings.AutoAdvanceDelays[_delayIndex];

        _previousDelayButton.interactable = isOn;
        _nextDelayButton.interactable = isOn;
        _delayValueButton.interactable = isOn;

        if (_delayRowGroup != null)
        {
            _delayRowGroup.alpha = isOn ? 1f : _disabledRowAlpha;
        }

        _delayValue.text = delay == 0 ? ImmediateText : string.Format(SecondsFormat, delay);

        // 설정에 따라 승리 후 동작 설명
        if (!isOn)
        {
            _delayDescription.text = RepeatDescription;
        }
        else if (delay == 0)
        {
            _delayDescription.text = ImmediateDescription;
        }
        else
        {
            _delayDescription.text = string.Format(DelayDescriptionFormat, delay);
        }
    }
}
