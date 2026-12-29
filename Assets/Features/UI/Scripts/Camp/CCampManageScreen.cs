using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Cysharp.Threading.Tasks;

#region 상세 설명
/*
[공통 화면(Screen) + 갈아 끼우는 파트(Part)]
연구실·무기고의 탭(알파, 편성, 강화)은 위 줄과 열고 닫는 방식이 같아 화면 하나(이 공통 화면)로 합치고,
탭마다 다른 내용은 파트(CCampManagePart)로 나눠 갈아 끼운다.
  공통 화면: 위쪽 [돌아가기], 탭 묶음(알파 / 편성 / 강화), 구역 묶음(연구실 / 무기고), 열기·닫기, 뒤로가기
  빌려 쓰는 부품: 왼쪽 상세(CItemDetailView), 오른쪽 보유 목록(CUpgradeListPanel), 확인 창, 전체 능력치 창, 능력치 비교 창
  파트   : 왼쪽 아래 줄들, 아래 줄 버튼, 그 파트만의 단축키 (편성: CFormationPart, 강화: CUpgradePart)
- 목록과 상세는 그것을 쓰는 파트(UsesList, UsesDetail)일 때만 켠다. 쓰지 않는 파트는 자기 배치를 직접 가진다.
- 화면이 하나뿐이라 "한 번에 하나만 열기"가 저절로 지켜진다. 탭이나 구역을 바꿀 때 열고 닫는 일이 없어 선택·3D가 꼬이지 않는다.
- 파트를 넘기거나 닫기 전에 그 파트의 RequestLeave를 거친다.

[구역]
- 구역(CCampManageZone)마다 동료/총기 중 무엇을 다루는지, 목록 제공자, 탭 순서가 정해져 있다.
- 구역 줄로 열면 그 구역의 첫 탭으로 열린다. 닫으면 지금 보고 있는 구역의 줄이 허브에서 선택된다.
- 구역 묶음에서 다른 구역을 누르거나 단축키로 옮긴다. 갈 수 있는 구역이 없으면 구역 묶음을 숨긴다. 옮겨도 탭 순서(몇 번째 탭)는 유지한다.

[단축키 (CCampInputHandler, 이 화면이 맨 위 창일 때만)]
- Auto 입력   : 구역 이동
- Speed 입력  : 다음 탭
- Target 입력 : 정렬 목록 (목록 부품이 처리)
- 나머지는 파트가 처리한다.
- 뒤로가기는 파트가 먼저 받는다(Part.HandleBack). 파트가 처리하지 않으면 화면을 닫는다.
*/
#endregion
/// <summary>
/// 캠프 연구실·무기고의 공통 화면(Screen). 위 줄과 열기·닫기를 맡고, 구역과 탭(파트)을 갈아 끼운다.
/// 사용 방법
///  - UICampManage 프리팹에 있다. 연구실·무기고 구역 줄(CCampSlot)의 _screen에 연결하고, _zones에 구역별 내용을 채운다.
///  - 코드에서는 Open(연 구역 줄) / Close(). 파트는 Screen의 목록, 상세, 확인 창을 빌려 쓴다.
/// </summary>
public class CCampManageScreen : CCampScreen
{
    #region 인스펙터
    [Header("구역별 내용 (연구실, 무기고)")]
    [SerializeField] private CCampManageZone[] _zones;

    [Header("위")]
    [Tooltip("돌아가기")]
    [SerializeField] private Button _backButton;
    [Tooltip("탭 묶음. 구역의 parts와 같은 순서")]
    [SerializeField] private CTopTabGroup _partTabs;
    [Tooltip("구역 묶음. _zones와 같은 순서")]
    [SerializeField] private CTopTabGroup _zoneTabs;
    [SerializeField] private CanvasGroup _zoneCover;

    [Header("왼쪽 상세 (그림, 그래프, 이름)")]
    [SerializeField] private CItemDetailView _detail;

