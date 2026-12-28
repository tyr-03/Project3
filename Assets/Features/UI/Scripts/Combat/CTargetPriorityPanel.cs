using System;
using UnityEngine;
using UnityEngine.UI;

#region 상세 설명
/*
- 열기·닫기: "대상 설정" 버튼, Gameplay/Target 입력, 뒤로가기
- 구성: 위 칸은 전체(모두 한 번에 변경)와 되돌리기, 아래 칸은 동료 슬롯별 카드. 파티원이 없는 슬롯은 자리를 비워 둔다.
- 전체: 동료들의 값이 모두 같으면 그 값을, 서로 다르면 "혼합 대상"을 보여 준다.
- 전체를 바꾼 뒤에는 동료 카드를 잠근다. 되돌리기를 누르면 풀린다. 전체의 좌우 버튼은 계속 쓸 수 있다.
- 되돌리기: 전체를 처음 바꾸기 직전의 값으로 모두 되돌린다. 전투 씬에 있는 동안만 기억하고, 되돌릴 것이 없으면 눌리지 않는다.
- ALPHA 줄: 전투에 값을 넘길 함수가 없어 꺼 둔다.
- 창이 열려 있어도 전투는 멈추지 않는다.
- 동료 카드: 값은 파티 매니저에 동료별로 읽고 쓴다. (CPartyManager.GetTargetPriority / SetTargetPriority)
  캠프 편성 화면의 대상 설정 팝업과 같은 값이고, 동료 사격(CCompanionCombatSpawner)이 바로 이 값으로 대상을 고른다.
TODO: [요청 · 전투 담당 · CCombatManager.cs] ALPHA(주인공) 우선순위를 받을 함수 (줄 번호 -1)
      예: public void SetTargetPriority(int slotIndex, ETargetPriority priority);
      연결: _targetPriorityPanel.OnPriorityChanged += _combatManager.SetTargetPriority;
저장: 동료 값은 CPartyManager가 파티 저장 데이터(CPartySaveData.targetPriorities)에 함께 저장한다. ALPHA 값은 지금 화면에만 남는다.
*/
#endregion
/// <summary>
/// 대상 우선순위 창. "대상 설정" 버튼 아래로 펼쳐지고, 동료마다 노릴 적을 고른다.
/// 사용 방법
///  - CombatHUD 프리팹에 있다. 열기·닫기는 Open() / Close() / Toggle().
///  - 값이 바뀌면 OnPriorityChanged(줄 번호, 우선순위)로 알린다. 줄 번호 PlayerIndex(-1) = ALPHA, 0~3 = 동료 슬롯.
/// </summary>
public class CTargetPriorityPanel : CUIWindow
{
    #region 상수
    public const int PlayerIndex = -1;   // OnPriorityChanged에서 플레이어(ALPHA)를 뜻하는 번호

    // 줄 이름
    private const string AllRowName = "전체";
    private const string PlayerRowName = "ALPHA";
    #endregion

    #region 인스펙터
    [SerializeField] private GameObject _window;          // 펼쳐지는 창 (이 오브젝트의 자식, CSelectOnEnable을 붙인다)
    [SerializeField] private Button _toggleButton;       // "대상 설정"
    [SerializeField] private CTargetPriorityRow _allRow;
    [SerializeField] private CTargetPriorityRow _playerRow;

    [Tooltip("동료 슬롯 1 ~ 4 순서대로 연결")]
    [SerializeField] private CTargetPriorityRow[] _companionRows;

    [Header("되돌리기")]
    [SerializeField] private Button _undoButton;
    [Tooltip("되돌릴 것이 없을 때 흐린 색(잠김)으로 바꾼다")]
    [SerializeField] private CUIRowStateView _undoView;

    [Tooltip("창이 열려 있는 동안 대상 설정 버튼을 강조한다")]
    [SerializeField] private CUIRowStateView _toggleView;
    #endregion

