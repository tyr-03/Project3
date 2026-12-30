using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[화면 구성]
  위  : 돌아가기, 동료와 총기 탭(Auto 입력), 확률 정보 버튼(NextFloor 입력), 보유 복제 코어
  왼쪽: 배너 목록 (통상 + 한정 4종. 커서가 온 줄의 배너가 가운데에 보이고, 소환 대상과 확률 정보가 바뀜)
  가운데: 배너 그림. 이름과 분류 글자는 그림에 넣지 않고 목록에 쓴다.
  아래: 여러 회 소환 확정 규칙, [1회 소환] [여러 회 소환] (가격 표시, 코어가 모자라면 누를 수 없음)
- 단축키는 이 화면이 맨 위 창일 때만 처리한다. 소환 버튼에는 실수를 막으려고 단축키를 두지 않는다.
- 총기 소환은 해금 id(_gunUnlockFeatureId)가 열려야 보인다. 잠긴 동안은 동료 소환만 있고 탭을 숨긴다.
  해금 정보는 스테이지 진행 매니저(CStageProgressManager)에서 읽는다. 매니저가 없는 씬에서는 열린 것으로 본다.

[소환 흐름]
UI는 소환 버튼과 결과 표시만 맡는다. 재화 차감, 확률, 지급, 조각 변환, 저장은 모두 가챠 매니저가 한다.
  1) 소환 버튼 → 확인 창 (지금 코어 → 소환 뒤 코어)
  2) 확인 → 매니저의 소환 함수
  3) 매니저가 한 장마다 결과 알림(OnCompanionResult / OnWeaponResult)을 보냄 → 결과 목록에 쌓음
  4) 매니저가 소환 끝 알림(OnCompanionGacha / OnWeaponGacha)을 보냄 → 결과 창을 열고 코어 표시를 다시 그림
- 결과 창의 [다시 소환]도 같은 흐름으로 확인 창을 거친다.

[한정 배너]
- 한정 배너는 그 직군, 총종만 나온다. 배너마다 대상(BannerLook의 companionType, gunType)을 인스펙터에서 정한다.
- 확률 데이터는 매니저가 상시 목록에서 대상만 골라 만든다. (CreateCompanionProb / CreateWeaponProb)
  소환과 확률 정보 창이 같은 데이터를 쓰므로 보여 주는 확률과 실제 확률이 같다. 확정 SR도 그 대상 안에서 나온다.
- 가격과 횟수는 상시 소환과 같다.

[안내가 배너를 고정할 때]
- 안내가 LockBanner를 부르면 그 배너로 열리고, 결과 창에서 다시 소환할 수 없다. UnlockBanner로 푼다.

[가챠 매니저]
- 가챠 매니저는 싱글톤이 없어 화면이 열릴 때 씬에서 한 번 찾는다.
- 매니저는 코어가 모자라 소환하지 못해도 알리지 않는다. 그래서 소환 버튼을 미리 막는다. (매니저 가격 조회 + 보유 코어 비교)
[코어 표시]
화면이 열려 있는 동안 재화가 바뀌면(CCurrencyManager.OnSaveRequested) 소환 버튼만 다시 그린다. 보유 코어 숫자는 CCurrencyView가 그린다.
*/
#endregion
/// <summary>
/// 캠프 소환 구역에서 여는 가챠 화면. 배너 목록과 소환 버튼, 결과 창, 확률 정보 창을 묶는다.
/// 사용 방법
///  - UIGacha 프리팹에 있다. 캠프 구역 줄(CCampSlot)의 _screen에 연결하면 그 구역을 열 때 열린다.
///  - 씬에 가챠 매니저(GachaManager 프리팹)가 있어야 소환할 수 있다.
/// </summary>
public class CGachaScreen : CCampScreen
{
    #region 상수
    private const string CompanionTabText = "동료";
    private const string GunTabText = "총기";
    private const string BannerFormat = "{0} 소환";              // 예) 딜러 소환
    private const string PullFormat = "{0}회 소환";
    private const string RetryFormat = "다시 {0}회";
    private const string GuaranteeFormat = "{0}회 소환 시";       // 아래에 크게 "SR 1회 확정"
    private const string ConfirmTitleFormat = "{0} {1}회 소환";   // 예) 딜러 10회 소환
    private const string ConfirmText = "소환";
    private const string CancelText = "취소";
    // 확인 창: 지금 코어는 작고 흐리게, 소환 뒤 코어는 크게
    private const string NowCoreFormat = "<size=32><color=#A6A8A8>{0:N0}</color></size>";
    private const string AfterCoreFormat = "{0:N0}";