    [Header("오른쪽 목록 · 공용 창")]
    [SerializeField] private CUpgradeListPanel _listPanel;
    [SerializeField] private CConfirmDialog _confirmDialog;
    [SerializeField] private CStatTablePopup _statPopup;
    [SerializeField] private CGunComparePopup _comparePopup;
    #endregion

    #region 내부 변수
    private CancellationTokenSource _prepareCts;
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
    public CGunComparePopup ComparePopup => _comparePopup;
    // 왼쪽 그림과 그래프 (UsesDetail인 파트만 씀)
    public CItemDetailView Detail => _detail;
    // 이 화면이 맨 위 창인지 (능력치 창, 확인 창, 정렬 목록이 위에 있으면 false → 단축키 무시)
    public bool IsTop => CBackKeyStack.IsTop(this);
    #endregion

    #region 이벤트 함수
    protected override void Awake()
    {
        base.Awake();

        #region NullCheck
        if (_zones == null || _zones.Length == 0 || !AreZonesReady()
            || _backButton == null || _partTabs == null || _zoneTabs == null
            || _detail == null || _listPanel == null || _confirmDialog == null || _statPopup == null || _comparePopup == null)
        {
            Debug.LogError("[CampManageScreen] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        _backButton.onClick.AddListener(OnClickBack);
        _partTabs.OnSelected += HandlePartSelected;
        _zoneTabs.OnSelected += HandleZoneSelected;
        _listPanel.OnSortChanged += HandleListChanged;
        #endregion

        SetupParts();
    }

    private void Start()
    {
        if (!IsOpen && TransitionScreen != null)
        {
            _prepareCts = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());
            PrepareAsync(_prepareCts.Token).Forget();
        }
    }

    protected override void OnDisable()
    {
        _prepareCts?.Cancel();
        base.OnDisable();
    }

    protected override void OnBeforeOpen()
    {
        // 준비 중에 진입하면 화면과 입력 상태부터 원래대로 돌려놓는다.
        _prepareCts?.Cancel();
    }

    // 캠프 로딩 중 첫 탭의 레이아웃과 글꼴을 나눠 준비한다. 구역을 열거나 첫 선택을 옮기지 않는다.
    private async UniTask PrepareAsync(CancellationToken token)
    {
        CanvasGroup screen = TransitionScreen;
        float alpha = screen.alpha;
        bool interactable = screen.interactable;
        bool blocksRaycasts = screen.blocksRaycasts;
        bool showList = _listPanel.gameObject.activeSelf;
        bool showDetail = _detail.gameObject.activeSelf;
        CCampManagePart part = null;

        try
        {
            await UniTask.NextFrame(token, cancelImmediately: true);
            screen.alpha = 0f;
            screen.interactable = false;
            screen.blocksRaycasts = false;
            _listPanel.gameObject.SetActive(false);
            _detail.gameObject.SetActive(false);
            screen.gameObject.SetActive(true);

            foreach (CCampManageZone zone in _zones)
            {
                if (zone.slot.IsLocked)
                {
                    continue;
                }

                await UniTask.NextFrame(token, cancelImmediately: true);
                part = zone.parts[0];
                part.gameObject.SetActive(true);
                _detail.gameObject.SetActive(part.UsesDetail);
                await UniTask.NextFrame(token, cancelImmediately: true);
                part.gameObject.SetActive(false);
                part = null;

                if (zone.parts[0].UsesList)
                {
                    _listPanel.gameObject.SetActive(true);
                    int count = zone.source.GetList(EUpgradeSort.Level, false).Count;
                    for (int i = 0; i < count; i++)
                    {
                        await UniTask.NextFrame(token, cancelImmediately: true);
                        _listPanel.PrepareCard(count);
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            // 구역 진입 또는 캠프 종료
        }
        finally
        {
            screen.gameObject.SetActive(false);
            if (part != null)
            {
                part.gameObject.SetActive(false);
            }

            _listPanel.gameObject.SetActive(showList);
            _detail.gameObject.SetActive(showDetail);
            screen.alpha = alpha;
            screen.interactable = interactable;
            screen.blocksRaycasts = blocksRaycasts;
            _prepareCts.Dispose();
            _prepareCts = null;
        }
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
        _comparePopup.Close();
        _listPanel.CloseSortList();
        _listPanel.ResetOrder();
        Part.Exit();
        UnsubscribeInput();
        UnwatchSource();

        // 닫힌 뒤에도 전용 카메라가 계속 찍지 않게
        _detail.HideModel();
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
    /// 위쪽 탭 표시를 맞추고, 파트가 쓰면 목록과 상세를 켠 뒤 지금 파트를 다시 그린다.
    /// </summary>
    public void Refresh()
    {
        if (!IsOpen)
        {
            return;
        }

        RefreshTabs();

        // 목록과 상세는 쓰는 파트일 때만
        _detail.gameObject.SetActive(Part.UsesDetail);
        _listPanel.gameObject.SetActive(Part.UsesList);

        if (Part.UsesList)
        {
            _listPanel.SetSource(Source);
        }

        if (!Part.UsesDetail)
        {
            _detail.HideModel();
        }

        Part.Refresh();
    }

    // 위쪽 탭 묶음과 구역 묶음의 이름과 고른 칸
    private void RefreshTabs()
    {
        for (int i = 0; i < Zone.parts.Length; i++)
        {
            _partTabs.SetName(i, Zone.parts[i].PartName);
        }

        for (int i = 0; i < _zones.Length; i++)
        {
            _zoneTabs.SetName(i, _zones[i].slot.ZoneName);
        }

        _partTabs.SetCurrent(_partIndex);
        _zoneTabs.SetCurrent(_zoneIndex);
        _zoneTabs.gameObject.SetActive(FindNextZone() >= 0);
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

        ShowPart(NextPartIndex());
    }

    // 지금 파트가 허락하면 그 번호의 탭으로 넘어간다
    private void ShowPart(int partIndex)
    {
        Part.RequestLeave(() => DoSwitchPart(partIndex));
    }

    private void DoSwitchPart(int partIndex)
    {
        // 확인 창을 기다리는 사이 화면이 닫혔으면 넘어가지 않음
        if (!IsOpen)
        {
            return;
        }

        _listPanel.CloseSortList();
        _listPanel.ResetOrder();
        Part.Exit();
        _partIndex = partIndex;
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
        if (!IsOpen || IsTransitioning || zoneIndex == _zoneIndex || _zones[zoneIndex].slot.IsLocked)
        {
            return;
        }

        _zoneTabs.SetCurrent(zoneIndex);
        if (!TryChangeZone(_zones[zoneIndex].slot, _zoneCover, () => ChangeZone(zoneIndex), SelectFirst))
        {
            ChangeZone(zoneIndex);
            SelectFirst();
        }
    }

    private void ChangeZone(int zoneIndex)
    {
        _listPanel.CloseSortList();
        _listPanel.ResetOrder();
        Part.Exit();
        UnwatchSource();

        _zoneIndex = zoneIndex;
        _partIndex = Mathf.Min(_partIndex, Zone.parts.Length - 1);
        SelectedId = null;

        WatchSource();
        Part.OnZoneChanged();
        Part.Enter();
        Refresh();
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
    private void OnClickBack()
    {
        HandleBack();
    }
    #endregion

    // 탭 묶음에서 다른 탭을 눌렀을 때
    private void HandlePartSelected(int index)
    {
        ShowPart(index);
    }

    // 구역 묶음에서 다른 구역을 눌렀을 때
    private void HandleZoneSelected(int index)
    {
        Part.RequestLeave(() => DoMoveZone(index));
    }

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
        if (IsTop)
        {
            MoveZone();
        }
    }

    // Speed 입력: 다음 탭
    private void HandleTabKey()
    {
        if (IsTop)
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
