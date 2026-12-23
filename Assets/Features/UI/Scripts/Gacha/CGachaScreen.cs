using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[화면 구성]
  위  : 헤더 "소환 / 동료 소환", 동료 ⇄ 총기 버튼(Auto 입력), 확률 정보 버튼(Speed 입력)
  왼쪽: 배너 목록 (상시 + 한정 4종. 고르면 가운데 배너와 안내 문구, 소환 대상, 확률 정보가 바뀜)
  가운데: 배너 (배너별 그림, 그림이 없으면 소환 이름 글자)
  아래: [보유 코어 · 안내 문구] [1회 소환] [여러 회 소환] (가격 표시, 코어가 모자라면 누를 수 없고 모자란 개수를 붙임)
- 동료 ⇄ 총기 버튼과 입력은 강화·편성 공통 화면(CCampManageScreen)과 같다.
- 단축키는 이 화면이 맨 위 창일 때만 처리한다. 소환 버튼에는 실수를 막으려고 단축키를 두지 않는다.
- 총기 소환은 해금 id(_gunUnlockFeatureId)가 열려야 보인다. 잠긴 동안은 동료 소환만 있고 전환 버튼을 숨긴다.
  해금 정보는 스테이지 진행 매니저(CStageProgressManager)에서 읽는다. 매니저가 없는 씬에서는 열린 것으로 본다.

[소환 흐름]
UI는 소환 버튼과 결과 표시만 맡는다. 재화 차감·확률·지급·조각 변환·저장은 모두 가챠 매니저가 한다.
  1) 소환 버튼 → 확인 창 (사용할 코어, 남는 코어)
  2) 확인 → 매니저의 소환 함수
  3) 매니저가 한 장마다 결과 알림(OnCompanionResult / OnWeaponResult)을 보냄 → 결과 목록에 쌓음
  4) 매니저가 소환 끝 알림(OnCompanionGacha / OnWeaponGacha)을 보냄 → 결과 창을 열고 코어 표시를 다시 그림
- 결과 창의 [다시 소환]도 같은 흐름으로 확인 창을 거친다.

[한정 배너]
- 한정 배너는 그 직군·총종만 나온다. 배너마다 대상(BannerLook의 companionType·gunType)을 인스펙터에서 정한다.
- 확률 데이터는 매니저가 상시 목록에서 대상만 골라 만든다. (CreateCompanionProb / CreateWeaponProb)
  소환과 확률 정보 창이 같은 데이터를 쓰므로 보여 주는 확률과 실제 확률이 같다. 확정 SR도 그 대상 안에서 나온다.
- 가격과 횟수는 상시 소환과 같다.

[가챠 매니저]
- 가챠 매니저는 싱글톤이 없어 화면이 열릴 때 씬에서 한 번 찾는다.
- 매니저는 코어가 모자라 소환하지 못해도 알리지 않는다. 그래서 소환 버튼을 미리 막는다. (매니저 가격 조회 + 보유 코어 비교)
[코어 표시]
화면이 열려 있는 동안 재화가 바뀌면(CCurrencyManager.OnSaveRequested) 코어와 소환 버튼만 다시 그린다.
*/
#endregion
/// <summary>
/// 캠프 소환 구역에서 여는 가챠 화면. 동료/총기 소환 버튼과 결과 창, 확률 정보 창을 묶는다.
/// 사용 방법
///  - UIGacha 프리팹에 있다. 캠프 구역 줄(CCampSlot)의 _screen에 연결하면 그 구역을 열 때 열린다.
///  - 씬에 가챠 매니저(GachaManager 프리팹)가 있어야 소환할 수 있다.
/// </summary>
public class CGachaScreen : CCampScreen
{
    #region 상수
    private const string TitleText = "소환";
    private const string CompanionModeText = "동료 소환";
    private const string GunModeText = "총기 소환";
    private const string ModeButtonFormat = "{0}  ↔";
    private const string RateButtonText = "확률 정보";
    private const string CoreFormat = "복제 코어  ◆ {0:N0}";
    private const string BannerFormat = "{0} · 상시";
    private const string PullFormat = "{0}회 소환";
    private const string RetryFormat = "다시 {0}회";
    private const string CostFormat = "◆ {0:N0}";
    private const string ResultTitleText = "소환 결과";
    private const string ConfirmTitleFormat = "{0} {1}회 소환";             // 예) 동료 10회 소환
    private const string CompanionKindText = "동료";
    private const string GunKindText = "총기";
    private const string ConfirmFormat = "복제 코어 <hl>{0:N0}개</hl>를 사용해 소환할까요?";
    private const string CoreDetailName = "복제 코어";
    private const string CoreCountFormat = "{0:N0}개";
    private const string ConfirmText = "소환";
    private const string CancelText = "취소";
    // 코어가 모자랄 때 가격 옆에 붙임 (예: ◆ 1,000  |  250개 부족)
    private const string ShortFormat = "{0}  <color=#4F6577>|</color>  <color=#FF9A8B>{1:N0}개 부족</color>";
    private const string HeldCoreFormat = "{0:N0}";
    // 아래 안내 칸. 여러 회 소환의 SR 1개 확정은 매니저 안에 고정된 규칙이라 문구를 상수로 두고, 횟수만 매니저에서 읽는다.
    private const string CompanionNoticeCaption = "상시 소환 · 전 직군";
    private const string GunNoticeCaption = "상시 소환 · 전 총기 유형";
    private const string CompanionNoticeFormat = "{0}회 소환 시 SR 1명 확정";
    private const string GunNoticeFormat = "{0}회 소환 시 SR 1개 확정";
    private const string ZoneText = "소환";

