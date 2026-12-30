using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[키 설정 칸의 모양]
- 키가 있는 칸: 키 아이콘
- 빈 칸: "-" (_mainEmpty / _subEmpty)
- 입력을 기다리는 칸: 칸이 밝은 주황이 되고 키 그림이 깜빡인다. CKeyBindingPanel이 SetWaiting으로 켠다.
- 넣을 수 없는 입력을 받은 칸: 잠깐 붉게 표시한다. CKeyBindingPanel이 ShowRejected로 켠다.
- 기다리거나 붉게 표시하는 동안에는 칸이 눈에 띄도록 줄 바탕(_busyBar)을 어두운 주황으로 덮는다.
- 고른 줄과 고른 칸의 색은 CUIRowStateView가 칠한다.
*/
#endregion
/// <summary>
/// 키 설정 목록의 한 줄 (항목 이름 + 주 조작키 버튼 + 보조 조작키 버튼). 모양은 프리팹 UIKeyBindingRow에서 정한다.
/// 사용 방법
///  - CKeyBindingPanel이 Setup(이름, 액션, 주 번호, 보조 번호, 주 클릭 시 함수, 보조 클릭 시 함수)으로 채운다.
///  - 키 변경을 기다리는 동안 SetWaiting(0 = 주, 1 = 보조)으로 칸을 깜빡이고, 넣을 수 없으면 ShowRejected(칸)를 부른다.
/// </summary>
public class CKeyBindingRow : MonoBehaviour
{
    #region 상수
    public const int MainSlot = 0;
    public const int SubSlot = 1;
    public const int NoSlot = -1;

    private const float BlinkSpeed = 2.0f;          // 깜빡이는 빠르기
    private const float BlinkMinAlpha = 0.2f;       // 깜빡일 때 가장 흐린 정도
    private const float RejectSeconds = 0.6f;       // 붉게 표시하는 시간(초)
    #endregion

    #region 인스펙터
    [SerializeField] private TMP_Text _titleLabel;
    [SerializeField] private Button _mainButton;
    [SerializeField] private CInputPromptIcon _mainIcon;
    [SerializeField] private Button _subButton;
    [SerializeField] private CInputPromptIcon _subIcon;

    [Header("빈 칸")]
    [SerializeField] private GameObject _mainEmpty;
    [SerializeField] private GameObject _subEmpty;

    [Header("깜빡임, 거절 표시")]
    [SerializeField] private GameObject _busyBar;           // 기다리거나 붉게 표시하는 동안의 줄 바탕
    [SerializeField] private CanvasGroup _mainGroup;        // 깜빡일 키 그림 묶음
    [SerializeField] private CanvasGroup _subGroup;
    [SerializeField] private GameObject _mainWaiting;       // 기다리는 칸의 바탕
    [SerializeField] private GameObject _subWaiting;
    [SerializeField] private GameObject _mainReject;
    [SerializeField] private GameObject _subReject;
    #endregion

    #region 내부 변수
    private int _waitingSlot = NoSlot;      // 새 입력을 기다리며 깜빡이는 칸
    private float _rejectTime;              // 붉은 표시가 남은 시간
    private Action _onMainClick;            // 주 조작키 칸을 눌렀을 때 할 일 (Setup에서 받음)
    private Action _onSubClick;             // 보조 조작키 칸을 눌렀을 때 할 일
    #endregion

