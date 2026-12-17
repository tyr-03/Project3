using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

#region 상세 설명
/*
[공통 화면(Screen) + 갈아 끼우는 파트(Part)]
강화·편성 화면은 공통 부분이 많아 화면 하나(이 공통 화면)로 합치고, 다른 부분만 파트(CCampManagePart)로 나눠 갈아 끼운다.
  공통 화면: 위 제목·전환 버튼 2개, 왼쪽 위 그림 칸(3D 미리보기 하나)·이름·정보, 오른쪽 보유 목록(CUpgradeListPanel), 확인 창, 스탯 표 창
  파트   : 왼쪽 아래 줄들, 아래 줄 버튼, 그 파트만의 단축키 (편성: CFormationPart, 강화: CUpgradePart)
- 화면이 하나뿐이라 "강화·편성은 하나만 열기"가 저절로 지켜진다. 전환할 때 열고 닫는 일이 없어 선택·3D가 꼬이지 않고, 뒤로가기는 언제나 허브로 간다.
- 동료 ⇄ 총기와 고른 대상(SelectedId)은 공통 화면이 들고 있어, 편성에서 보던 동료를 강화로 넘어가도 그대로 본다.
- 정렬도 목록이 하나라 두 파트가 같이 쓴다.
- 파트를 넘기거나 닫기 전에 그 파트의 RequestLeave를 거친다. 편성은 적용하지 않은 변경이 있으면 확인 창으로 묻는다.

[단축키 (CCampInputHandler, 이 화면이 맨 위 창일 때만)]
- Auto 입력   : 동료 ⇄ 총기
- Speed 입력  : 편성 ⇄ 강화
- Target 입력 : 정렬 목록 (목록 부품이 처리)
- 나머지는 파트가 처리한다. (편성: 슬롯 고르기, 스킬 편성 / 강화: 탭 바꾸기, 미리보기)
- 뒤로가기는 파트가 먼저 받는다(Part.HandleBack). 파트가 처리하지 않으면 화면을 닫는다.
- 파트가 LocksSwitch면(편성의 스킬 편성 중) 두 전환 버튼을 숨기고 단축키도 무시한다.
*/
#endregion
/// <summary>
/// 캠프 강화·편성의 공통 화면(Screen). 공통 부분과 열기·닫기를 맡고, 파트(편성, 강화)를 갈아 끼운다.
/// 사용 방법
///  - UICampManage 프리팹에 있다. 캠프 구역 줄(CCampSlot)의 _screen에 연결하고 _screenPage로 처음 파트를 정한다. (0 편성, 1 강화)
///  - 코드에서는 Open(파트 번호) / Close(). 파트는 _parts에 순서대로 연결한다.
/// </summary>
public class CCampManageScreen : CCampScreen
{
    #region 상수
    private const string InfoFormat = "{0} · {1} · Lv. {2}";
    #endregion

    #region 인스펙터
    [Header("갈아 끼우는 파트 (0 편성, 1 강화)")]
    [SerializeField] private CCampManagePart[] _parts;

    [Header("목록 제공자 (동료 / 총기)")]
    [SerializeField] private CUpgradeSource _companionSource;
    [SerializeField] private CUpgradeSource _gunSource;

    [Header("위")]
    [SerializeField] private TMP_Text _titleLabel;
    [Tooltip("동료 ⇄ 총기 버튼")]
    [SerializeField] private Button _modeButton;
    [SerializeField] private TMP_Text _modeLabel;
    [Tooltip("편성 ⇄ 강화 버튼")]
    [SerializeField] private Button _partButton;
    [SerializeField] private TMP_Text _partLabel;

    [Header("왼쪽 위 (그림 칸, 이름)")]
    [SerializeField] private Image _portrait;
    [Tooltip("3D 모델을 띄울 미리보기 (비어도 됨) 대상에 모델이 있으면 그림 대신 모델을 보여 준다")]
    [SerializeField] private CModelPreview _modelPreview;
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _infoLabel;

    [Header("오른쪽 목록 · 공용 창")]
    [SerializeField] private CUpgradeListPanel _listPanel;
    [SerializeField] private CConfirmDialog _confirmDialog;
    [SerializeField] private CStatTablePopup _statPopup;
    #endregion

    #region 내부 변수
    private int _partIndex;
    private bool _isGunMode;
    private CUpgradeSource _watchingSource;     // 바뀜 알림을 켜 둔 제공자 (끌 때 같은 대상에서 끄기 위해)
    #endregion

    #region 프로퍼티
    // 지금 보이는 파트
    private CCampManagePart Part => _parts[_partIndex];

