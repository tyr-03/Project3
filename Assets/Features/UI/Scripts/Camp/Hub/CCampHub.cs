using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 캠프 화면에서 3D 구역(CHoverZone)과 구역 목록 줄(CCampSlot)을 묶어 윤곽선, 강조, 열기를 한곳에서 처리한다.
/// 사용 방법
///  - 캠프 UI에 하나 두고 _slots에 구역 목록 줄 전부(잠긴 구역 포함), _outline에 윤곽선 부품을 연결한다. (구역은 각 줄의 _zone으로 연결)
///  - 구역을 열면 OnSlotOpened로 알린다. 해금은 스테이지 진행 매니저에서 읽고, 바뀌면 알아서 다시 읽는다.
///  - _sideMenu에 구역 목록(CSideMenu)을 연결한다. (화면을 닫은 뒤 줄을 고를 수 있는지 보려고)
/// </summary>
public class CCampHub : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private CCampSlot[] _slots;
    [SerializeField] private COutlineView _outline;
    [SerializeField] private CSideMenu _sideMenu;
    [Tooltip("선택이 비었을 때 키보드, 패드 입력으로 고를 기본 UI 순서 (예: 엘리베이터 줄, 게임 설정 줄, 펴기 버튼). CSelectOnNavigate에 등록한다")]
    [SerializeField] private Selectable[] _navigateFallbacks;
    #endregion

    #region 내부 변수
    private CCampSlot _highlighted;             // 지금 강조 중인 줄 (없으면 null)
    private CStageProgressManager _progress;    // 해금 알림을 받고 있는 매니저 (끌 때 같은 대상에서 끄기 위해)
    #endregion

    #region 이벤트
    // 열린 구역의 줄 (잠긴 구역은 오지 않음)
    public event Action<CCampSlot> OnSlotOpened;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_slots == null || _slots.Length == 0 || _outline == null || _sideMenu == null)
        {
            Debug.LogError("[CampHub] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
        }
        #endregion
    }

    private void Start()
    {
        // 매니저는 다른 오브젝트의 Awake에서 준비되므로 Start에서 찾음
        WatchProgress();

        if (_progress == null)
        {
            Debug.LogWarning("[CampHub] CStageProgressManager가 없어 구역 인스펙터의 잠김 값을 그대로 씁니다.", this);
        }

        // 잠긴 구역의 줄을 목록에서 뺌
        RefreshLocks();
        StartCoroutine(RefreshLocksNextFrame());
    }

    private void OnEnable()
    {
        for (int i = 0; i < _slots.Length; i++)
        {
            _slots[i].OnHighlightChanged += HandleSlotHighlight;
            _slots[i].OnClicked += HandleSlotClicked;

            if (_slots[i].Zone != null)
            {
                _slots[i].Zone.OnHoverChanged += HandleZoneHover;
                _slots[i].Zone.OnClicked += HandleZoneClicked;
            }

            if (_slots[i].Screen != null)
            {
                _slots[i].Screen.OnScreenClosed += HandleScreenClosed;
            }
        }

        // 매니저가 이미 있으면 바로 받음 (같은 씬에서 아직 준비 전이면 Start에서 다시 찾음)
        WatchProgress();

        // 선택이 비었을 때 키보드, 패드 입력으로 고를 기본 UI 등록
        CSelectOnNavigate.SetBaseFallbacks(_navigateFallbacks);
    }

    private void OnDisable()
    {
        for (int i = 0; i < _slots.Length; i++)
        {
            _slots[i].OnHighlightChanged -= HandleSlotHighlight;
            _slots[i].OnClicked -= HandleSlotClicked;

            if (_slots[i].Zone != null)
            {
                _slots[i].Zone.OnHoverChanged -= HandleZoneHover;
                _slots[i].Zone.OnClicked -= HandleZoneClicked;
            }

            if (_slots[i].Screen != null)
            {
                _slots[i].Screen.OnScreenClosed -= HandleScreenClosed;
            }
        }

        UnwatchProgress();
        ClearHighlight();
        CSelectOnNavigate.SetBaseFallbacks(null);
    }
    #endregion

    // OnClicked 이벤트를 받았을 때
    private void HandleSlotClicked(CCampSlot slot)
    {
        Open(slot);
    }

    /// <summary>
    /// 구역을 연다. 잠긴 구역이면 아무것도 하지 않는다.
    /// </summary>
    public void Open(CCampSlot slot)
    {
        if (slot.IsLocked)
        {
            Debug.Log("[CampHub] 잠긴 구역: " + slot.Zone.name);
            return;
        }

        // 화면이 연결된 구역이면 그 화면을 엶 (강화 화면 등)
        if (slot.Screen != null)
        {
            slot.Screen.Open(slot);
        }
        else
        {
            // 화면이 연결되지 않은 구역. 실제 기능은 OnSlotOpened를 받는 쪽이 한다.
            Debug.Log("[CampHub] 화면이 없는 구역 열기 요청: " + slot.Zone.name);
        }

        OnSlotOpened?.Invoke(slot);
    }

    /// <summary>
    /// 해금 상태를 다시 읽어 구역에 적용하고, 목록 줄을 넣고 빼고, 윤곽선을 고친다.
    /// </summary>
    public void RefreshLocks()
    {
        for (int i = 0; i < _slots.Length; i++)
        {
            // 매니저가 없으면 구역 인스펙터 값을 그대로 둠
            if (_progress != null && _slots[i].Zone != null)
            {
                _slots[i].Zone.SetInteractable(IsUnlocked(_slots[i].UnlockFeatureId));
            }

            _slots[i].RefreshLock();
        }

        if (_highlighted != null)
        {
            Highlight(_highlighted);
        }
    }

    // 매니저가 저장된 진행을 불러온 뒤에 다시 읽음
    private IEnumerator RefreshLocksNextFrame()
    {
        yield return null;
        RefreshLocks();
    }

    // 해금 id가 비어 있으면 처음부터 열린 구역
    private bool IsUnlocked(string featureId)
    {
        if (string.IsNullOrEmpty(featureId))
        {
            return true;
        }

        return _progress.IsFeatureUnlocked(featureId);
    }

    #region 해금 알림 (CStageProgressManager)
    private void WatchProgress()
    {
        if (_progress != null || CStageProgressManager.Instance == null)
        {
            return;
        }

        _progress = CStageProgressManager.Instance;
        _progress.OnFeatureUnlocked += HandleFeatureUnlocked;
    }

    private void UnwatchProgress()
    {
        if (_progress == null)
        {
            return;
        }

        _progress.OnFeatureUnlocked -= HandleFeatureUnlocked;
        _progress = null;
    }

    private void HandleFeatureUnlocked(string featureId)
    {
        RefreshLocks();
    }
    #endregion

    // 화면이 닫힌 뒤 돌아갈 구역을 고름
    private void HandleScreenClosed(CCampSlot slot)
    {
        if (slot == null || slot.IsLocked || !slot.gameObject.activeInHierarchy)
        {
            return;
        }

        // 목록이 펼쳐져 있으면 줄을 선택 (선택 알림으로 강조, 윤곽선이 따라옴), 접혀 있으면 강조만 옮김
        if (_sideMenu.IsExpanded && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(slot.gameObject);
        }
        else
        {
            Highlight(slot);
        }
    }

    private void HandleSlotHighlight(CCampSlot slot, bool isHighlighted)
    {
        if (isHighlighted)
        {
            Highlight(slot);
        }
        else if (_highlighted == slot)
        {
            HighlightSelectedOrClear();
        }
    }

    private void HandleZoneHover(CHoverZone zone, bool isHovered)
    {
        CCampSlot slot = FindSlot(zone);

        if (slot == null)
        {
            return;
        }

        if (isHovered)
        {
            Highlight(slot);
        }
        // 줄 쪽에서 아직 강조 중이면(선택, 마우스) 그대로 둠
        else if (_highlighted == slot && !slot.IsHighlighted)
        {
            HighlightSelectedOrClear();
        }
    }

    private void HandleZoneClicked(CHoverZone zone)
    {
        CCampSlot slot = FindSlot(zone);

        if (slot != null)
        {
            Open(slot);
        }
    }

    /// <summary>
    /// 이 줄 하나만 강조하고, 열린 구역이면 윤곽선을 띄운다.
    /// </summary>
    private void Highlight(CCampSlot slot)
    {
        _highlighted = slot;
        SetPreferred(slot.gameObject);

        for (int i = 0; i < _slots.Length; i++)
        {
            _slots[i].SetHighlighted(_slots[i] == slot);
        }

        // 잠긴 구역은 윤곽선을 띄우지 않음 (목록에도 없음)
        if (slot.IsLocked || slot.Zone == null)
        {
            _outline.Hide();
        }
        else
        {
            _outline.Show(slot.Zone.transform);
        }
    }

    /// <summary>
    /// 패드로 선택해 둔 줄이 있으면 그 줄로 돌아가고, 없으면 강조를 모두 끈다.
    /// </summary>
    private void HighlightSelectedOrClear()
    {
        for (int i = 0; i < _slots.Length; i++)
        {
            if (_slots[i].IsSelected)
            {
                Highlight(_slots[i]);
                return;
            }
        }

        ClearHighlight();
    }

    private void ClearHighlight()
    {
        _highlighted = null;
        SetPreferred(null);

        for (int i = 0; i < _slots.Length; i++)
        {
            _slots[i].SetHighlighted(false);
        }

        _outline.Hide();
    }

    // 키보드, 패드로 선택을 잡을 때 강조 중인 줄을 먼저 고르도록 알림
    private void SetPreferred(GameObject row)
    {
        CSelectOnNavigate.SetPreferred(row);
    }

    // 구역과 짝인 줄 찾기 (몇 개뿐이라 처음부터 확인)
    private CCampSlot FindSlot(CHoverZone zone)
    {
        for (int i = 0; i < _slots.Length; i++)
        {
            if (_slots[i].Zone == zone)
            {
                return _slots[i];
            }
        }

        return null;
    }
}
