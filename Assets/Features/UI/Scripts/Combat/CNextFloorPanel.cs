using System;
using UnityEngine;

#region 상세 설명
/*
- 반복 모드 여부는 승리 처리 CStageClearPanel.IsRepeating을 매 프레임 확인한다. (반복 상태 변경 이벤트가 없음, 같은 UI끼리 확인)
- 버튼은 길게 누르는 버튼 부품(UIHoldButton: CHoldButton + CHoldGauge)이다. 마우스·터치로 끝까지 누르면 OnHoldCompleted가 온다.
- 키(E · R3 길게)는 버튼이 선택되지 않아도 동작해야 하므로 입력 액션의 Hold(1.2초)가 처리한다. (CCombatInputHandler.OnNextFloor)
  키를 누르는 정도는 게이지의 ExternalProgress로 넘겨 같은 테두리 게이지에 보여 준다.
*/
#endregion
/// <summary>
/// 반복 모드일 때만 보이는 "반복 중" 표시와 "다음 층 도전" 패널
/// 사용 방법
///  - CombatHUD 프리팹에 있고 승리 창(CStageClearPanel)과 버튼 부품을 연결한다.
///  - 다음 층으로 가야 할 때 OnNextFloorRequested를 보낸다. CCombatUIBinder가 받아 다음 스테이지 요청으로 바꾼다.
/// </summary>
public class CNextFloorPanel : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private CStageClearPanel _stageClearPanel;
    [SerializeField] private GameObject _panelRoot;     // "반복 중" + 버튼 묶음 (이 오브젝트의 자식)
    [SerializeField] private CHoldButton _holdButton;   // "다음 층 도전" 버튼 (확정 모드, 1.2초 — 입력 액션의 Hold 시간과 맞춘다)
    [SerializeField] private CHoldGauge _holdGauge;     // 버튼 테두리 게이지
    #endregion

    #region 내부 변수
    private bool _isStarted;            // Start가 불렸는지 (입력 구독 시점 판단용)
    #endregion

    #region 이벤트
    public event Action OnNextFloorRequested;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_stageClearPanel == null || _panelRoot == null || _holdButton == null || _holdGauge == null)
        {
            Debug.LogError("[NextFloorPanel] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        // 자식 버튼이라 한 번만 등록
        _holdButton.OnHoldCompleted += RequestNextFloor;
    }

    private void Start()
    {
        // 입력 핸들러 Instance가 준비된 뒤 Start에서 첫 구독
        _isStarted = true;
        SubscribeInput();
    }

    private void OnEnable()
    {
        if (_isStarted)
        {
            SubscribeInput();
        }
    }

    private void OnDisable()
    {
        UnsubscribeInput();
    }

    private void OnDestroy()
    {
        if (_holdButton != null)
        {
            _holdButton.OnHoldCompleted -= RequestNextFloor;
        }
    }

    private void Update()
    {
        bool isRepeating = _stageClearPanel.IsRepeating;

        // 반복 상태가 바뀌었을 때만 표시 변경 (반복 상태 이벤트가 없어 매 프레임 확인)
        if (_panelRoot.activeSelf != isRepeating)
        {
            _panelRoot.SetActive(isRepeating);
        }

        if (!isRepeating)
        {
            return;
        }

        // 키(E)를 누르는 정도를 게이지에 넘김
        var input = CCombatInputHandler.Instance;
        _holdGauge.ExternalProgress = input != null ? input.NextFloorHoldProgress : 0.0f;
    }
    #endregion

    /// <summary>
    /// 다음 층 도전 요청. 키 입력(OnNextFloor)과 버튼 길게 누르기 완료가 모두 여기로 온다.
    /// </summary>
    private void RequestNextFloor()
    {
        // 반복 중이 아니면 무시
        if (!_stageClearPanel.IsRepeating)
        {
            return;
        }

        _stageClearPanel.StopRepeat();
        Debug.Log("[NextFloorPanel] 다음 층 도전 요청");
        OnNextFloorRequested?.Invoke();
    }

    /// <summary>
    /// 다음 층 키 입력을 구독한다. (중복 방지 -= 후 +=)
    /// </summary>
    private void SubscribeInput()
    {
        var input = CCombatInputHandler.Instance;

        if (input == null)
        {
            return;
        }

        input.OnNextFloor -= RequestNextFloor;
        input.OnNextFloor += RequestNextFloor;
    }

    private void UnsubscribeInput()
    {
        var input = CCombatInputHandler.Instance;

        if (input == null)
        {
            return;
        }

        input.OnNextFloor -= RequestNextFloor;
    }
}