    #region 내부 변수
    private ETargetPriority[] _savedPriorities;     // 전체를 바꾸기 직전의 동료별 값 (번호 = 슬롯)
    private ETargetPriority _savedPlayerPriority;   // 전체를 바꾸기 직전의 ALPHA 값
    private bool _canUndo;                          // 되돌릴 값을 기억하고 있는지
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
            || _companionRows == null || Array.IndexOf(_companionRows, null) >= 0
            || _undoButton == null || _undoView == null || _toggleView == null)
        {
            Debug.LogError("[TargetPriorityPanel] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        // 자식 UI라 한 번만 등록
        _toggleButton.onClick.AddListener(OnClickToggle);
        _undoButton.onClick.AddListener(OnClickUndo);
        // 모든 줄을 같은 함수에 등록하고 함수 안에서 줄 구분
        _allRow.OnValueChanged += HandleRowChanged;
        _playerRow.OnValueChanged += HandleRowChanged;

        for (int i = 0; i < _companionRows.Length; i++)
        {
            _companionRows[i].OnValueChanged += HandleRowChanged;
        }

        // 처음 값: 모든 줄 가까운 적
        _allRow.SetName(AllRowName);
        _playerRow.SetName(PlayerRowName);
        _allRow.SetValue(ETargetPriority.Close);
        _playerRow.SetValue(ETargetPriority.Close);

        for (int i = 0; i < _companionRows.Length; i++)
        {
            _companionRows[i].SetValue(ETargetPriority.Close);
        }

        _savedPriorities = new ETargetPriority[_companionRows.Length];
        SetCanUndo(false);

        // 접힌 상태로 시작
        _window.SetActive(false);
    }

    // 입력 처리기는 실행 순서가 앞서 있어 OnEnable에서 바로 구독할 수 있다
    private void OnEnable()
    {
        SubscribeInput();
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
        // 창의 CSelectOnEnable이 첫 줄을 선택하고, 닫힐 때 이전 선택으로 되돌림 (그래서 여기서는 고르지 않음)
        _window.SetActive(true);
        _toggleView.SetHighlighted(true);
        OpenWindow(null);
    }

    public void Close()
    {
        _window.SetActive(false);
        _toggleView.SetHighlighted(false);
        CloseWindow(false);
    }

    /// <summary>
    /// 뒤로가기는 창 닫기. 일시정지 메뉴가 열려 있으면 메뉴가 위에 있어 먼저 받는다.
    /// </summary>
    public override bool HandleBack()
    {
        if (!IsOpen)
        {
            return false;
        }

        Close();
        return true;
    }

    // 버튼을 눌렀을 때
    private void OnClickToggle()
    {
        Toggle();
    }

    // OnTarget 이벤트를 받았을 때
    private void HandleTarget()
    {
        Toggle();
    }

    /// <summary>
    /// 열려 있으면 닫고, 닫혀 있으면 연다. (대상 설정 버튼, Target 입력)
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
            CCompanionData companion;

            if (slotController != null)
            {
                companion = slotController.GetSlot(i).Companion;
            }
            else
            {
                // 스킬 슬롯 컨트롤러가 없는 씬이면 파티 편성에서 직접 읽음
                companion = GetPartyCompanion(i);
            }

            // 동료가 없는 카드는 숨김 (자리는 카드를 감싼 칸이 유지해 스킬 칸과 순서가 맞는다)
            bool hasCompanion = companion != null;
            _companionRows[i].gameObject.SetActive(hasCompanion);

            if (!hasCompanion)
            {
                continue;
            }

            _companionRows[i].SetName(companion.displayName);
            // HUD 얼굴이 없는 동료는 카드 그림
            _companionRows[i].SetFace(companion.hudIcon != null ? companion.hudIcon : companion.icon);
            // 캠프에서 정한 값(파티 매니저)을 보여 줌
            _companionRows[i].SetValue(GetCompanionPriority(i));
        }

        RefreshAllRow();
    }

    // 보이는 동료의 값이 모두 같으면 전체 칸에 그 값을, 다르면 혼합 대상을 표시
    private void RefreshAllRow()
    {
        CTargetPriorityRow first = null;

        for (int i = 0; i < _companionRows.Length; i++)
        {
            if (!_companionRows[i].gameObject.activeSelf)
            {
                continue;
            }

            if (first == null)
            {
                first = _companionRows[i];
            }
            else if (_companionRows[i].Value != first.Value)
            {
                _allRow.SetMixed();
                return;
            }
        }

        if (first != null)
        {
            _allRow.SetValue(first.Value);
        }
    }

    // 전체를 바꾸기 직전의 값을 기억. 이미 기억한 값이 있으면 그대로 둠
    private void SavePriorities()
    {
        if (_canUndo)
        {
            return;
        }

        _savedPlayerPriority = _playerRow.Value;

        for (int i = 0; i < _companionRows.Length; i++)
        {
            _savedPriorities[i] = _companionRows[i].Value;
        }

        SetCanUndo(true);
    }

    /// <summary>
    /// 기억해 둔 값으로 모두 되돌린다.
    /// </summary>
    private void OnClickUndo()
    {
        if (!_canUndo)
        {
            return;
        }

        _playerRow.SetValue(_savedPlayerPriority);
        OnPriorityChanged?.Invoke(PlayerIndex, _savedPlayerPriority);

        for (int i = 0; i < _companionRows.Length; i++)
        {
            _companionRows[i].SetValue(_savedPriorities[i]);
            SetCompanionPriority(i, _savedPriorities[i]);
            OnPriorityChanged?.Invoke(i, _savedPriorities[i]);
        }

        RefreshAllRow();
        // 되돌리기 버튼이 꺼지기 전에 선택을 전체 칸으로 옮겨 방향키 조작이 끊기지 않게 함
        _allRow.Select();
        SetCanUndo(false);
        Debug.Log("[TargetPriorityPanel] 대상 우선순위 되돌리기");
    }

    // 되돌리기 버튼을 쓸 수 있는지와 색. 되돌릴 수 있는 동안(전체를 바꾼 뒤)에는 동료 카드를 잠금
    private void SetCanUndo(bool canUndo)
    {
        _canUndo = canUndo;
        _undoButton.interactable = canUndo;
        _undoView.SetLocked(!canUndo);

        for (int i = 0; i < _companionRows.Length; i++)
        {
            _companionRows[i].SetInteractable(!canUndo);
        }
    }

    // 슬롯의 편성 동료 데이터 (없으면 null)
    private static CCompanionData GetPartyCompanion(int slot)
    {
        CPartyManager party = CPartyManager.Instance;
        string companionId = party != null ? party.Party.GetSlot(slot) : null;

        if (string.IsNullOrEmpty(companionId) || CGameDatabase.Instance == null)
        {
            return null;
        }

        return CGameDatabase.Instance.GetCompanion(companionId);
    }

    // 슬롯 동료의 대상 우선순위 (파티 매니저가 없거나 빈 슬롯이면 가까운 적)
    private static ETargetPriority GetCompanionPriority(int slot)
    {
        CPartyManager party = CPartyManager.Instance;
        return party != null ? party.GetTargetPriority(party.Party.GetSlot(slot)) : ETargetPriority.Close;
    }

    // 슬롯 동료의 대상 우선순위를 파티 매니저에 씀 (동료 사격이 다음 발사부터 이 값을 씀)
    private static void SetCompanionPriority(int slot, ETargetPriority value)
    {
        CPartyManager party = CPartyManager.Instance;
        string companionId = party != null ? party.Party.GetSlot(slot) : null;

        if (!string.IsNullOrEmpty(companionId))
        {
            party.SetTargetPriority(companionId, value);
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
            SavePriorities();

            // 전체: 모든 줄을 같은 값으로 (SetValue는 이벤트를 보내지 않아 여기서 직접 알림)
            _playerRow.SetValue(value);
            OnPriorityChanged?.Invoke(PlayerIndex, value);

            for (int i = 0; i < _companionRows.Length; i++)
            {
                _companionRows[i].SetValue(value);
                SetCompanionPriority(i, value);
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
        SetCompanionPriority(index, value);
        OnPriorityChanged?.Invoke(index, value);
        RefreshAllRow();
        Debug.Log($"[TargetPriorityPanel] 동료 {index + 1} 대상 우선순위: {value}");
    }

    /// <summary>
    /// 대상 설정 키를 구독한다. (중복 방지 -= 후 +=)
    /// </summary>
    private void SubscribeInput()
    {
        var combatInput = CCombatInputHandler.Instance;

        if (combatInput != null)
        {
            combatInput.OnTarget -= HandleTarget;
            combatInput.OnTarget += HandleTarget;
        }
    }

    private void UnsubscribeInput()
    {
        var combatInput = CCombatInputHandler.Instance;

        if (combatInput != null)
        {
            combatInput.OnTarget -= HandleTarget;
        }
    }
}
