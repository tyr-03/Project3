using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

#region 상세 설명
/*
- × 버튼: 메뉴로 돌아가기 (OnCancelRequested)
- 계속 전투: 일시정지를 닫고 전투로 (OnContinueRequested)
- 캠프로 돌아가기: 길게 눌러야 복귀 요청 (OnReturnRequested). 실수로 한 번 눌러 전투를 끝내지 않게 하려고
  길게 누르는 버튼 부품(CHoldButton 확정 모드 + CHoldGauge)을 쓴다. 마우스·터치, 선택 후 Enter · A를 누르고 있기 모두 된다.
- 캠프 복귀 실제 처리는 CPauseMenu.OnCampReturnRequested 구독자가 맡는다. (CPauseMenu의 TODO 참고)
*/
#endregion
/// <summary>
/// 일시정지 메뉴의 캠프 복귀 확인 창. 버튼 입력을 이벤트로만 알리고, 복귀할 수 없으면 복귀 버튼을 막는다.
/// 사용 방법
///  - CombatPauseUI 프리팹 안에 있고 CPauseMenu가 Open(복귀 가능 여부) / Close()를 부른다.
///  - 결과는 OnCancelRequested(메뉴로) / OnContinueRequested(전투로) / OnReturnRequested(복귀)로 알린다.
/// </summary>
public class CCampConfirmPanel : MonoBehaviour
{
    #region 상수
    // TODO: 게임 진행 시스템과 연결되면 제거하고 코드 수정, CampConfirmPanel.prefab 적용
    private const string UnavailableMessage = "캠프 복귀는 아직 사용할 수 없습니다.";
    #endregion

    #region 인스펙터
    [SerializeField] private Button _cancelButton;
    [SerializeField] private Button _continueButton;
    [SerializeField] private Button _returnButton;            // 막기(interactable)·선택 표시용
    [SerializeField] private CHoldButton _returnHoldButton;   // 같은 버튼의 길게 누르기
    [SerializeField] private TMP_Text _messageLabel;
    #endregion

    #region 이벤트
    public event Action OnCancelRequested;
    public event Action OnContinueRequested;
    public event Action OnReturnRequested;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_cancelButton == null || _continueButton == null || _returnButton == null || _returnHoldButton == null
            || _messageLabel == null)
        {
            Debug.LogError("[CampConfirmPanel] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        // 자식 버튼이라 한 번만 등록
        _cancelButton.onClick.AddListener(OnCancelClicked);
        _continueButton.onClick.AddListener(OnContinueClicked);
        // 복귀는 길게 누르기를 끝까지 했을 때만
        _returnHoldButton.OnHoldCompleted += OnReturnClicked;
        #endregion
    }
    #endregion

    /// <summary>
    /// TODO: 게임 진행 시스템 진행시 수정
    /// 창을 연다. canReturn이 false면 복귀 버튼을 누를 수 없게 하고 안내 문구를 보여 준다.
    /// </summary>
    /// <param name="canReturn">캠프 복귀를 처리할 곳이 있는지</param>
    public void Open(bool canReturn)
    {
        // 복귀할 수 없으면 버튼을 막고 안내 문구 표시
        _returnButton.interactable = canReturn;
        _messageLabel.text = UnavailableMessage;
        _messageLabel.gameObject.SetActive(!canReturn);
        gameObject.SetActive(true);
    }

    public void Close()
    {
        gameObject.SetActive(false);
    }

    private void OnCancelClicked()
    {
        OnCancelRequested?.Invoke();
    }

    private void OnContinueClicked()
    {
        OnContinueRequested?.Invoke();
    }

    private void OnReturnClicked()
    {
        OnReturnRequested?.Invoke();
    }
}
