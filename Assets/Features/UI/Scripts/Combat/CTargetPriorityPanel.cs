using System;
using UnityEngine;
using UnityEngine.UI;

#region 상세 설명
/*
- 열기·닫기: "대상 설정" 버튼, Gameplay/Target 입력, 뒤로가기
- 줄 구성: 전체(모든 줄을 한 번에 변경) / ALPHA / 동료 슬롯별 줄. 파티원이 없는 슬롯 줄은 비활성.
- 창이 열려 있어도 전투는 멈추지 않는다.
- 동료 줄: 값은 파티 매니저에 동료별로 읽고 쓴다. (CPartyManager.GetTargetPriority / SetTargetPriority)
  캠프 편성 화면의 대상 설정 팝업과 같은 값이고, 동료 사격(CCompanionCombatSpawner)이 바로 이 값으로 대상을 고른다.
TODO: [요청 · 전투 담당 · CCombatManager.cs] ALPHA(주인공) 우선순위를 받을 함수 (줄 번호 -1)
      예: public void SetTargetPriority(int slotIndex, ETargetPriority priority);
      연결: _targetPriorityPanel.OnPriorityChanged += _combatManager.SetTargetPriority;
저장: 동료 값은 CPartyManager가 파티 저장 데이터(CPartySaveData.targetPriorities)에 함께 저장한다. ALPHA 값은 지금 화면에만 남는다.
*/
#endregion
/// <summary>
/// 대상 우선순위 창. "대상 설정" 버튼 위로 펼쳐지고, ALPHA와 동료마다 노릴 적을 고른다.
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
        _toggleButton.onClick.AddListener(OnClickToggle);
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
        OpenWindow(null);
    }

    public void Close()
    {
        _window.SetActive(false);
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

            // 동료가 없으면 빈 슬롯 + 얼굴 없음 + 비활성
            bool hasCompanion = companion != null;
            string rowName = EmptySlotName;
            Sprite face = null;

            if (hasCompanion)
            {
                rowName = companion.displayName;
                // HUD 얼굴이 없는 동료는 카드 그림
                face = companion.hudIcon != null ? companion.hudIcon : companion.icon;
            }

            _companionRows[i].SetName(rowName);
            _companionRows[i].SetFace(face);
            _companionRows[i].SetInteractable(hasCompanion);

            // 캠프에서 정한 값(파티 매니저)을 보여 줌
            if (hasCompanion)
            {
                _companionRows[i].SetValue(GetCompanionPriority(i));
            }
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
