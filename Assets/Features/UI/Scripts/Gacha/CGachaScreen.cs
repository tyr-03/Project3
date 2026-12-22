using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

#region 상세 설명
/*
[화면 구성]
  위  : 제목, 동료 ⇄ 총기 버튼(Auto 입력), 확률 정보 버튼(Speed 입력), 보유 복제 코어
  가운데: 배너 (모드별 그림, 소환 이름)
  아래: [1회 소환] [여러 회 소환] (가격 표시, 코어가 모자라면 누를 수 없음)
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

[가챠 매니저 찾기]
TODO: [가챠 매니저] 다른 매니저처럼 Instance(싱글톤)가 있으면 찾지 않고 그걸 쓴다.

TODO: [가챠 매니저] 소환 성공/실패 알림 요청
      지금은 코어가 모자라 실패해도 알림이 없다. 그래서 버튼을 미리 막는다. (매니저 가격 조회 + 보유 코어 비교)
TODO: [재화 매니저] 재화가 바뀔 때 알림이 없어 화면을 열 때와 소환이 끝났을 때만 코어를 다시 읽는다.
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
    private const string ConfirmFormat = "복제 코어 {0:N0}개를 사용해\n{1} {2}회를 진행합니다.\n(남는 복제 코어 {3:N0})";
    private const string ConfirmText = "소환";
    private const string CancelText = "취소";
    private const string NoManagerText = "가챠 매니저가 없습니다.";

    private const int SingleNum = 1;
    #endregion

    #region 인스펙터
    [Header("위")]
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

    [Header("아래 소환 버튼")]
    [SerializeField] private Button _singleButton;
    [SerializeField] private TMP_Text _singleLabel;
    [SerializeField] private TMP_Text _singleCostLabel;
    [SerializeField] private Button _multiButton;
    [SerializeField] private TMP_Text _multiLabel;
    [SerializeField] private TMP_Text _multiCostLabel;

    [Header("창")]
    [SerializeField] private CConfirmDialog _confirmDialog;
    [SerializeField] private CGachaResultPanel _resultPanel;
    [SerializeField] private CGachaRatePopup _ratePopup;
    [SerializeField] private RectTransform _focusFrame;
    [SerializeField] private Sprite[] _gunIcons;   // 개별 이미지가 없을 때 표시할 GunType 순서의 아이콘
    #endregion

    #region 내부 변수
    private CGachaManager _gacha;
    private bool _isGunMode;
    private bool _lastIsMulti;          // 마지막으로 소환한 버튼 (다시 소환용)
    private readonly List<CGachaResult> _results = new List<CGachaResult>();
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

        _modeButton.onClick.AddListener(ToggleMode);
        _rateButton.onClick.AddListener(OpenRatePopup);
        _singleButton.onClick.AddListener(RequestSingle);
        _multiButton.onClick.AddListener(RequestMulti);

        // 바뀌지 않는 글자
        _titleLabel.text = TitleText;
        _rateLabel.text = RateButtonText;
    }

    // 소환 화면과 하위 창의 버튼이 포커스 테두리 하나를 공유한다.
    private void LateUpdate()
    {
        if (!IsOpen || _focusFrame == null)
        {
            return;
        }

        GameObject current = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        if (current == null || !current.transform.IsChildOf(transform)
            || !current.TryGetComponent(out Button button) || !button.IsInteractable())
        {
            if (_focusFrame.gameObject.activeSelf)
            {
                _focusFrame.gameObject.SetActive(false);
            }
            return;
        }

        if (_focusFrame.parent != current.transform)
        {
            _focusFrame.SetParent(current.transform, false);
            _focusFrame.anchoredPosition = Vector2.zero;
        }
        if (!_focusFrame.gameObject.activeSelf)
        {
            _focusFrame.gameObject.SetActive(true);
        }
    }
    #endregion

    #region 열기·닫기
    protected override void OnOpened()
    {
        _isGunMode = false;
        _gacha = FindObjectOfType<CGachaManager>();

        if (_gacha == null)
        {
            Debug.LogWarning("[GachaScreen] " + NoManagerText, this);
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

        _modeLabel.text = string.Format(ModeButtonFormat, ModeName);
        _bannerLabel.text = string.Format(BannerFormat, ModeName);
        _bannerImage.sprite = _isGunMode ? _gunBanner : _companionBanner;

        _coreLabel.text = string.Format(CoreFormat, GetCore());

        _singleLabel.text = string.Format(PullFormat, SingleNum);
        _multiLabel.text = string.Format(PullFormat, GetNum(true));
        _singleCostLabel.text = string.Format(CostFormat, GetCost(false));
        _multiCostLabel.text = string.Format(CostFormat, GetCost(true));

        _singleButton.interactable = CanPay(false);
        _multiButton.interactable = CanPay(true);
    }

    #region 동료 ⇄ 총기 · 확률 정보
    public void ToggleMode()
    {
        if (!IsOpen || !IsGunUnlocked())
        {
            return;
        }

        _isGunMode = !_isGunMode;
        Refresh();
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

    public void OpenRatePopup()
    {
        if (!IsOpen)
        {
            return;
        }

        Probability probability = null;

        if (_gacha != null)
        {
            probability = _isGunMode ? _gacha.EqProb : _gacha.CProb;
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
    private void RequestSingle()
    {
        RequestSummon(false);
    }

    private void RequestMulti()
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
        string message = string.Format(ConfirmFormat, cost, ModeName, GetNum(isMulti), GetCore() - cost);

        _confirmDialog.Open(message, ConfirmText, CancelText, Summon, null);
    }

    // 매니저에 소환을 맡긴다. 결과는 알림으로 받는다.
    private void Summon()
    {
        if (!IsOpen || _gacha == null)
        {
            return;
        }

        _results.Clear();

        if (_isGunMode)
        {
            if (_lastIsMulti)
            {
                _gacha.WeaponGachaMultiPull();
            }
            else
            {
                _gacha.WeaponGachaSingle();
            }
        }
        else
        {
            if (_lastIsMulti)
            {
                _gacha.CompanionGachaMultiPull();
            }
            else
            {
                _gacha.CompanionGachaSingle();
            }
        }

        // 실패해도 알림이 없어 여기서 한 번 더 그린다 (TODO 참고)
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
        if (item.portrait == null && _gunIcons != null && index >= 0 && index < _gunIcons.Length)
        {
            item.portrait = _gunIcons[index];
        }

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
    #endregion
}