    // 왼쪽 배너 목록 이름 (소환 대상은 BannerLook에서 정함)
    private readonly string[] _companionBannerNames = { "통상 소환", "딜러 소환", "힐러 소환", "에스퍼 소환", "오퍼레이터 소환" };
    private readonly string[] _gunBannerNames = { "통상 소환", "권총 소환", "돌격소총 소환", "산탄총 소환", "저격총 소환" };
    private const string RegularCaption = "상시";
    private const string CompanionLimitedCaption = "직군 한정";
    private const string GunLimitedCaption = "총기 한정";
    private const string LimitedCompanionNoticeCaption = "직군 한정 소환 · {0}";
    private const string LimitedGunNoticeCaption = "총기 한정 소환 · {0}";
    private const string BannerNameSuffix = " 소환";

    private const int SingleNum = 1;
    #endregion

    #region 인스펙터
    [System.Serializable]
    private class BannerLook
    {
        public Sprite banner;           // 가운데 큰 배너 그림
        public Sprite thumb;            // 왼쪽 목록 그림
        public Color captionColor = Color.white;
        public Color background = Color.white;
        public CompanionType companionType;     // 동료 한정 배너의 직군 (상시 칸은 쓰지 않음)
        public GunType gunType;                 // 총기 한정 배너의 총종 (상시 칸은 쓰지 않음)
    }

    [Header("위")]
    [SerializeField] private TMP_Text _zoneLabel;           // 헤더 왼쪽 "소환" (없어도 됨)
    [SerializeField] private TMP_Text _titleLabel;
    [Tooltip("동료 ⇄ 총기 버튼")]
    [SerializeField] private Button _modeButton;
    [SerializeField] private TMP_Text _modeLabel;
    [SerializeField] private Button _rateButton;
    [SerializeField] private TMP_Text _rateLabel;
    [SerializeField] private TMP_Text _coreLabel;
    [Tooltip("총기 소환을 여는 해금 id (스테이지 데이터의 UnlockFeatureId). 비우면 처음부터 열림")]
    [SerializeField] private string _gunUnlockFeatureId;

    [Header("가운데 배너")]
    [SerializeField] private Image _bannerImage;
    [SerializeField] private TMP_Text _bannerLabel;
    [Tooltip("모드별 배너 그림 (비어도 됨)")]
    [SerializeField] private Sprite _companionBanner;
    [SerializeField] private Sprite _gunBanner;

    [Header("왼쪽 배너 목록 (없어도 됨, 순서: 상시, 한정 4종)")]
    [SerializeField] private CGachaBannerTab[] _bannerTabs;
    [SerializeField] private BannerLook[] _companionLooks;
    [SerializeField] private BannerLook[] _gunLooks;

    [Header("아래 소환 버튼")]
    [SerializeField] private Button _singleButton;
    [SerializeField] private TMP_Text _singleLabel;
    [SerializeField] private TMP_Text _singleCostLabel;
    [SerializeField] private Button _multiButton;
    [SerializeField] private TMP_Text _multiLabel;
    [SerializeField] private TMP_Text _multiCostLabel;

    [Header("아래 안내 칸 (없어도 됨)")]
    [SerializeField] private TMP_Text _heldCoreLabel;       // 보유 복제 코어 수
    [SerializeField] private TMP_Text _noticeCaptionLabel;  // 상시 소환 · 전 직군
    [SerializeField] private TMP_Text _noticeLabel;         // 10회 소환 시 SR 1명 확정

