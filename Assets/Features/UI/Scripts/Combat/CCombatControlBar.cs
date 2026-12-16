using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 전투 HUD 오른쪽 위 AUTO · 배속 버튼을 관리하는 스크립트
/// 사용 방법
///  - CombatHUD 프리팹의 컨트롤 바에 붙이고 버튼을 연결한다. 자동 시전(CCompanionAutoCaster)은 CCombatUIBinder가 Bind로 넘겨 준다.
///  - 버튼·키 말고 코드에서 바꿀 때는 ToggleAuto() / ToggleSpeed()를 부른다. 배속이 바뀌면 OnSpeedChanged(배속 값)로 알린다.
/// </summary>
[DefaultExecutionOrder(100)]
public class CCombatControlBar : MonoBehaviour
{
    #region 상수
    private const float NormalSpeed = 1.0f;
    private const float FastSpeed = 2.0f;

    // 배속 버튼 글자
    private const string NormalSpeedText = "x1";
    private const string FastSpeedText = "x2";
    #endregion

    #region 인스펙터
    [Header("AUTO")]
    [SerializeField] private Button _autoButton;
    [SerializeField] private GameObject _autoOnVisual;   // 켜졌을 때 보이는 채워진 배경

    [Header("배속")]
    [SerializeField] private Button _speedButton;
    [SerializeField] private TMP_Text _speedLabel;       // "x1" / "x2"
    #endregion

    #region 내부 변수
    private CCompanionAutoCaster _autoCaster;   // Binder가 넘겨 줌 (씬 참조는 Binder 한 곳에서 연결)
    private bool _isFast;      // 지금 x2 배속인지
    private bool _shownAuto;    // 화면에 AUTO 켜짐으로 그리고 있는지
    private bool _isStarted;    // Start가 불렸는지 (입력 구독 시점 판단용)
    #endregion

    #region 프로퍼티
    public bool IsFast => _isFast;
    public bool IsAuto => _shownAuto;
    #endregion

    #region 이벤트
    // 배속이 바뀌었을 때 호출 (배속 값)
    public event System.Action<float> OnSpeedChanged;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_autoButton == null || _autoOnVisual == null
            || _speedButton == null || _speedLabel == null)
        {
            Debug.LogError("[CombatControlBar] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        // 자식 버튼이라 한 번만 등록
        _autoButton.onClick.AddListener(ToggleAuto);
        _speedButton.onClick.AddListener(ToggleSpeed);
    }

    private void Start()
    {
        _isStarted = true;
        SubscribeInput();
        SubscribeAutoCaster();

        DrawAuto(_autoCaster != null && _autoCaster.IsAutoCasting);
        DrawSpeed();
    }

    private void OnEnable()
    {
        if (_isStarted)
        {
            SubscribeInput();
            SubscribeAutoCaster();
            DrawAuto(_autoCaster != null && _autoCaster.IsAutoCasting);
        }
    }

    private void OnDisable()
    {
        UnsubscribeInput();
        UnsubscribeAutoCaster();
    }
    #endregion

    /// <summary>
    /// AUTO를 켜고 끌 자동 시전을 정한다. (CCombatUIBinder가 부름)
    /// </summary>
    /// <param name="autoCaster">씬의 자동 시전</param>
    public void Bind(CCompanionAutoCaster autoCaster)
    {
        // 이전 자동 시전의 알림은 끊고, 새 자동 시전의 알림을 받는다
        UnsubscribeAutoCaster();
        _autoCaster = autoCaster;

        // Start 전이면 Start에서 구독하므로 여기서는 하지 않는다 (꺼져 있을 때도 마찬가지)
        if (_isStarted && isActiveAndEnabled)
        {
            SubscribeAutoCaster();
        }

        DrawAuto(_autoCaster != null && _autoCaster.IsAutoCasting);
    }

    /// <summary>
    /// 스킬 자동 사용 토글
    /// </summary>
    public void ToggleAuto()
    {
        // 아직 연결 전이면 무시
        if (_autoCaster == null)
        {
            return;
        }

        bool isOn = !_autoCaster.IsAutoCasting;
        _autoCaster.SetAutoCast(isOn);
        DrawAuto(isOn);
        Debug.Log("[CombatControlBar] AUTO " + (isOn ? "켜짐" : "꺼짐"));
    }

    /// <summary>
    /// 배속 변경 토글
    /// </summary>
    public void ToggleSpeed()
    {
        _isFast = !_isFast;
        DrawSpeed();

        float speed = _isFast ? FastSpeed : NormalSpeed;
        ApplySpeed(speed);
        OnSpeedChanged?.Invoke(speed);
        Debug.Log("[CombatControlBar] 배속 x" + speed);
    }

    /// <summary>
    /// 실제 게임 속도에 배속을 적용하는 자리 (담당 코드가 정해지면 채움)
    /// </summary>
    private void ApplySpeed(float speed)
    {
        // TODO: [요청 · 전투 담당 · CCombatManager.cs] 배속 적용 방법
        //       예: public void SetBattleSpeed(float speed);  → 연결: _combatManager.SetBattleSpeed(speed);
        //       또는 Time.timeScale을 쓰기로 하면 일시정지(CPauseTimeScale)와 겹치지 않는지 확인한다.
    }

    private void DrawAuto(bool isOn)
    {
        _shownAuto = isOn;
        _autoOnVisual.SetActive(isOn);
    }

    private void DrawSpeed()
    {
        _speedLabel.text = _isFast ? FastSpeedText : NormalSpeedText;
    }

    private void SubscribeInput()
    {
        var input = CCombatInputHandler.Instance;

        if (input == null)
        {
            Debug.LogWarning("[CombatControlBar] CCombatInputHandler가 씬에 없습니다. UISystems 프리팹을 확인하세요.", this);
            return;
        }

        // 중복 등록 방지
        input.OnAuto -= ToggleAuto;
        input.OnAuto += ToggleAuto;
        input.OnSpeed -= ToggleSpeed;
        input.OnSpeed += ToggleSpeed;
    }

    // 다른 곳(BeginBattle / EndBattle 등)에서 AUTO가 바뀌어도 표시가 따라가도록 구독
    private void SubscribeAutoCaster()
    {
        // 아직 연결 전이면 구독할 대상이 없음
        if (_autoCaster == null)
        {
            return;
        }

        // 중복 등록 방지
        _autoCaster.OnAutoCastChanged -= DrawAuto;
        _autoCaster.OnAutoCastChanged += DrawAuto;
    }

    private void UnsubscribeAutoCaster()
    {
        if (_autoCaster == null)
        {
            return;
        }

        _autoCaster.OnAutoCastChanged -= DrawAuto;
    }

    private void UnsubscribeInput()
    {
        var input = CCombatInputHandler.Instance;

        if (input == null)
        {
            return;
        }

        input.OnAuto -= ToggleAuto;
        input.OnSpeed -= ToggleSpeed;
    }
}
