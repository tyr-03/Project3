using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[공통 화면(Screen) + 갈아 끼우는 파트(Part)]
연구실·무기고의 탭(알파, 편성, 강화)은 위 줄과 열고 닫는 방식이 같아 화면 하나(이 공통 화면)로 합치고,
탭마다 다른 내용은 파트(CCampManagePart)로 나눠 갈아 끼운다.
  공통 화면: 위 제목, [구역 이동] [다음 탭] 버튼, 열기·닫기, 뒤로가기
  빌려 쓰는 부품: 왼쪽 위 그림 칸(3D 미리보기)·이름·정보, 오른쪽 보유 목록(CUpgradeListPanel), 확인 창, 스탯 표 창
  파트   : 왼쪽 아래 줄들, 아래 줄 버튼, 그 파트만의 단축키 (편성: CFormationPart, 강화: CUpgradePart)
- 목록과 그림 칸은 그것을 쓰는 파트(UsesList)일 때만 켠다. 쓰지 않는 파트는 자기 배치를 직접 가진다.
- 화면이 하나뿐이라 "한 번에 하나만 열기"가 저절로 지켜진다. 탭이나 구역을 바꿀 때 열고 닫는 일이 없어 선택·3D가 꼬이지 않는다.
- 파트를 넘기거나 닫기 전에 그 파트의 RequestLeave를 거친다.

[구역]
- 구역(CCampManageZone)마다 동료/총기 중 무엇을 다루는지, 목록 제공자, 탭 순서가 정해져 있다.
- 구역 줄로 열면 그 구역의 첫 탭으로 열린다. 닫으면 지금 보고 있는 구역의 줄이 허브에서 선택된다.
- [구역 이동]은 잠기지 않은 다음 구역으로 옮긴다. 갈 수 있는 구역이 없으면 버튼을 숨긴다. 옮겨도 탭 순서(몇 번째 탭)는 유지한다.

[단축키 (CCampInputHandler, 이 화면이 맨 위 창일 때만)]
- Auto 입력   : 구역 이동
- Speed 입력  : 다음 탭
- Target 입력 : 정렬 목록 (목록 부품이 처리)
- 나머지는 파트가 처리한다.
- 뒤로가기는 파트가 먼저 받는다(Part.HandleBack). 파트가 처리하지 않으면 화면을 닫는다.
- 파트가 LocksSwitch면(편성의 스킬 편성 중) 두 버튼을 숨기고 단축키도 무시한다.
*/
#endregion
/// <summary>
/// 캠프 연구실·무기고의 공통 화면(Screen). 위 줄과 열기·닫기를 맡고, 구역과 탭(파트)을 갈아 끼운다.
/// 사용 방법
///  - UICampManage 프리팹에 있다. 연구실·무기고 구역 줄(CCampSlot)의 _screen에 연결하고, _zones에 구역별 내용을 채운다.
///  - 코드에서는 Open(연 구역 줄) / Close(). 파트는 Screen의 목록·그림 칸·확인 창을 빌려 쓴다.
/// </summary>
public class CCampManageScreen : CCampScreen
{
    #region 상수
    private const string InfoFormat = "{0} · {1} · Lv. {2}";
    #endregion

    #region 인스펙터
    [Header("구역별 내용 (연구실, 무기고)")]
    [SerializeField] private CCampManageZone[] _zones;

    [Header("위")]
    [SerializeField] private TMP_Text _titleLabel;
    [Tooltip("제목 줄 왼쪽의 지금 구역 이름")]
    [SerializeField] private TMP_Text _currentZoneLabel;
    [Tooltip("구역 이동 버튼")]
    [SerializeField] private Button _zoneButton;
    [SerializeField] private TMP_Text _zoneLabel;
    [Tooltip("다음 탭 버튼")]
    [SerializeField] private Button _tabButton;
    [SerializeField] private TMP_Text _tabLabel;

    [Header("왼쪽 위 (그림 칸, 이름)")]
    [SerializeField] private GameObject _detailPanel;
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
    private int _zoneIndex;
    private int _partIndex;
    private CUpgradeSource _watchingSource;     // 바뀜 알림을 켜 둔 제공자 (끌 때 같은 대상에서 끄기 위해)
    #endregion