    [Header("창")]
    [SerializeField] private CConfirmDialog _confirmDialog;
    [SerializeField] private CGachaResultPanel _resultPanel;
    [SerializeField] private CGachaRatePopup _ratePopup;
    [SerializeField] private RectTransform _focusFrame;
    [SerializeField] private float _focusPadding = 10.0f;
    [SerializeField] private Sprite[] _gunIcons;   // 개별 이미지가 없을 때 표시할 GunType 순서의 아이콘
    [SerializeField] private Sprite[] _gunArts;    // 결과 화면의 총 렌더 그림 (GunType 순서, 없어도 됨)
    #endregion

    #region 내부 변수
    private CGachaManager _gacha;
    private bool _isGunMode;
    private bool _lastIsMulti;          // 마지막으로 소환한 버튼 (다시 소환용)
    private int _bannerIndex;           // 왼쪽 목록에서 고른 배너
    private readonly List<CGachaResult> _results = new List<CGachaResult>();
    private CCurrencyManager _currency;  // 열려 있는 동안 구독한 재화 매니저
    #endregion

    #region 프로퍼티
    // 이 화면이 맨 위 창인지 (위에 다른 창이 있으면 단축키 무시)
    private bool IsTop => CBackKeyStack.IsTop(this);
    private string ModeName => _isGunMode ? GunModeText : CompanionModeText;
    #endregion

    #region 이벤트 함수
    protected override void Awake()
    {
        base.Awake();

        #region NullCheck
        if (_titleLabel == null || _modeButton == null || _modeLabel == null || _rateButton == null || _rateLabel == null
            || _coreLabel == null || _bannerImage == null || _bannerLabel == null
            || _singleButton == null || _singleLabel == null || _singleCostLabel == null
            || _multiButton == null || _multiLabel == null || _multiCostLabel == null
            || _confirmDialog == null || _resultPanel == null || _ratePopup == null)
        {
            Debug.LogError("[GachaScreen] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        _modeButton.onClick.AddListener(OnClickMode);
        _rateButton.onClick.AddListener(OnClickRate);
        _singleButton.onClick.AddListener(OnClickSingle);
        _multiButton.onClick.AddListener(OnClickMulti);

        if (_bannerTabs != null)
        {
            for (int i = 0; i < _bannerTabs.Length; i++)
            {
                int index = i;
                _bannerTabs[i].Button.onClick.AddListener(() => SelectBanner(index));
            }
        }

        // 바뀌지 않는 글자 (헤더가 있으면 제목은 모드 이름)
        _titleLabel.text = TitleText;
        _rateLabel.text = RateButtonText;
        if (_zoneLabel != null)
        {
            _zoneLabel.text = ZoneText;
        }
    }

    // 소환 화면과 하위 창의 버튼이 포커스 테두리 하나를 공유한다.
    private void LateUpdate()
    {
        if (!IsOpen)
        {
            return;
        }

        GameObject current = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;

        // 방향키로 배너 목록을 지나가면 그 배너를 보여 준다
        if (_bannerTabs != null && current != null)
        {
            for (int i = 0; i < _bannerTabs.Length; i++)
            {
                if (_bannerTabs[i].Button.gameObject == current && i != _bannerIndex)
                {
                    SelectBanner(i);
                    break;
                }
            }
        }

        if (_focusFrame == null)
        {
            return;
        }

        if (current == null || !current.transform.IsChildOf(transform)
            || !current.TryGetComponent(out Button button) || !button.IsInteractable())
        {
            CFocusFrame.SetVisible(_focusFrame, false);
            return;
        }

        if (_focusFrame.parent != current.transform)
        {
            CFocusFrame.Attach(_focusFrame, current.transform, _focusPadding);
        }

        CFocusFrame.SetVisible(_focusFrame, true);
    }
    #endregion

    #region 열기·닫기
    protected override void OnOpened()
    {
        _isGunMode = false;
        _bannerIndex = 0;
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
            CCampInputHandler.Instance.OnAuto += HandleModeKey;
            CCampInputHandler.Instance.OnSpeed += HandleRateKey;
        }

        _currency = CCurrencyManager.Instance;

        if (_currency != null)
        {
            _currency.OnSaveRequested += HandleCurrencyChanged;
        }

        Refresh();
    }

    protected override GameObject GetFirstSelected()
    {
        return _singleButton.gameObject;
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
            CCampInputHandler.Instance.OnAuto -= HandleModeKey;
            CCampInputHandler.Instance.OnSpeed -= HandleRateKey;
        }

        if (_currency != null)
        {
            _currency.OnSaveRequested -= HandleCurrencyChanged;
            _currency = null;
        }
    }
    #endregion

