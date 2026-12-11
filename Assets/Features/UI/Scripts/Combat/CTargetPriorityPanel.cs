using System;
using UnityEngine;
using UnityEngine.UI;

#region 상세 설명
/*
- 열기·닫기: "대상 설정" 버튼, Combat/Target 입력(Q · Select), 뒤로(Esc · B)
- 줄 구성: 전체(모든 줄을 한 번에 변경) / ALPHA / 동료 슬롯별 줄. 파티원이 없는 슬롯 줄은 비활성.
- 창이 열려 있어도 전투는 멈추지 않는다.
TODO: [요청 · 전투 담당] 고른 우선순위를 받을 함수 (줄 번호 -1 = ALPHA, 0~3 = 동료 슬롯)
      예: public void SetTargetPriority(int slotIndex, ETargetPriority priority);
      연결: _targetPriorityPanel.OnPriorityChanged += _combatManager.SetTargetPriority;
TODO: [확인 · 파티/저장 담당] 선택값 저장 위치
*/
#endregion
/// <summary>
/// 대상 우선순위 창. "대상 설정" 버튼 위로 펼쳐지고, ALPHA와 동료마다 노릴 적을 고른다.
/// 사용 방법
///  - CombatHUD 프리팹에 있다. 열기·닫기는 Open() / Close() / Toggle().
///  - 값이 바뀌면 OnPriorityChanged(줄 번호, 우선순위)로 알린다. 줄 번호 PlayerIndex(-1) = ALPHA, 0~3 = 동료 슬롯.
/// </summary>
public class CTargetPriorityPanel : MonoBehaviour
{
    #region 상수
    public const int PlayerIndex = -1;   // OnPriorityChanged에서 플레이어(ALPHA)를 뜻하는 번호
    private const string EmptySlotName = "빈 슬롯";
    #endregion

    #region 인스펙터
    [SerializeField] private GameObject _window;          // 펼쳐지는 창 (이 오브젝트의 자식, CSelectOnEnable을 붙인다)
    [SerializeField] private Button _toggleButton;       // "대상 설정 ▲"
    [SerializeField] private CTargetPriorityRow _allRow;
    [SerializeField] private CTargetPriorityRow _playerRow;

    [Tooltip("동료 슬롯 1 ~ 4 순서대로 연결")]
    [SerializeField] private CTargetPriorityRow[] _companionRows;
    #endregion

    #region 내부 변수
    private bool _isStarted;    // Start가 불렸는지 (입력 구독 시점 판단용)
    #endregion

    #region 프로퍼티
    // 창이 펼쳐져 있으면 true
    public bool IsOpen => _window.activeSelf;
    #endregion

