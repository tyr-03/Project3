using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 전투 설정 패널(자동 진행)의 값 표시와 입력 처리를 담당한다.
/// - 대기 시간은 ‹ › 버튼(또는 값 버튼)으로 즉시 / 5초 / 10초 중에서 고른다.
/// - 패널이 켜질 때마다 저장된 값을 UI에 채우고, 꺼질 때 바뀐 값을 저장한다.
/// TODO: 자동진행 관련 로직 진행시 반영한다.
/// </summary>
public class CCombatSettingsPanel : MonoBehaviour
{
    #region 상수
    /// <summary>
    /// TODO : 문구 수정 필요시 RefreshDelayRow()의 문자열 확인
    /// </summary>
    private const string ImmediateText = "즉시";
    #endregion

    #region 인스펙터
    [Header("버튼")]
    [SerializeField] private Button _backButton;
    [SerializeField] private Button _closeButton;

    [Header("자동 진행")]
    [SerializeField] private Toggle _autoAdvanceToggle;
    [SerializeField] private Button _previousDelayButton;
    [SerializeField] private Button _nextDelayButton;
    [SerializeField] private Button _delayValueButton;
    [SerializeField] private TMP_Text _delayValue;
    [SerializeField] private TMP_Text _delayDescription;
    #endregion

    #region 내부 변수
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
        _backButton.onClick.AddListener(OnBackClicked);
        _closeButton.onClick.AddListener(OnCloseClicked);
        _autoAdvanceToggle.onValueChanged.AddListener(OnAutoAdvanceChanged);
        _previousDelayButton.onClick.AddListener(OnPreviousDelayClicked);
        _nextDelayButton.onClick.AddListener(OnNextDelayClicked);
        _delayValueButton.onClick.AddListener(OnNextDelayClicked);
        #endregion
    }

    private void OnEnable()
    {
        // SetIsOnWithoutNotify는 값만 바꾸고 변경 이벤트를 발생시키지 않는다.
        _autoAdvanceToggle.SetIsOnWithoutNotify(CCombatSettings.AutoAdvance);
        _delayIndex = Mathf.Max(0, Array.IndexOf(CCombatSettings.AutoAdvanceDelays, CCombatSettings.AutoAdvanceDelay));
        RefreshDelayRow();
    }

    private void OnDisable()
    {
        // 패널이 닫힐 때 바뀐 설정을 디스크에 저장한다.
        CCombatSettings.Save();
    }
    #endregion

    private void OnBackClicked()
    {
        OnBackRequested?.Invoke();
    }

    private void OnCloseClicked()
    {
        OnCloseRequested?.Invoke();
    }

    private void OnAutoAdvanceChanged(bool isOn)
    {
        CCombatSettings.AutoAdvance = isOn;
        RefreshDelayRow();
    }

    private void OnPreviousDelayClicked()
    {
        SelectDelay(-1);
    }

    private void OnNextDelayClicked()
    {
        SelectDelay(1);
    }

    // 목록에서 앞뒤로 옮겨 고른다. 끝에서 넘기면 처음으로 돌아간다.
    private void SelectDelay(int direction)
    {
        int count = CCombatSettings.AutoAdvanceDelays.Length;
        _delayIndex = (_delayIndex + direction + count) % count;
        CCombatSettings.AutoAdvanceDelay = CCombatSettings.AutoAdvanceDelays[_delayIndex];
        RefreshDelayRow();
    }

    // 대기 시간 줄과 설명 문구를 갱신한다. 자동 진행이 꺼져 있으면 대기 시간을 고를 수 없게 막는다.
    private void RefreshDelayRow()
    {
        bool isOn = CCombatSettings.AutoAdvance;
        int delay = CCombatSettings.AutoAdvanceDelays[_delayIndex];

        _previousDelayButton.interactable = isOn;
        _nextDelayButton.interactable = isOn;
        _delayValueButton.interactable = isOn;
        _delayValue.text = delay == 0 ? ImmediateText : delay + "초";

        if (!isOn)
        {
            _delayDescription.text = "승리하면 현재 스테이지를 반복합니다.";
        }
        else if (delay == 0)
        {
            _delayDescription.text = "승리하면 바로 다음 스테이지로 이동합니다.";
        }
        else
        {
            _delayDescription.text = "승리하면 확인 창을 보여 주고 " + delay + "초 후 다음 스테이지로 이동합니다.";
        }
    }
}