    /// <summary>
    /// 모드 글자, 배너, 코어, 소환 버튼(가격, 누를 수 있는지)을 다시 그린다.
    /// </summary>
    public void Refresh()
    {
        if (!IsOpen)
        {
            return;
        }

        // 총기 소환이 잠겼으면 동료 소환만
        bool isGunUnlocked = IsGunUnlocked();
        _modeButton.gameObject.SetActive(isGunUnlocked);

        if (!isGunUnlocked)
        {
            _isGunMode = false;
        }

        // 헤더가 있으면 "소환 / 동료 소환"처럼 제목에 지금 모드, 전환 버튼에 바꿀 모드를 쓴다
        if (_zoneLabel != null)
        {
            _titleLabel.text = ModeName;
            _modeLabel.text = string.Format(ModeButtonFormat, _isGunMode ? CompanionModeText : GunModeText);
        }
        else
        {
            _modeLabel.text = string.Format(ModeButtonFormat, ModeName);
        }

        _bannerLabel.text = string.Format(BannerFormat, ModeName);
        _bannerImage.sprite = _isGunMode ? _gunBanner : _companionBanner;
        DrawBanners();
        DrawCore();
    }

    // 보유 코어, 소환 버튼(가격, 누를 수 있는지), 아래 안내 칸
    private void DrawCore()
    {
        int core = GetCore();
        _coreLabel.text = string.Format(CoreFormat, core);

        _singleLabel.text = string.Format(PullFormat, SingleNum);
        _multiLabel.text = string.Format(PullFormat, GetNum(true));
        _singleCostLabel.text = GetCostText(false, core);
        _multiCostLabel.text = GetCostText(true, core);

        _singleButton.interactable = CanPay(false);
        _multiButton.interactable = CanPay(true);

        RefreshNotice(core);
    }

    private void HandleCurrencyChanged()
    {
        if (IsOpen)
        {
            DrawCore();
        }
    }

    // 가격 글자. 매니저가 있는데 코어가 모자라면 모자란 개수를 붙인다.
    private string GetCostText(bool isMulti, int core)
    {
        int cost = GetCost(isMulti);
        string costText = string.Format(CostFormat, cost);

        if (_gacha == null || core >= cost)
        {
            return costText;
        }

        return string.Format(ShortFormat, costText, cost - core);
    }

    // 아래 안내 칸 (보유 코어, 모드별 안내 문구)
    private void RefreshNotice(int core)
    {
        if (_heldCoreLabel != null)
        {
            _heldCoreLabel.text = string.Format(HeldCoreFormat, core);
        }

        if (_noticeCaptionLabel != null)
        {
            _noticeCaptionLabel.text = _isGunMode ? GunNoticeCaption : CompanionNoticeCaption;
            if (HasBannerList && _bannerIndex > 0)
            {
                string[] names = _isGunMode ? _gunBannerNames : _companionBannerNames;
                _noticeCaptionLabel.text = string.Format(_isGunMode ? LimitedGunNoticeCaption : LimitedCompanionNoticeCaption,
                    names[_bannerIndex].Replace(BannerNameSuffix, string.Empty));
            }
        }

        if (_noticeLabel != null)
        {
            _noticeLabel.text = string.Format(_isGunMode ? GunNoticeFormat : CompanionNoticeFormat, GetNum(true));
        }
    }

    #region 동료 ⇄ 총기 · 확률 정보
    // 버튼을 눌렀을 때
    private void OnClickMode()
    {
        ToggleMode();
    }

    public void ToggleMode()
    {
        if (!IsOpen || !IsGunUnlocked())
        {
            return;
        }

        _isGunMode = !_isGunMode;
        _bannerIndex = 0;
        Refresh();
    }

    private bool HasBannerList => _bannerTabs != null && _bannerTabs.Length > 0;

    // 왼쪽 배너 목록에서 배너를 고른다
    private void SelectBanner(int index)
    {
        if (!IsOpen || !HasBannerList || index < 0 || index >= _bannerTabs.Length)
        {
            return;
        }

        _bannerIndex = index;
        DrawBanners();
        RefreshNotice(GetCore());
    }

