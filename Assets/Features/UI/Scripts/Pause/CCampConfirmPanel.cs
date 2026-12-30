using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
- 뒤로가기: 메뉴로 돌아가기. CPauseMenu가 받아 이 창을 닫는다.
- 계속 전투: 일시정지를 닫고 전투로 (OnContinueRequested)
- 캠프로 돌아가기: 길게 눌러야 복귀 요청 (OnReturnRequested). 실수로 한 번 눌러 전투를 끝내지 않게 하려고
  길게 누르는 버튼 부품(CHoldButton 확정 모드 + CHoldGauge)을 쓴다. 마우스, 터치, 선택 후 확인 입력을 누르고 있기 모두 된다.
- 캠프 복귀 실제 처리(씬 전환)는 현재 CPauseMenu에서 맡는다.
- 획득 재화는 CPauseMenu가 Open에 넘겨 준 값을 그대로 표시한다. 코어는 0이면 숨긴다.
- 복귀할 수 없으면 획득 재화 대신 안내 문구를 보여 준다.
*/
#endregion
/// <summary>
/// 일시정지 메뉴의 캠프 복귀 확인 창. 버튼 입력을 이벤트로만 알리고, 복귀할 수 없으면 복귀 버튼을 막는다.
/// 사용 방법
///  - CombatPauseUI 프리팹 안에 있고 CPauseMenu가 Open(복귀 가능 여부, 획득 물질, 획득 코어) / Close()를 부른다.
///  - 결과는 OnContinueRequested(전투로) / OnReturnRequested(복귀)로 알린다.
/// </summary>
public class CCampConfirmPanel : MonoBehaviour
{
    #region 상수
    private const string RewardText = "획득한 자원";
    private const string UnavailableMessage = "캠프 복귀는 아직 사용할 수 없습니다.";
    private const string AmountFormat = "+{0:N0}";
    #endregion

    #region 인스펙터
    [SerializeField] private Button _continueButton;
    [SerializeField] private Button _returnButton;            // 막기(interactable), 선택 표시용
    [SerializeField] private CHoldButton _returnHoldButton;   // 같은 버튼의 길게 누르기
    [SerializeField] private TMP_Text _messageLabel;        // "획득한 자원" 또는 복귀할 수 없다는 안내
    [SerializeField] private GameObject _matterReward;      // 물질 아이콘과 수
    [SerializeField] private TMP_Text _matterAmountLabel;   // 획득한 복제 물질 수
    [SerializeField] private TMP_Text _coreAmountLabel;     // 획득한 복제 코어 수
    [SerializeField] private GameObject _coreReward;        // 코어 아이콘과 수 (획득했을 때만 보임)
    #endregion

    #region 이벤트
    public event Action OnContinueRequested;
    public event Action OnReturnRequested;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_continueButton == null || _returnButton == null || _returnHoldButton == null
            || _messageLabel == null || _matterReward == null || _matterAmountLabel == null || _coreAmountLabel == null
            || _coreReward == null)
        {
            Debug.LogError("[CampConfirmPanel] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        // 자식 버튼이라 한 번만 등록
        _continueButton.onClick.AddListener(OnClickContinue);
        // 복귀는 길게 누르기를 끝까지 했을 때만
        _returnHoldButton.OnHoldCompleted += HandleReturnHoldCompleted;
        #endregion
    }
    #endregion

    /// <summary>
    /// 창을 연다. canReturn이 false면 복귀 버튼을 누를 수 없게 하고 안내 문구를 보여 준다.
    /// </summary>
    /// <param name="canReturn">캠프로 돌아갈 수 있는지 (씬 전환 매니저가 있는지)</param>
    /// <param name="matter">이번 전투에서 획득한 복제 물질</param>
    /// <param name="core">이번 전투에서 획득한 복제 코어</param>
    public void Open(bool canReturn, int matter, int core)
    {
        _matterAmountLabel.text = string.Format(AmountFormat, matter);
        _coreAmountLabel.text = string.Format(AmountFormat, core);

        // 복귀할 수 없으면 버튼을 막고 안내 문구만 표시
        _returnButton.interactable = canReturn;
        _messageLabel.text = canReturn ? RewardText : UnavailableMessage;
        _matterReward.SetActive(canReturn);
        _coreReward.SetActive(canReturn && core > 0);
        gameObject.SetActive(true);
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }

    private void OnClickContinue()
    {
        OnContinueRequested?.Invoke();
    }

    private void HandleReturnHoldCompleted()
    {
        OnReturnRequested?.Invoke();
    }
}
