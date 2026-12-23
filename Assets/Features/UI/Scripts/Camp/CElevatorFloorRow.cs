using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
줄은 받은 층을 그리고, 골라지거나 눌리면 자기 자신을 알린다. 무엇을 할지는 엘리베이터 화면이 정한다.
화면은 열 때마다 줄을 지우고 만들지 않고, 있는 줄을 Setup으로 다시 채운 뒤 남는 줄은 끈다.

[입력별로 하는 일] (강화 카드 CUpgradeCard와 같은 방식)
- 패드·키보드로 선택이 옮겨 오면(OnSelect) → 고르기. 방향키로 움직이기만 해도 오른쪽 상세가 바뀐다.
- 확인 입력(Submit) → 누르기 (출발)
- 마우스 한 번 클릭 → 고르기, 더블클릭 → 누르기
- Button 부품은 선택 표시·방향키 이동용으로만 쓰고, onClick은 쓰지 않는다.
*/
#endregion
/// <summary>
/// 엘리베이터 화면 왼쪽 층 목록의 한 줄 (층 이름, 상태, 클리어 보상)
/// 사용 방법
///  - UIElevatorFloorRow 프리팹에 있다. 엘리베이터 화면(CElevatorScreen)이 Setup으로 채운다.
///  - 골라졌을 때 / 눌렸을 때 할 일은 Setup에 함수로 넘긴다.
/// </summary>
[RequireComponent(typeof(Button))]
public class CElevatorFloorRow : MonoBehaviour, ISelectHandler, ISubmitHandler, IPointerClickHandler
{
    #region 상수
    private const string NextText = "다음 층 · " + CElevatorScreen.NotClearedText;
    private const string RewardFormat = "클리어 보상 · 복제 코어 {0}";
    #endregion

    #region 인스펙터
    [SerializeField] private TMP_Text _floorLabel;
    [SerializeField] private TMP_Text _stateLabel;
    [SerializeField] private TMP_Text _rewardLabel;
    [Tooltip("최고 클리어 층에서만 켜는 표시 (상태 글자 뒤 배경)")]
    [SerializeField] private GameObject _topMark;
    [Tooltip("층 이름 칸 배경. 다음 층은 _nextColor, 클리어한 층은 _clearedColor")]
    [SerializeField] private Image _floorBadge;
    [SerializeField] private Color _clearedColor = Color.white;
    [SerializeField] private Color _nextColor = Color.gray;
    [SerializeField] private GameObject _selectedMark;
    [Tooltip("고른 줄의 색 바꾸기 (고른 줄은 하늘색 바탕 + 어두운 글자). 없어도 됨")]
    [SerializeField] private CUIRowStateView _stateView;
    #endregion

    #region 내부 변수
    private Button _button;
    private CStageDataSO _stage;
    private EElevatorFloorState _state;
    private Action<CElevatorFloorRow> _onSelected;
    private Action<CElevatorFloorRow> _onClicked;
    #endregion

    #region 프로퍼티
    public CStageDataSO Stage => _stage;
    public EElevatorFloorState State => _state;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        _button = GetComponent<Button>();

        #region NullCheck
        if (_floorLabel == null || _stateLabel == null || _rewardLabel == null
            || _topMark == null || _floorBadge == null || _selectedMark == null)
        {
            Debug.LogError("[ElevatorFloorRow] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
        }
        #endregion
    }
    #endregion

    /// <summary>
    /// 줄을 채운다.
    /// </summary>
    /// <param name="stage">보여 줄 층</param>
    /// <param name="state">그 층의 상태</param>
    /// <param name="onSelected">골라졌을 때 (패드로 옮김, 마우스 클릭)</param>
    /// <param name="onClicked">눌렸을 때 (확인 입력, 마우스 더블클릭)</param>
    public void Setup(CStageDataSO stage, EElevatorFloorState state,
        Action<CElevatorFloorRow> onSelected, Action<CElevatorFloorRow> onClicked)
    {
        _stage = stage;
        _state = state;
        _onSelected = onSelected;
        _onClicked = onClicked;

        _floorLabel.text = string.Format(CElevatorScreen.FloorFormat, stage.FloorIndex);
        _stateLabel.text = GetStateText(state);
        _rewardLabel.text = string.Format(RewardFormat, stage.ClearCoreReward);

        _topMark.SetActive(state == EElevatorFloorState.Top);
        _floorBadge.color = state == EElevatorFloorState.Next ? _nextColor : _clearedColor;

        SetSelected(false);
    }

    /// <summary>
    /// 선택 테두리를 켜고 끈다. (오른쪽 상세에 보이는 층)
    /// </summary>
    public void SetSelected(bool isSelected)
    {
        _selectedMark.SetActive(isSelected);

        if (_stateView != null)
        {
            _stateView.SetHighlighted(isSelected);
        }
    }

    public void OnSelect(BaseEventData eventData)
    {
        _onSelected?.Invoke(this);
    }

    // 확인 입력(Submit)
    public void OnSubmit(BaseEventData eventData)
    {
        if (_button.interactable)
        {
            _onClicked?.Invoke(this);
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || !_button.interactable)
        {
            return;
        }

        // 두 번째 클릭(더블클릭) = 누르기, 한 번 클릭 = 고르기
        if (eventData.clickCount >= 2)
        {
            _onClicked?.Invoke(this);
        }
        else
        {
            _onSelected?.Invoke(this);
        }
    }

    private string GetStateText(EElevatorFloorState state)
    {
        switch (state)
        {
            case EElevatorFloorState.Next:
                return NextText;

            case EElevatorFloorState.Top:
                return CElevatorScreen.TopText;

            default:
                return CElevatorScreen.ClearedText;
        }
    }
}