    private const int CompanionTab = 0;
    private const int GunTab = 1;
    private const int SingleNum = 1;
    private const int NoBanner = -1;
    #endregion

    #region 인스펙터
    [Serializable]
    private class BannerLook
    {
        [Tooltip("배너 이름. 목록, 확률 창, 확인 창에서 뒤에 '소환'이 붙는다")]
        public string name;
        [Tooltip("목록에서 이름 위에 쓰는 분류 (상시, 직군 한정)")]
        public string caption;
        public Color captionColor = Color.white;
        public Sprite banner;                   // 가운데 큰 배너 그림
        public Sprite thumb;                    // 왼쪽 목록 그림
        public CompanionType companionType;     // 동료 한정 배너의 직군 (통상 칸은 쓰지 않음)
        public GunType gunType;                 // 총기 한정 배너의 총종 (통상 칸은 쓰지 않음)
    }

    [Header("위")]
    [SerializeField] private Button _backButton;
    [Tooltip("동료, 총기 순서")]
    [SerializeField] private CTopTabGroup _tabs;
    [SerializeField] private Button _rateButton;
    [Tooltip("총기 소환을 여는 해금 id (스테이지 데이터의 UnlockFeatureId). 비우면 처음부터 열림")]
    [SerializeField] private string _gunUnlockFeatureId;

    [Header("배너 (순서: 통상, 한정 4종)")]
    [SerializeField] private Image _bannerImage;
    [SerializeField] private CGachaBannerTab[] _bannerTabs;
    [SerializeField] private BannerLook[] _companionLooks;
    [SerializeField] private BannerLook[] _gunLooks;

    [Header("아래")]
    [SerializeField] private TMP_Text _guaranteeLabel;
    [SerializeField] private CGachaPullButton _singleButton;
    [SerializeField] private CGachaPullButton _multiButton;

    [Header("창")]
    [SerializeField] private CConfirmDialog _confirmDialog;
    [SerializeField] private CGachaResultPanel _resultPanel;
    [SerializeField] private CGachaRatePopup _ratePopup;
    [Tooltip("총기 결과 그림을 고를 때 쓴다")]
    [SerializeField] private CUIArtData _art;
    #endregion

    #region 내부 변수
    private CGachaManager _gacha;
    private bool _isGunMode;
    private bool _lastIsMulti;          // 마지막으로 소환한 버튼 (다시 소환용)
    private int _bannerIndex;           // 왼쪽 목록에서 고른 배너 (0은 통상)
    private int _lockedBanner = NoBanner;   // 안내가 고정한 배너
    private readonly List<CGachaResult> _results = new List<CGachaResult>();
    private CCurrencyManager _currency;  // 열려 있는 동안 구독한 재화 매니저
    #endregion

    #region 프로퍼티
    // 이 화면이 맨 위 창인지 (위에 다른 창이 있으면 단축키 무시)
    private bool IsTop => CBackKeyStack.IsTop(this);
    private BannerLook[] Looks => _isGunMode ? _gunLooks : _companionLooks;
    private BannerLook CurrentLook => Looks[_bannerIndex];
    #endregion

    #region 이벤트 함수
    protected override void Awake()
    {
        base.Awake();

        #region NullCheck
        if (_backButton == null || _tabs == null || _rateButton == null || _bannerImage == null || _bannerTabs == null
            || _companionLooks == null || _gunLooks == null
            || _bannerTabs.Length != _companionLooks.Length || _bannerTabs.Length != _gunLooks.Length
            || _guaranteeLabel == null || _singleButton == null || _multiButton == null
            || _confirmDialog == null || _resultPanel == null || _ratePopup == null || _art == null)
        {
            Debug.LogError("[GachaScreen] 인스펙터에 연결되지 않은 참조가 있거나 배너 수가 다릅니다.", this);
            enabled = false;
            return;
        }
        #endregion

        #region BindEvents
        _backButton.onClick.AddListener(OnClickBack);
        _rateButton.onClick.AddListener(OnClickRate);
        _singleButton.Button.onClick.AddListener(OnClickSingle);
        _multiButton.Button.onClick.AddListener(OnClickMulti);
        _tabs.OnSelected += HandleTabSelected;

        for (int i = 0; i < _bannerTabs.Length; i++)
        {
            _bannerTabs[i].OnChosen += HandleBannerChosen;
        }
        #endregion

        _tabs.SetName(CompanionTab, CompanionTabText);
        _tabs.SetName(GunTab, GunTabText);
    }
    #endregion