    // 동료(false) / 총기(true)
    public bool IsGunMode => _isGunMode;
    // 지금 목록을 채우는 제공자
    public CUpgradeSource Source => _isGunMode ? _gunSource : _companionSource;
    // 왼쪽 상세에 보이는 대상 id (두 파트가 같이 씀)
    public string SelectedId { get; set; }
    public CUpgradeListPanel ListPanel => _listPanel;
    public CConfirmDialog ConfirmDialog => _confirmDialog;
    public CStatTablePopup StatPopup => _statPopup;
    // 이 화면이 맨 위 창인지 (스탯 표·확인 창·정렬 목록이 위에 있으면 false → 단축키 무시)
    public bool IsTop => CBackKeyStack.IsTop(this);
    #endregion

    #region 이벤트 함수
    protected override void Awake()
    {
        base.Awake();

        #region NullCheck
        if (_parts == null || _parts.Length == 0 || _companionSource == null || _gunSource == null
            || _titleLabel == null || _modeButton == null || _modeLabel == null || _partButton == null || _partLabel == null
            || _portrait == null || _nameLabel == null || _infoLabel == null
            || _listPanel == null || _confirmDialog == null || _statPopup == null)
        {
            Debug.LogError("[CampManageScreen] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        _modeButton.onClick.AddListener(ToggleMode);
        _partButton.onClick.AddListener(SwitchPart);
        _listPanel.OnSortChanged += Refresh;
        #endregion

        for (int i = 0; i < _parts.Length; i++)
        {
            _parts[i].Setup(this);
        }
    }
    #endregion

    #region 열기·닫기
    protected override void OnOpened()
    {
        _partIndex = Mathf.Clamp(OpenPage, 0, _parts.Length - 1);
        _isGunMode = false;
        SelectedId = null;

        WatchSource();
        SubscribeInput();
        Part.Enter();
        Refresh();
    }

    protected override GameObject GetFirstSelected()
    {
        return Part.GetFirstSelected();
    }

    protected override void OnClosed()
    {
        _statPopup.Close();
        _listPanel.CloseSortList();
        Part.Exit();
        UnsubscribeInput();
        UnwatchSource();

        // 닫힌 뒤에도 전용 카메라가 계속 찍지 않게
        HideModel();
    }

    /// <summary>
    /// 뒤로가기: 지금 파트에 물어본 뒤(편성의 적용 전 변경 등) 닫는다.
    /// </summary>
    public override bool HandleBack()
    {
        if (!IsOpen)
        {
            return false;
        }

        // 파트 안에서 먼저 처리 (자리 바꾸기 취소, 스킬 편성에서 돌아가기 등)
        if (Part.HandleBack())
        {
            return true;
        }

        RequestClose();
        return true;
    }

    /// <summary>
    /// 지금 파트에 물어본 뒤 닫는다. (뒤로 버튼, 뒤로가기)
    /// </summary>
    public void RequestClose()
    {
        Part.RequestLeave(Close);
    }
    #endregion

    /// <summary>
    /// 제목·전환 버튼을 그리고 지금 파트를 다시 그린다.
    /// </summary>
    public void Refresh()
    {
        if (!IsOpen)
        {
            return;
        }

        _titleLabel.text = Part.GetTitle(_isGunMode);
        _modeLabel.text = Part.GetTitle(!_isGunMode);

        // 파트가 하나뿐이거나 파트가 전환을 막으면(스킬 편성 중) 전환 버튼을 숨김
        _modeButton.gameObject.SetActive(!Part.LocksSwitch);
        _partButton.gameObject.SetActive(_parts.Length > 1 && !Part.LocksSwitch);
        _partLabel.text = _parts[NextPartIndex()].PartName;

        _listPanel.SetSource(Source);
        Part.Refresh();
    }

    #region 파트 전환 · 동료 ⇄ 총기
    /// <summary>
    /// 다음 파트로 넘어간다 (편성 ⇄ 강화). 지금 파트가 허락하면(적용 전 변경 확인 등) 넘어간다.
    /// </summary>
    public void SwitchPart()
    {
        if (!IsOpen || _parts.Length < 2)
        {
            return;
        }

        Part.RequestLeave(DoSwitchPart);
    }

    private void DoSwitchPart()
    {
        // 확인 창을 기다리는 사이 화면이 닫혔으면 넘어가지 않음
        if (!IsOpen)
        {
            return;
        }

        _listPanel.CloseSortList();
        Part.Exit();
        _partIndex = NextPartIndex();
        Part.Enter();
        Refresh();
        SelectFirst();
    }

    /// <summary>
    /// 동료 ⇄ 총기 (두 파트 공통)
    /// </summary>
    public void ToggleMode()
    {
        SetGunMode(!_isGunMode);
    }

    /// <summary>
    /// 동료(false) / 총기(true)를 정하고 다시 그린다. 고른 대상은 새 목록에서 다시 고른다.
    /// </summary>
    public void SetGunMode(bool isGunMode)
    {
        if (!IsOpen)
        {
            return;
        }

        UnwatchSource();
        _isGunMode = isGunMode;
        SelectedId = null;
        WatchSource();

        Part.OnModeChanged();
        Refresh();

        // 목록이 바뀌어 고르던 카드가 사라졌으면 목록에서 다시 고름 (목록이 비었으면 파트의 처음 선택)
        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;

        if (EventSystem.current != null && (selected == null || !selected.activeInHierarchy))
        {
            GameObject card = _listPanel.FindCard(SelectedId);
            EventSystem.current.SetSelectedGameObject(card != null ? card : Part.GetFirstSelected());
        }
    }

    private int NextPartIndex()
    {
        return (_partIndex + 1) % _parts.Length;
    }

    private void SelectFirst()
    {
        GameObject first = Part.GetFirstSelected();

        if (first != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(first);
        }
    }

    // 지금 제공자의 바뀜 알림 켜기·끄기 (강화·편성 결과가 팀원 데이터에 반영되면 다시 그림)
    private void WatchSource()
    {
        _watchingSource = Source;
        _watchingSource.OnChanged += Refresh;
        _watchingSource.StartWatching();
    }

    private void UnwatchSource()
    {
        if (_watchingSource == null)
        {
            return;
        }

        _watchingSource.OnChanged -= Refresh;
        _watchingSource.StopWatching();
        _watchingSource = null;
    }
    #endregion

    #region 왼쪽 위 (그림 칸, 이름)
    /// <summary>
    /// 대상의 그림(3D 모델이 있으면 모델)과 이름·정보를 그린다. null이면 비운다.
    /// </summary>
    public void DrawEntry(CUpgradeEntry entry)
    {
        if (entry == null)
        {
            HideModel();
            _portrait.enabled = false;
            _nameLabel.text = string.Empty;
            _infoLabel.text = string.Empty;
            return;
        }

        _nameLabel.text = entry.displayName;
        _infoLabel.text = string.Format(InfoFormat, entry.kindName, entry.grade, entry.level);

        // 모델이 있고 미리보기가 쓸 수 있으면 3D 모델, 아니면 그림
        bool canShowModel = entry.previewModel != null && _modelPreview != null && _modelPreview.isActiveAndEnabled;

        if (canShowModel)
        {
            _modelPreview.Show(entry.previewModel, _isGunMode);
            _portrait.enabled = false;
            return;
        }

        HideModel();
        _portrait.sprite = entry.portrait;
        _portrait.enabled = entry.portrait != null;
    }

    private void HideModel()
    {
        if (_modelPreview != null && _modelPreview.IsShowing)
        {
            _modelPreview.Hide();
        }
    }
    #endregion

    #region 단축키 (CCampInputHandler)
    private void SubscribeInput()
    {
        CCampInputHandler input = CCampInputHandler.Instance;

        if (input == null)
        {
            // 단축키 없이도 마우스·이동·확인으로 모두 조작할 수 있어 경고만
            Debug.LogWarning("[CampManageScreen] CCampInputHandler가 씬에 없어 단축키를 쓸 수 없습니다.", this);
            return;
        }

        input.OnAuto += HandleModeKey;
        input.OnSpeed += HandlePartKey;
    }

    private void UnsubscribeInput()
    {
        CCampInputHandler input = CCampInputHandler.Instance;

        if (input == null)
        {
            return;
        }

        input.OnAuto -= HandleModeKey;
        input.OnSpeed -= HandlePartKey;
    }

    // Auto 입력: 동료 ⇄ 총기
    private void HandleModeKey()
    {
        if (IsTop && !Part.LocksSwitch)
        {
            ToggleMode();
        }
    }

    // Speed 입력: 편성 ⇄ 강화
    private void HandlePartKey()
    {
        if (IsTop && !Part.LocksSwitch)
        {
            SwitchPart();
        }
    }
    #endregion

    /// <summary>
    /// 목록에서 id의 위치. 없으면 -1 (파트들이 같이 씀)
    /// </summary>
    public static int FindIndex(System.Collections.Generic.List<CUpgradeEntry> list, string id)
    {
        if (string.IsNullOrEmpty(id))
        {
            return -1;
        }

        for (int i = 0; i < list.Count; i++)
        {
            if (list[i].id == id)
            {
                return i;
            }
        }

        return -1;
    }
}