    #region 프로퍼티
    // 지금 구역과 탭
    private CCampManageZone Zone => _zones[_zoneIndex];
    private CCampManagePart Part => Zone.parts[_partIndex];

    // 동료(false) / 총기(true) 구역
    public bool IsGunMode => Zone.isGunMode;
    // 지금 목록을 채우는 제공자
    public CUpgradeSource Source => Zone.source;
    // 왼쪽 상세에 보이는 대상 id (파트들이 같이 씀)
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
        if (_zones == null || _zones.Length == 0 || !AreZonesReady()
            || _titleLabel == null || _currentZoneLabel == null || _zoneButton == null || _zoneLabel == null || _tabButton == null || _tabLabel == null
            || _detailPanel == null || _portrait == null || _nameLabel == null || _infoLabel == null
            || _listPanel == null || _confirmDialog == null || _statPopup == null)
        {
            Debug.LogError("[CampManageScreen] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        _zoneButton.onClick.AddListener(OnClickZone);
        _tabButton.onClick.AddListener(OnClickTab);
        _listPanel.OnSortChanged += HandleListChanged;
        #endregion

        SetupParts();
    }
    #endregion

    #region 열기·닫기
    protected override void OnOpened()
    {
        _zoneIndex = FindZone(OpenSlot);
        _partIndex = 0;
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

    // 닫으면 지금 보고 있는 구역을 고름
    protected override CCampSlot GetReturnSlot()
    {
        return Zone.slot;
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
    /// 뒤로가기: 지금 파트에 물어본 뒤 닫는다.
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

    // OnSortChanged 이벤트를 받았을 때
    private void HandleListChanged()
    {
        Refresh();
    }

    /// <summary>
    /// 제목·위 버튼을 그리고, 파트가 쓰면 목록·그림 칸을 켜서 채운 뒤 지금 파트를 다시 그린다.
    /// </summary>
    public void Refresh()
    {
        if (!IsOpen)
        {
            return;
        }

        _titleLabel.text = Part.GetTitle(IsGunMode);
        _currentZoneLabel.text = Zone.slot.ZoneName;

        // 파트가 전환을 막으면(스킬 편성 중) 위 버튼을 숨김
        int nextZone = FindNextZone();
        _zoneButton.gameObject.SetActive(nextZone >= 0 && !Part.LocksSwitch);

        if (nextZone >= 0)
        {
            _zoneLabel.text = _zones[nextZone].slot.ZoneName;
        }

        _tabButton.gameObject.SetActive(Zone.parts.Length > 1 && !Part.LocksSwitch);
        _tabLabel.text = Zone.parts[NextPartIndex()].PartName;

        // 목록·그림 칸은 쓰는 파트일 때만
        _detailPanel.SetActive(Part.UsesList);
        _listPanel.gameObject.SetActive(Part.UsesList);

        if (Part.UsesList)
        {
            _listPanel.SetSource(Source);
        }
        else
        {
            HideModel();
        }

        Part.Refresh();
    }

    #region 탭 전환
    /// <summary>
    /// 다음 탭으로 넘어간다. 지금 파트가 허락하면 넘어간다.
    /// </summary>
    public void SwitchPart()
    {
        if (!IsOpen || Zone.parts.Length < 2)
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

    private int NextPartIndex()
    {
        return (_partIndex + 1) % Zone.parts.Length;
    }
    #endregion

    #region 구역 이동
    /// <summary>
    /// 잠기지 않은 다음 구역으로 옮긴다. 갈 곳이 없으면 아무것도 하지 않는다.
    /// </summary>
    public void MoveZone()
    {
        int next = FindNextZone();

        if (!IsOpen || next < 0)
        {
            return;
        }

        Part.RequestLeave(() => DoMoveZone(next));
    }

    /// <summary>
    /// 동료(false) / 총기(true) 구역으로 옮긴다. 그 구역이 없거나 잠겼으면 false
    /// </summary>
    public bool MoveToZone(bool isGunMode)
    {
        if (!IsOpen)
        {
            return false;
        }

        for (int i = 0; i < _zones.Length; i++)
        {
            if (i != _zoneIndex && _zones[i].isGunMode == isGunMode && !_zones[i].slot.IsLocked)
            {
                int target = i;
                Part.RequestLeave(() => DoMoveZone(target));
                return true;
            }
        }

        return false;
    }

    private void DoMoveZone(int zoneIndex)
    {
        if (!IsOpen)
        {
            return;
        }

        _listPanel.CloseSortList();
        Part.Exit();
        UnwatchSource();

        _zoneIndex = zoneIndex;
        _partIndex = Mathf.Min(_partIndex, Zone.parts.Length - 1);
        SelectedId = null;

        WatchSource();
        Part.OnZoneChanged();
        Part.Enter();
        Refresh();

        // 고르던 카드는 이전 구역 목록이라 사라졌으므로 파트의 처음 선택으로
        SelectFirst();
    }

    // 지금 다음부터 돌며 잠기지 않은 구역 (없으면 -1)
    private int FindNextZone()
    {
        for (int step = 1; step < _zones.Length; step++)
        {
            int index = (_zoneIndex + step) % _zones.Length;

            if (!_zones[index].slot.IsLocked)
            {
                return index;
            }
        }

        return -1;
    }

    // 연 구역 줄과 짝인 구역 (없으면 첫 구역)
    private int FindZone(CCampSlot slot)
    {
        for (int i = 0; i < _zones.Length; i++)
        {
            if (_zones[i].slot == slot)
            {
                return i;
            }
        }

        Debug.LogWarning("[CampManageScreen] 연 구역 줄과 짝인 구역이 없어 첫 구역으로 엽니다.", this);
        return 0;
    }

    private bool AreZonesReady()
    {
        for (int i = 0; i < _zones.Length; i++)
        {
            if (_zones[i].slot == null || _zones[i].source == null || _zones[i].parts == null || _zones[i].parts.Length == 0)
            {
                return false;
            }
        }

        return true;
    }

    // 파트마다 한 번만 준비 (같은 파트를 여러 구역이 같이 씀)
    private void SetupParts()
    {
        List<CCampManagePart> done = new List<CCampManagePart>();

        for (int i = 0; i < _zones.Length; i++)
        {
            for (int j = 0; j < _zones[i].parts.Length; j++)
            {
                CCampManagePart part = _zones[i].parts[j];

                if (!done.Contains(part))
                {
                    part.Setup(this);
                    done.Add(part);
                }
            }
        }
    }
    #endregion

    #region 버튼
    private void OnClickZone()
    {
        MoveZone();
    }

    private void OnClickTab()
    {
        SwitchPart();
    }
    #endregion

    private void SelectFirst()
    {
        SelectNow(Part.GetFirstSelected());
    }

    // 지금 제공자의 바뀜 알림 켜기·끄기 (강화·편성 결과가 팀원 데이터에 반영되면 다시 그림)
    private void WatchSource()
    {
        _watchingSource = Source;
        _watchingSource.OnChanged += HandleListChanged;
        _watchingSource.StartWatching();
    }

    private void UnwatchSource()
    {
        if (_watchingSource == null)
        {
            return;
        }

        _watchingSource.OnChanged -= HandleListChanged;
        _watchingSource.StopWatching();
        _watchingSource = null;
    }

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
            _modelPreview.Show(entry.previewModel, IsGunMode);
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

        input.OnAuto += HandleZoneKey;
        input.OnSpeed += HandleTabKey;
    }

    private void UnsubscribeInput()
    {
        CCampInputHandler input = CCampInputHandler.Instance;

        if (input == null)
        {
            return;
        }

        input.OnAuto -= HandleZoneKey;
        input.OnSpeed -= HandleTabKey;
    }

    // Auto 입력: 구역 이동
    private void HandleZoneKey()
    {
        if (IsTop && !Part.LocksSwitch)
        {
            MoveZone();
        }
    }

    // Speed 입력: 다음 탭
    private void HandleTabKey()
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
    public static int FindIndex(List<CUpgradeEntry> list, string id)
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