    #region 프로퍼티
    public Button MainButton => _mainButton;
    public Button SubButton => _subButton;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_titleLabel == null || _mainButton == null || _mainIcon == null || _subButton == null || _subIcon == null
            || _mainEmpty == null || _subEmpty == null || _mainGroup == null || _subGroup == null
            || _mainReject == null || _subReject == null || _busyBar == null || _mainWaiting == null || _subWaiting == null)
        {
            Debug.LogError("[KeyBindingRow] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        // 자식 버튼이라 처음 한 번만 등록
        _mainButton.onClick.AddListener(OnClickMain);
        _subButton.onClick.AddListener(OnClickSub);
    }

    private void Update()
    {
        // 일시정지 중에도 움직이도록 unscaled 시간 사용
        if (_waitingSlot != NoSlot)
        {
            CanvasGroup group = _waitingSlot == MainSlot ? _mainGroup : _subGroup;
            group.alpha = Mathf.Lerp(BlinkMinAlpha, 1.0f, Mathf.PingPong(Time.unscaledTime * BlinkSpeed, 1.0f));
        }

        if (_rejectTime > 0.0f)
        {
            _rejectTime -= Time.unscaledDeltaTime;

            if (_rejectTime <= 0.0f)
            {
                HideRejected();
            }
        }
    }

    private void OnDisable()
    {
        // 표시 중에 꺼지면 다음에 켜질 때 남지 않도록
        SetWaiting(NoSlot);
        HideRejected();
    }
    #endregion

    /// <summary>
    /// 바인딩 번호가 -1이면 키가 없는 빈 칸이다. 클릭 함수가 null이면 바꿀 수 없는 칸이므로 버튼을 막는다.
    /// </summary>
    /// <param name="title">항목 이름 (예: 스킬 1)</param>
    /// <param name="action">이 줄이 보여 줄 액션</param>
    /// <param name="mainIndex">주 조작키 바인딩 번호 (없으면 -1)</param>
    /// <param name="subIndex">보조 조작키 바인딩 번호 (없으면 -1)</param>
    /// <param name="onMainClick">주 조작키 버튼을 눌렀을 때 할 일 (없으면 null)</param>
    /// <param name="onSubClick">보조 조작키 버튼을 눌렀을 때 할 일 (없으면 null)</param>
    public void Setup(string title, InputAction action, int mainIndex, int subIndex, Action onMainClick, Action onSubClick)
    {
        _titleLabel.text = title;
        _mainIcon.ShowBinding(action, mainIndex);
        _subIcon.ShowBinding(action, subIndex);

        // 바인딩이 없거나, 자리만 있고 키가 비어 있으면 빈 칸
        SetEmpty(_mainEmpty, _mainIcon, IsEmptyBinding(action, mainIndex));
        SetEmpty(_subEmpty, _subIcon, IsEmptyBinding(action, subIndex));
        SetWaiting(NoSlot);

        // 줄을 재사용하므로 누를 때 할 일만 바꿔 둔다 (버튼 등록은 Awake에서 한 번)
        _onMainClick = onMainClick;
        _onSubClick = onSubClick;
        _mainButton.interactable = onMainClick != null;
        _subButton.interactable = onSubClick != null;
    }

    // 버튼을 눌렀을 때
    private void OnClickMain()
    {
        _onMainClick?.Invoke();
    }

    // 버튼을 눌렀을 때
    private void OnClickSub()
    {
        _onSubClick?.Invoke();
    }

    /// <summary>
    /// 새 입력을 기다리는 칸을 깜빡이게 한다. (MainSlot / SubSlot, 끄려면 NoSlot)
    /// </summary>
    public void SetWaiting(int slot)
    {
        _waitingSlot = slot;
        _mainGroup.alpha = 1.0f;
        _subGroup.alpha = 1.0f;
        _mainWaiting.SetActive(slot == MainSlot);
        _subWaiting.SetActive(slot == SubSlot);
        RefreshBusyBar();
    }

    /// <summary>
    /// 넣을 수 없는 입력이었음을 잠깐 붉게 표시한다. (MainSlot / SubSlot)
    /// </summary>
    public void ShowRejected(int slot)
    {
        _mainReject.SetActive(slot == MainSlot);
        _subReject.SetActive(slot == SubSlot);
        _rejectTime = RejectSeconds;
        RefreshBusyBar();
    }

    private void HideRejected()
    {
        _rejectTime = 0.0f;
        _mainReject.SetActive(false);
        _subReject.SetActive(false);
        RefreshBusyBar();
    }

    private void RefreshBusyBar()
    {
        _busyBar.SetActive(_waitingSlot != NoSlot || _rejectTime > 0.0f);
    }

    private static bool IsEmptyBinding(InputAction action, int index)
    {
        return action == null || index < 0 || index >= action.bindings.Count || string.IsNullOrEmpty(action.bindings[index].effectivePath);
    }

    private static void SetEmpty(GameObject emptyLook, CInputPromptIcon icon, bool isEmpty)
    {
        emptyLook.SetActive(isEmpty);
        icon.gameObject.SetActive(!isEmpty);
    }
}