    #region 열기, 닫기
    protected override void OnOpened()
    {
        _isGunMode = false;
        _bannerIndex = Mathf.Max(0, _lockedBanner);
        // 싱글톤이 없어 씬에서 찾는다 (열 때 한 번)
        _gacha = FindObjectOfType<CGachaManager>();

        if (_gacha == null)
        {
            Debug.LogWarning("[GachaScreen] 가챠 매니저가 없습니다.", this);
        }
        else
        {
            _gacha.OnCompanionResult += HandleCompanionResult;
            _gacha.OnWeaponResult += HandleWeaponResult;
            _gacha.OnCompanionGacha += HandleGachaFinished;
            _gacha.OnWeaponGacha += HandleGachaFinished;
        }

        if (CCampInputHandler.Instance != null)
        {
            CCampInputHandler.Instance.OnAuto += HandleTabKey;
            CCampInputHandler.Instance.OnNextFloor += HandleRateKey;
        }

        _currency = CCurrencyManager.Instance;

        if (_currency != null)
        {
            _currency.OnSaveRequested += HandleCurrencyChanged;
        }

        Refresh();
    }

    // 여러 회 → 1회 → 배너 목록 순으로, 지금 누를 수 있는 것을 먼저 고른다
    protected override GameObject GetFirstSelected()
    {
        if (CanPay(true))
        {
            return _multiButton.gameObject;
        }

        if (CanPay(false))
        {
            return _singleButton.gameObject;
        }

        return _bannerTabs[_bannerIndex].gameObject;
    }

    protected override void OnClosed()
    {
        _confirmDialog.Cancel();
        _ratePopup.Close();
        _resultPanel.Close();

        if (_gacha != null)
        {
            _gacha.OnCompanionResult -= HandleCompanionResult;
            _gacha.OnWeaponResult -= HandleWeaponResult;
            _gacha.OnCompanionGacha -= HandleGachaFinished;
            _gacha.OnWeaponGacha -= HandleGachaFinished;
            _gacha = null;
        }

        if (CCampInputHandler.Instance != null)
        {
            CCampInputHandler.Instance.OnAuto -= HandleTabKey;
            CCampInputHandler.Instance.OnNextFloor -= HandleRateKey;
        }

        if (_currency != null)
        {
            _currency.OnSaveRequested -= HandleCurrencyChanged;
            _currency = null;
        }
    }
    #endregion

    /// <summary>
    /// 탭, 배너, 소환 버튼(가격, 누를 수 있는지)을 다시 그린다.
    /// </summary>
    public void Refresh()
    {
        if (!IsOpen)
        {
            return;
        }

        // 총기 소환이 잠겼으면 동료 소환만
        bool isGunUnlocked = IsGunUnlocked();
        _tabs.gameObject.SetActive(isGunUnlocked);

        if (!isGunUnlocked)
        {
            _isGunMode = false;
        }

        _tabs.SetCurrent(_isGunMode ? GunTab : CompanionTab);
        DrawBanners();
        DrawPullButtons();
    }

    /// <summary>
    /// 동료 배너 하나로 고정하고 다시 소환을 막는다. (안내)
    /// </summary>
    /// <param name="index">배너 순서. 0은 통상</param>
    public void LockBanner(int index)
    {
        _lockedBanner = Mathf.Clamp(index, 0, _bannerTabs.Length - 1);

        if (IsOpen)
        {
            _isGunMode = false;
            _bannerIndex = _lockedBanner;
            Refresh();
        }
    }

    public void UnlockBanner()
    {
        _lockedBanner = NoBanner;
    }