    #region 이벤트
    // OnPriorityChanged: (대상 번호, 우선순위). PlayerIndex(-1) = ALPHA, 0 ~ 3 = 동료 슬롯
    public event Action<int, ETargetPriority> OnPriorityChanged;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_window == null || _toggleButton == null || _allRow == null || _playerRow == null
            || _companionRows == null || Array.IndexOf(_companionRows, null) >= 0)
        {
            Debug.LogError("[TargetPriorityPanel] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        // 자식 UI라 한 번만 등록
        _toggleButton.onClick.AddListener(Toggle);
        // 모든 줄을 같은 함수에 등록하고 함수 안에서 줄 구분
        _allRow.OnValueChanged += HandleRowChanged;
        _playerRow.OnValueChanged += HandleRowChanged;

        for (int i = 0; i < _companionRows.Length; i++)
        {
            _companionRows[i].OnValueChanged += HandleRowChanged;
        }

        // 처음 값: 모든 줄 가까운 적
        _allRow.SetName("전체");
        _playerRow.SetName("ALPHA");
        _allRow.SetValue(ETargetPriority.Close);
        _playerRow.SetValue(ETargetPriority.Close);

        for (int i = 0; i < _companionRows.Length; i++)
        {
            _companionRows[i].SetValue(ETargetPriority.Close);
        }

        // 접힌 상태로 시작
        _window.SetActive(false);
    }

    private void Start()
    {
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
        Close();
    }
    #endregion

    /// <summary>
    /// 창을 펼친다. 펼칠 때마다 지금 파티 편성에 맞춰 동료 줄을 다시 쓴다.
    /// </summary>
    public void Open()
    {
        if (IsOpen)
        {
            return;
        }

        RefreshCompanionRows();
        // 창의 CSelectOnEnable이 첫 줄을 선택
        _window.SetActive(true);
    }

    public void Close()
    {
        _window.SetActive(false);
    }

    /// <summary>
    /// 열려 있으면 닫고, 닫혀 있으면 연다. (대상 설정 버튼, Q · Select)
    /// </summary>
    public void Toggle()
    {
        if (IsOpen)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    // 파티 편성에 맞춰 동료 줄의 이름과 활성 여부
    private void RefreshCompanionRows()
    {
        var slotController = CSkillSlotController.Instance;

        for (int i = 0; i < _companionRows.Length; i++)
        {
            // 기본은 빈 슬롯 + 비활성
            bool hasCompanion = false;
            string rowName = EmptySlotName;

            if (slotController != null)
            {
                SkillSlotInfo info = slotController.GetSlot(i);
                hasCompanion = info.Companion != null;

                if (hasCompanion)
                {
                    rowName = info.Companion.displayName;
                }
            }

            _companionRows[i].SetName(rowName);
            _companionRows[i].SetInteractable(hasCompanion);
        }
    }

    /// <summary>
    /// 어느 줄이든 값이 바뀌면 호출. 줄에 맞는 대상 번호로 OnPriorityChanged를 알린다.
    /// </summary>
    /// <param name="row">값이 바뀐 줄</param>
    /// <param name="value">새 우선순위</param>
    private void HandleRowChanged(CTargetPriorityRow row, ETargetPriority value)
    {
        if (row == _allRow)
        {
            // 전체: 모든 줄을 같은 값으로 (SetValue는 이벤트를 보내지 않아 여기서 직접 알림)
            _playerRow.SetValue(value);
            OnPriorityChanged?.Invoke(PlayerIndex, value);

            for (int i = 0; i < _companionRows.Length; i++)
            {
                _companionRows[i].SetValue(value);
                OnPriorityChanged?.Invoke(i, value);
            }

            Debug.Log("[TargetPriorityPanel] 전체 대상 우선순위: " + value);
            return;
        }

        if (row == _playerRow)
        {
            OnPriorityChanged?.Invoke(PlayerIndex, value);
            Debug.Log("[TargetPriorityPanel] ALPHA 대상 우선순위: " + value);
            return;
        }

        // 동료 줄: 배열 번호가 곧 슬롯 번호
        int index = Array.IndexOf(_companionRows, row);
        OnPriorityChanged?.Invoke(index, value);
        Debug.Log($"[TargetPriorityPanel] 동료 {index + 1} 대상 우선순위: {value}");
    }

    // 창이 열려 있고 일시정지 메뉴가 닫혀 있을 때만 뒤로가기로 닫음
    private void OnBackInput()
    {
        if (!IsOpen || (CPauseMenu.Instance != null && CPauseMenu.Instance.IsPaused))
        {
            return;
        }

        Close();
    }

    /// <summary>
    /// 대상 설정 키와 뒤로가기 키를 구독한다. (중복 방지 -= 후 +=)
    /// </summary>
    private void SubscribeInput()
    {
        var combatInput = CCombatInputHandler.Instance;

        if (combatInput != null)
        {
            combatInput.OnTarget -= Toggle;
            combatInput.OnTarget += Toggle;
        }

        var menuInput = CMenuInputHandler.Instance;

        if (menuInput != null)
        {
            menuInput.OnBack -= OnBackInput;
            menuInput.OnBack += OnBackInput;
        }
    }

    private void UnsubscribeInput()
    {
        var combatInput = CCombatInputHandler.Instance;

        if (combatInput != null)
        {
            combatInput.OnTarget -= Toggle;
        }

        var menuInput = CMenuInputHandler.Instance;

        if (menuInput != null)
        {
            menuInput.OnBack -= OnBackInput;
        }
    }
}
