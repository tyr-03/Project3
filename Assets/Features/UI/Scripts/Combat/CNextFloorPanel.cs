using System;
using UnityEngine;
using TMPro;

#region 상세 설명
/*
- 반복 모드는 전투 쪽 CCombatManager가 갖는다. OnRepeatModeChanged를 받아 패널을 보이거나 숨긴다.
- 다음 층이 없으면(마지막 층) 반복 중이어도 숨긴다. 반복 모드가 켜진 뒤에 층이 바뀔 수 있어 스테이지 시작 때도 다시 확인한다.
- 버튼은 길게 누르는 버튼 부품(UIHoldButton: CHoldButton + CHoldGauge)이다. 마우스, 터치로 끝까지 누르면 OnHoldCompleted가 온다.
- NextFloor 입력(길게 누르기)은 버튼이 선택되지 않아도 동작해야 하므로 입력 액션의 Hold(1.2초)가 처리한다. (CCombatInputHandler.OnNextFloor)
  키를 누르는 정도는 게이지의 ExternalProgress로 넘겨 같은 게이지에 보여 준다. (이름 칸이 왼쪽부터 주황으로 차오름)
*/
#endregion
/// <summary>
/// 반복 모드이고 다음 층이 있을 때만 보이는 "다음 층 도전" 버튼
/// 사용 방법
///  - CombatHUD 프리팹에 있고 버튼 부품을 연결한다. 전투 매니저는 CCombatUIBinder가 Bind(전투 매니저)로 넘겨 준다.
///  - 다음 층으로 가야 할 때 OnNextFloorRequested를 보낸다. CCombatUIBinder가 받아 CCombatManager.ChallengeNextFloor()를 부른다.
/// </summary>
public class CNextFloorPanel : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private GameObject _panelRoot;     // 버튼 묶음 (이 오브젝트의 자식)
    [SerializeField] private CHoldButton _holdButton;   // "다음 층 도전" 버튼 (확정 모드, 1.2초 — 입력 액션의 Hold 시간과 맞춘다)
    [SerializeField] private CHoldGauge _holdGauge;     // 이름 칸을 채우는 게이지

    [Header("도전 확정 표시 (없어도 됨)")]
    [SerializeField] private TMP_Text _buttonLabel;
    [SerializeField] private GameObject _confirmedFrame;    // 확정되면 켜지는 밝은 테두리
    #endregion

    #region 상수
    private const string NextFloorText = "다음 층 도전";
    private const string ConfirmedText = "도전 확정";
    #endregion

    #region 내부 변수
    private CCombatManager _combatManager;  // Binder가 넘겨 줌 (반복 모드를 읽고 구독)
    #endregion

    #region 이벤트
    public event Action OnNextFloorRequested;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_panelRoot == null || _holdButton == null || _holdGauge == null)
        {
            Debug.LogError("[NextFloorPanel] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        // 자식 버튼이라 한 번만 등록
        _holdButton.OnHoldCompleted += HandleNextFloor;
    }

    private void OnEnable()
    {
        // 전투 매니저의 반복 모드를 구독하고, 켜지는 순간의 상태로 한 번 그림
        if (_combatManager != null)
        {
            _combatManager.OnRepeatModeChanged -= HandleRepeatChanged;
            _combatManager.OnRepeatModeChanged += HandleRepeatChanged;
            _combatManager.OnStageStarted -= HandleStageStarted;
            _combatManager.OnStageStarted += HandleStageStarted;
            RefreshPanel();
        }

        // 입력 처리기는 실행 순서가 앞서 있어 OnEnable에서 바로 구독할 수 있다
        SubscribeInput();
    }

    private void OnDisable()
    {
        if (_combatManager != null)
        {
            _combatManager.OnRepeatModeChanged -= HandleRepeatChanged;
            _combatManager.OnStageStarted -= HandleStageStarted;
        }

        UnsubscribeInput();
    }

    private void OnDestroy()
    {
        if (_holdButton != null)
        {
            _holdButton.OnHoldCompleted -= HandleNextFloor;
        }
    }

    private void Update()
    {
        // 패널이 보일 때만 NextFloor 입력을 누르는 정도를 게이지에 넘김 (매 프레임 바뀌는 값)
        if (!_panelRoot.activeSelf)
        {
            return;
        }

        CCombatInputHandler input = CCombatInputHandler.Instance;
        _holdGauge.ExternalProgress = input != null ? input.NextFloorHoldProgress : 0.0f;
    }
    #endregion

    /// <summary>
    /// 반복 모드를 읽을 전투 매니저를 정한다. (CCombatUIBinder가 이 부품의 OnEnable보다 먼저 부름)
    /// </summary>
    /// <param name="combatManager">씬의 전투 매니저</param>
    public void Bind(CCombatManager combatManager)
    {
        // 참조만 저장, 구독은 OnEnable에서
        _combatManager = combatManager;
    }

    // OnRepeatModeChanged 이벤트를 받았을 때
    private void HandleRepeatChanged(bool isRepeating)
    {
        RefreshPanel();
    }

    // OnStageStarted 이벤트를 받았을 때
    private void HandleStageStarted(CStageDataSO stage)
    {
        RefreshPanel();
    }

    /// <summary>
    /// 다음 층에 도전할 수 있을 때만 패널을 보여 준다.
    /// </summary>
    private void RefreshPanel()
    {
        _panelRoot.SetActive(CanChallenge());
        SetConfirmed(false);
    }

    // 반복 중이고 다음 층이 있으면 true
    private bool CanChallenge()
    {
        return _combatManager != null && _combatManager.IsRepeating && _combatManager.HasNextStage;
    }

    // 길게 눌러 도전을 확정하면 "도전 확정"으로 바꾸고 테두리를 밝힌다
    // 도전이 시작되면 반복이 꺼지면서 RefreshPanel이 원래 문구로 되돌린다
    private void SetConfirmed(bool confirmed)
    {
        if (_buttonLabel != null)
        {
            _buttonLabel.text = confirmed ? ConfirmedText : NextFloorText;
        }

        if (_confirmedFrame != null)
        {
            _confirmedFrame.SetActive(confirmed);
        }
    }

    /// <summary>
    /// 다음 층 도전 요청. 키 입력(OnNextFloor)과 버튼 길게 누르기 완료가 모두 여기로 온다.
    /// </summary>
    private void HandleNextFloor()
    {
        // 반복 중이 아니거나 다음 층이 없으면 무시
        if (!CanChallenge())
        {
            return;
        }

        Debug.Log("[NextFloorPanel] 다음 층 도전 요청");
        SetConfirmed(true);
        OnNextFloorRequested?.Invoke();

        // 아직 반복 중이면 도전이 시작되지 않은 것
        if (_combatManager.IsRepeating)
        {
            SetConfirmed(false);
        }
    }

    /// <summary>
    /// 다음 층 키 입력을 구독한다. (중복 방지 -= 후 +=)
    /// </summary>
    private void SubscribeInput()
    {
        CCombatInputHandler input = CCombatInputHandler.Instance;

        if (input == null)
        {
            return;
        }

        input.OnNextFloor -= HandleNextFloor;
        input.OnNextFloor += HandleNextFloor;
    }

    private void UnsubscribeInput()
    {
        CCombatInputHandler input = CCombatInputHandler.Instance;

        if (input == null)
        {
            return;
        }

        input.OnNextFloor -= HandleNextFloor;
    }
}