    private void DrawPullButtons()
    {
        int multiNum = GetNum(true);
        _guaranteeLabel.text = string.Format(GuaranteeFormat, multiNum);
        _singleButton.Draw(string.Format(PullFormat, SingleNum), GetCost(false), CanPay(false));
        _multiButton.Draw(string.Format(PullFormat, multiNum), GetCost(true), CanPay(true));
        LinkButtons();
    }

    // 방향 입력으로 배너 목록과 소환 버튼을 오가게 잇는다. 누를 수 없는 버튼은 건너뛴다
    private void LinkButtons()
    {
        Button single = CanPay(false) ? _singleButton.Button : null;
        Button multi = CanPay(true) ? _multiButton.Button : null;
        Button list = _bannerTabs[_bannerIndex].Button;

        for (int i = 0; i < _bannerTabs.Length; i++)
        {
            Button up = i > 0 ? _bannerTabs[i - 1].Button : _backButton;
            Button down = i < _bannerTabs.Length - 1 ? _bannerTabs[i + 1].Button : null;
            _bannerTabs[i].Button.navigation = CUINavigation.Make(up, down, null, single);
        }

        _singleButton.Button.navigation = CUINavigation.Make(_rateButton, null, list, multi);
        _multiButton.Button.navigation = CUINavigation.Make(_rateButton, null, _singleButton.Button, null);
        _backButton.navigation = CUINavigation.Make(null, _bannerTabs[0].Button, null, _rateButton);
        _rateButton.navigation = CUINavigation.Make(null, single != null ? single : list, _backButton, null);
    }

    private void HandleCurrencyChanged()
    {
        if (IsOpen)
        {
            DrawPullButtons();
        }
    }

    // 버튼을 눌렀을 때
    private void OnClickBack()
    {
        Close();
    }

    #region 동료, 총기 탭
    // 탭을 눌렀을 때
    private void HandleTabSelected(int index)
    {
        ShowMode(index == GunTab);
    }

    // Auto 입력: 동료와 총기 전환
    private void HandleTabKey()
    {
        if (IsTop && IsGunUnlocked())
        {
            ShowMode(!_isGunMode);
        }
    }

    private void ShowMode(bool isGunMode)
    {
        _isGunMode = isGunMode;
        _bannerIndex = 0;
        Refresh();
        SelectNow(GetFirstSelected());
    }

    // 해금 id가 비었거나 매니저가 없으면 열린 것으로 봄
    private bool IsGunUnlocked()
    {
        if (string.IsNullOrEmpty(_gunUnlockFeatureId) || CStageProgressManager.Instance == null)
        {
            return true;
        }

        return CStageProgressManager.Instance.IsFeatureUnlocked(_gunUnlockFeatureId);
    }
    #endregion

    #region 배너 목록
    // 배너 줄을 누르거나 방향 입력으로 커서가 왔을 때
    private void HandleBannerChosen(CGachaBannerTab tab)
    {
        for (int i = 0; i < _bannerTabs.Length; i++)
        {
            if (_bannerTabs[i] == tab)
            {
                _bannerIndex = i;
            }
        }

        DrawBanners();
        LinkButtons();
    }

    // 배너 목록과 가운데 배너 그림
    private void DrawBanners()
    {
        BannerLook[] looks = Looks;

        for (int i = 0; i < _bannerTabs.Length; i++)
        {
            string bannerName = string.Format(BannerFormat, looks[i].name);
            _bannerTabs[i].Draw(looks[i].caption, bannerName, looks[i].captionColor, looks[i].thumb);
            _bannerTabs[i].SetSelected(i == _bannerIndex);
        }

        _bannerImage.sprite = CurrentLook.banner;
    }
    #endregion

    #region 확률 정보
    // 버튼을 눌렀을 때
    private void OnClickRate()
    {
        OpenRatePopup();
    }

    // NextFloor 입력: 확률 정보 열기 (열린 창은 스스로 같은 입력으로 닫힘)
    private void HandleRateKey()
    {
        if (IsTop)
        {
            OpenRatePopup();
        }
    }

    private void OpenRatePopup()
    {
        string bannerName = string.Format(BannerFormat, CurrentLook.name);
        _ratePopup.Open(bannerName, _bannerIndex == 0, GetBannerProb(), GetNum(true));
    }
    #endregion

    #region 소환
    private void OnClickSingle()
    {
        RequestSummon(false);
    }

    private void OnClickMulti()
    {
        RequestSummon(true);
    }

