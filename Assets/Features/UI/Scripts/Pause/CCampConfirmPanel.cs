using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 캠프 복귀 확인 창. 버튼 입력을 이벤트로 알리고, 복귀할 수 없을 때는 복귀 버튼을 막고 안내 문구를 보여 준다.
/// TODO: 캠프 복귀 실제로 반영하기
/// - × 버튼: 메뉴로 돌아가기 (OnCancelRequested)
/// - 계속 전투: 일시정지를 닫고 전투로 (OnContinueRequested)
/// - 캠프로 돌아가기: 복귀 요청 (OnReturnRequested)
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
    [SerializeField] private Button _returnButton;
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
        if (_cancelButton == null || _continueButton == null || _returnButton == null || _messageLabel == null)
        {
            Debug.LogError("[CampConfirmPanel] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        _cancelButton.onClick.AddListener(OnCancelClicked);
        _continueButton.onClick.AddListener(OnContinueClicked);
        _returnButton.onClick.AddListener(OnReturnClicked);
        #endregion        
    }
    #endregion

    /// <summary>
    /// TODO: 게임 진행 시스템 진행시 수정
    /// </summary>
    public void Open(bool canReturn)
    {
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