    // 배너 목록과 가운데 배너 그림
    private void DrawBanners()
    {
        if (!HasBannerList)
        {
            return;
        }

        string[] names = _isGunMode ? _gunBannerNames : _companionBannerNames;
        BannerLook[] looks = _isGunMode ? _gunLooks : _companionLooks;
        string limited = _isGunMode ? GunLimitedCaption : CompanionLimitedCaption;

        for (int i = 0; i < _bannerTabs.Length; i++)
        {
            bool hasData = i < names.Length;
            _bannerTabs[i].gameObject.SetActive(hasData);
            if (!hasData)
            {
                continue;
            }

            BannerLook look = looks != null && i < looks.Length ? looks[i] : null;
            _bannerTabs[i].Draw(i == 0 ? RegularCaption : limited, names[i],
                look != null ? look.captionColor : Color.white,
                look != null ? look.background : Color.white,
                look != null ? look.thumb : null);
            _bannerTabs[i].SetSelected(i == _bannerIndex);
        }

        BannerLook current = looks != null && _bannerIndex < looks.Length ? looks[_bannerIndex] : null;
        if (current != null && current.banner != null)
        {
            // 배너 그림에 제목이 들어 있어 글자는 숨긴다
            _bannerImage.sprite = current.banner;
            _bannerLabel.gameObject.SetActive(false);
        }
        else
        {
            _bannerLabel.gameObject.SetActive(true);
        }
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

    // 버튼을 눌렀을 때
    private void OnClickRate()
    {
        OpenRatePopup();
    }

    public void OpenRatePopup()
    {
        if (!IsOpen)
        {
            return;
        }

        Probability probability = null;

        if (_gacha != null)
        {
            probability = GetBannerProb();
        }

        _ratePopup.Open(_isGunMode, probability, GetNum(true));
    }

    // 동료 뽑기와 총기 뽑기 전환
    private void HandleModeKey()
    {
        if (IsTop)
        {
            ToggleMode();
        }
    }

    // 확률 정보 열기 (열린 창은 스스로 같은 입력으로 닫힘)
    private void HandleRateKey()
    {
        if (IsTop)
        {
            OpenRatePopup();
        }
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
        string message = string.Format(ConfirmFormat, cost);
        string title = string.Format(ConfirmTitleFormat, _isGunMode ? GunKindText : CompanionKindText, GetNum(isMulti));

        // 상세 줄: 보유 복제 코어 현재 → 소환 후
        _confirmDialog.SetStyle(title, EConfirmTone.Info)
            .SetDetail(CoreDetailName, string.Format(CoreCountFormat, core), string.Format(CoreCountFormat, core - cost))
            .Open(message, ConfirmText, CancelText, Summon, null);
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
        item.illust = data.illust;
        item.displayName = data.displayName;
        item.grade = grade;
        item.isNew = result == CompanionAddResult.New;
        item.pieces = (int)pieces;
        _results.Add(item);
    }

    private void HandleWeaponResult(CEquipmentData data, EquipmentAddResult result, Grade grade, float pieces)
    {
        CGachaResult item = new CGachaResult();
        item.portrait = data.icon;
        int index = (int)data.gunType;

        // 큰 그림은 총 종류별 렌더 그림을 쓴다. 작은 그림은 총기 데이터의 icon이 비어 있으면 같은 렌더 그림을 쓴다.
        if (_gunArts != null && index >= 0 && index < _gunArts.Length)
        {
            item.illust = _gunArts[index];
            if (item.portrait == null)
            {
                item.portrait = _gunArts[index];
            }
        }

        if (item.portrait == null && _gunIcons != null && index >= 0 && index < _gunIcons.Length)
        {
            item.portrait = _gunIcons[index];
        }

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
        string retryCost = string.Format(CostFormat, GetCost(_lastIsMulti));
        _resultPanel.Open(_results, ResultTitleText, retryText, retryCost, CanPay(_lastIsMulti), Retry);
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

    // 고른 배너의 확률 데이터 (상시는 매니저 목록, 한정은 그 직군·총종만 고른 목록)
    private Probability GetBannerProb()
    {
        if (_gacha == null)
        {
            return null;
        }

        BannerLook[] looks = _isGunMode ? _gunLooks : _companionLooks;
        bool isLimited = HasBannerList && _bannerIndex > 0 && looks != null && _bannerIndex < looks.Length;

        if (!isLimited)
        {
            return _isGunMode ? _gacha.EqProb : _gacha.CProb;
        }

        BannerLook look = looks[_bannerIndex];
        return _isGunMode ? _gacha.CreateWeaponProb(look.gunType) : _gacha.CreateCompanionProb(look.companionType);
    }
    #endregion
}