    // 확인 창을 거쳐 소환한다
    private void RequestSummon(bool isMulti)
    {
        if (!IsOpen || !CanPay(isMulti))
        {
            return;
        }

        _lastIsMulti = isMulti;

        int cost = GetCost(isMulti);
        int core = GetCore();
        string title = string.Format(ConfirmTitleFormat, CurrentLook.name, GetNum(isMulti));

        _confirmDialog.SetTitle(title)
            .SetDetail(string.Format(NowCoreFormat, core), string.Format(AfterCoreFormat, core - cost))
            .Open(string.Empty, ConfirmText, CancelText, Summon, null);
    }

    // 매니저에 소환을 맡긴다. 결과는 알림으로 받는다.
    private void Summon()
    {
        if (!IsOpen || _gacha == null)
        {
            return;
        }

        _results.Clear();

        // 한 회 가격, 횟수, 고른 배너의 확률 데이터
        int cost = GetCost(false);
        int num = GetNum(_lastIsMulti);
        Probability prob = GetBannerProb();

        if (_isGunMode)
        {
            _gacha.WeaponGacha(cost, num, prob);
        }
        else
        {
            _gacha.CompanionGacha(cost, num, prob);
        }

        // 소환하지 못해도 매니저 알림이 없어 여기서 한 번 더 그린다
        Refresh();
    }

    private void Retry()
    {
        RequestSummon(_lastIsMulti);
    }

    private void HandleCompanionResult(CCompanionData data, CompanionAddResult result, Grade grade, float pieces)
    {
        CGachaResult item = new CGachaResult();
        item.portrait = data.icon;
        // 큰 그림 칸은 전신 그림 크기에 맞춰져 있다
        item.illust = CFormationReader.GetFullPicture(data);
        item.displayName = data.displayName;
        item.grade = grade;
        item.isNew = result == CompanionAddResult.New;
        item.pieces = (int)pieces;
        _results.Add(item);
    }

    private void HandleWeaponResult(CEquipmentData data, EquipmentAddResult result, Grade grade, float pieces)
    {
        CGachaResult item = new CGachaResult();
        item.portrait = _art.GetGunPicture(data.gunType, data.grade, data.isTutorial);
        item.isGun = true;
        item.displayName = data.displayName;
        item.grade = grade;
        item.isNew = result == EquipmentAddResult.New;
        item.pieces = (int)pieces;
        _results.Add(item);
    }

    // 소환 한 번이 끝남 → 결과 창
    private void HandleGachaFinished()
    {
        Refresh();

        string retryText = string.Format(RetryFormat, GetNum(_lastIsMulti));
        bool canRetry = CanPay(_lastIsMulti) && _lockedBanner == NoBanner;
        _resultPanel.Open(_results, retryText, GetCost(_lastIsMulti), canRetry, Retry);
    }
    #endregion

    #region 매니저 값 읽기
    private int GetCore()
    {
        return CCurrencyManager.Instance != null ? CCurrencyManager.Instance.GetCore() : 0;
    }

    // 버튼 한 번에 몇 회 소환하는지
    private int GetNum(bool isMulti)
    {
        if (!isMulti || _gacha == null)
        {
            return SingleNum;
        }

        return _isGunMode ? _gacha.GetWeaponMultiNum() : _gacha.GetCompanionMultiNum();
    }

    private int GetCost(bool isMulti)
    {
        if (_gacha == null)
        {
            return 0;
        }

        int num = GetNum(isMulti);
        return _isGunMode ? _gacha.GetWeaponCost(num) : _gacha.GetCompanionCost(num);
    }

    private bool CanPay(bool isMulti)
    {
        return _gacha != null && GetCore() >= GetCost(isMulti);
    }

    // 고른 배너의 확률 데이터 (상시는 매니저 목록, 한정은 그 직군, 총종만 고른 목록)
    private Probability GetBannerProb()
    {
        if (_gacha == null)
        {
            return null;
        }

        if (_bannerIndex == 0)
        {
            return _isGunMode ? _gacha.EqProb : _gacha.CProb;
        }

        BannerLook look = CurrentLook;
        return _isGunMode ? _gacha.CreateWeaponProb(look.gunType) : _gacha.CreateCompanionProb(look.companionType);
    }
    #endregion
}
