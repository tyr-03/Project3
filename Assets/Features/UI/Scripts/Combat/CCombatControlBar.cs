using System.Threading;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Cysharp.Threading.Tasks;

#region 상세 설명
/*
[배속]
- 실제 게임 속도는 CCombatTimeScale이 바꾼다. 이 바는 버튼 표시와 저장(CCombatSettings.BattleSpeed)을 맡는다.
- 씬 전환은 로딩 동안 Time.timeScale을 0으로 두었다가 1로 되돌리므로, Start에서 로딩이 끝나기(시간이 다시 흐르기)를 기다린 뒤 저장된 배속을 적용한다.
- 버튼을 누를 수 없는 동안(안내가 감춤)은 보통 속도로 두고, 다시 보이면 고른 배속으로 되돌린다.
- 바가 없어질 때(전투를 떠날 때) 보통 속도로 되돌린다.

[AUTO]
- 스킬 쪽은 스테이지가 시작될 때마다 자동 시전을 켠다. (CCompanionAutoCaster.BeginBattle)
  그래서 사용자가 고른 값(CCombatSettings.AutoCast)이 꺼짐이면, 켜졌다는 알림을 받자마자 끈다. 고른 값은 다음 전투에도 이어진다.
- 버튼을 누를 수 없는 동안(안내가 감춤)은 AUTO를 꺼 두고, 다시 보이면 고른 값으로 되돌린다. 키 입력도 듣지 않는다.
*/
#endregion
/// <summary>
/// 전투 HUD 오른쪽 위 AUTO, 배속 버튼을 관리하는 스크립트
/// 사용 방법
///  - CombatHUD 프리팹의 컨트롤 바에 붙이고 버튼을 연결한다. 자동 시전(CCompanionAutoCaster)은 CCombatUIBinder가 Bind로 넘겨 준다.
///  - 버튼, 키 말고 코드에서 바꿀 때는 ToggleAuto() / ToggleSpeed()를 부른다.
/// </summary>
[DefaultExecutionOrder(100)]
public class CCombatControlBar : MonoBehaviour
{
    #region 상수
    private const float FastSpeed = 2.0f;

    // 배속 버튼 글자
    private const string NormalSpeedText = "x1";
    private const string FastSpeedText = "x2";
    #endregion

    #region 인스펙터
    [Header("AUTO")]
    [SerializeField] private Button _autoButton;
    [SerializeField] private CUIRowStateView _autoView;  // 켜지면 강조 색 (글자, 밑줄, 키)

    [Header("배속")]
    [SerializeField] private Button _speedButton;
    [SerializeField] private TMP_Text _speedLabel;       // "x1" / "x2"
    [SerializeField] private CUIRowStateView _speedView; // x2면 강조 색
    #endregion

    #region 내부 변수
    private CCompanionAutoCaster _autoCaster;   // Binder가 넘겨 줌 (씬 참조는 Binder 한 곳에서 연결)
    private bool _isFast;      // 지금 x2 배속인지
    private bool _shownAuto;    // 화면에 AUTO 켜짐으로 그리고 있는지
    private bool _isAutoLocked; // 버튼을 누를 수 없어 AUTO를 꺼 둔 상태인지
    private bool _isSpeedLocked; // 버튼을 누를 수 없어 보통 속도로 둔 상태인지
    #endregion

    #region 프로퍼티
    public bool IsAuto => _shownAuto;
    // 사용자가 AUTO를 켜 두었고 지금 쓸 수 있는지
    private bool WantsAuto => CCombatSettings.AutoCast && _autoButton.IsInteractable();
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_autoButton == null || _autoView == null
            || _speedButton == null || _speedLabel == null || _speedView == null)
        {
            Debug.LogError("[CombatControlBar] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        // 자식 버튼이라 한 번만 등록
        _autoButton.onClick.AddListener(OnClickAuto);
        _speedButton.onClick.AddListener(OnClickSpeed);
    }

    private void Start()
    {
        // 저장된 배속을 표시하고, 로딩이 끝나면 적용
        _isFast = CCombatSettings.BattleSpeed > CCombatTimeScale.NormalSpeed;
        DrawSpeed();
        ApplySpeedAfterLoadingAsync(this.GetCancellationTokenOnDestroy()).Forget();
    }

    private void OnEnable()
    {
        // 입력 처리기는 실행 순서가 앞서 있어 OnEnable에서 바로 구독할 수 있다
        SubscribeInput();

        // Binder가 Bind로 넘겨 준 참조를 구독하고 지금 상태를 그림
        SubscribeAutoCaster();
        DrawAuto(_autoCaster != null && _autoCaster.IsAutoCasting);
    }

    private void OnDisable()
    {
        UnsubscribeInput();
        UnsubscribeAutoCaster();
    }

    private void Update()
    {
        bool isLocked = !_autoButton.IsInteractable();

        if (_isAutoLocked != isLocked)
        {
            _isAutoLocked = isLocked;
            ApplyAuto();
        }

        bool isSpeedLocked = !_speedButton.IsInteractable();

        // 전투를 떠나는 페이드가 빨라지지 않게 씬 전환 중에는 바꾸지 않음
        if (_isSpeedLocked != isSpeedLocked && !CSceneFadeCover.IsFading)
        {
            _isSpeedLocked = isSpeedLocked;
            CCombatTimeScale.SetSpeed(GetSpeed());
        }
    }

    private void OnDestroy()
    {
        // 전투를 떠나면 캠프 등 다른 씬은 보통 속도로
        CCombatTimeScale.Clear();
    }
    #endregion

    /// <summary>
    /// AUTO를 켜고 끌 자동 시전을 정한다. (CCombatUIBinder가 이 부품의 OnEnable보다 먼저 부름)
    /// </summary>
    /// <param name="autoCaster">씬의 자동 시전</param>
    public void Bind(CCompanionAutoCaster autoCaster)
    {
        // 참조만 저장, 구독은 OnEnable에서
        _autoCaster = autoCaster;
    }

    // 버튼을 눌렀을 때
    private void OnClickAuto()
    {
        ToggleAuto();
    }

    // OnAuto 이벤트를 받았을 때
    private void HandleAuto()
    {
        ToggleAuto();
    }

    /// <summary>
    /// 스킬 자동 사용 토글
    /// </summary>
    public void ToggleAuto()
    {
        // 아직 연결 전이거나 버튼을 누를 수 없으면 무시
        if (_autoCaster == null || !_autoButton.IsInteractable())
        {
            return;
        }

        bool isOn = !_autoCaster.IsAutoCasting;
        // SetAutoCast가 바로 알림을 보내므로 먼저 저장
        CCombatSettings.AutoCast = isOn;
        CCombatSettings.Save();
        ApplyAuto();
        Debug.Log("[CombatControlBar] AUTO " + (isOn ? "켜짐" : "꺼짐"));
    }

    // 자동 시전을 사용자가 고른 값으로 맞춘다
    private void ApplyAuto()
    {
        if (_autoCaster != null)
        {
            _autoCaster.SetAutoCast(WantsAuto);
            DrawAuto(WantsAuto);
        }
    }

    // 버튼을 눌렀을 때
    private void OnClickSpeed()
    {
        ToggleSpeed();
    }

    // OnSpeed 이벤트를 받았을 때
    private void HandleSpeed()
    {
        ToggleSpeed();
    }

    /// <summary>
    /// 배속 변경 토글
    /// </summary>
    public void ToggleSpeed()
    {
        // 안내가 버튼을 감춘 동안은 키도 듣지 않음
        if (!_speedButton.IsInteractable())
        {
            return;
        }

        _isFast = !_isFast;
        DrawSpeed();

        float speed = GetSpeed();
        CCombatTimeScale.SetSpeed(speed);

        // 다음 전투도 같은 배속으로 시작하도록 저장
        CCombatSettings.BattleSpeed = speed;
        CCombatSettings.Save();

        Debug.Log("[CombatControlBar] 배속 x" + speed);
    }

    // 지금 적용할 배속. 버튼을 누를 수 없으면 보통 속도
    private float GetSpeed()
    {
        return _isFast && _speedButton.IsInteractable() ? FastSpeed : CCombatTimeScale.NormalSpeed;
    }

    // 씬 로딩 중에는 Time.timeScale이 0이다. 시간이 다시 흐르면 저장된 배속을 적용
    private async UniTask ApplySpeedAfterLoadingAsync(CancellationToken token)
    {
        while (Time.timeScale <= 0.0f && !CCombatTimeScale.IsPaused)
        {
            await UniTask.Yield(PlayerLoopTiming.Update, token);
        }

        CCombatTimeScale.SetSpeed(GetSpeed());
        Debug.Log("[CombatControlBar] 저장된 배속 적용 x" + GetSpeed());
    }

    // OnAutoCastChanged 이벤트를 받았을 때
    private void HandleAutoCastChanged(bool isOn)
    {
        // 꺼 두었는데 스테이지가 시작되며 켜진 경우. 끄면 꺼짐 알림이 다시 와서 화면도 맞춰진다
        if (isOn && !WantsAuto)
        {
            _autoCaster.SetAutoCast(false);
            return;
        }

        DrawAuto(isOn);
    }

    private void DrawAuto(bool isOn)
    {
        _shownAuto = isOn;
        _autoView.SetHighlighted(isOn);
    }

    private void DrawSpeed()
    {
        _speedLabel.text = _isFast ? FastSpeedText : NormalSpeedText;
        _speedView.SetHighlighted(_isFast);
    }

    private void SubscribeInput()
    {
        CCombatInputHandler input = CCombatInputHandler.Instance;

        if (input == null)
        {
            Debug.LogWarning("[CombatControlBar] CCombatInputHandler가 씬에 없습니다. UISystems 프리팹을 확인하세요.", this);
            return;
        }

        // 중복 등록 방지
        input.OnAuto -= HandleAuto;
        input.OnAuto += HandleAuto;
        input.OnSpeed -= HandleSpeed;
        input.OnSpeed += HandleSpeed;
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
        _autoCaster.OnAutoCastChanged -= HandleAutoCastChanged;
        _autoCaster.OnAutoCastChanged += HandleAutoCastChanged;
    }

    private void UnsubscribeAutoCaster()
    {
        if (_autoCaster == null)
        {
            return;
        }

        _autoCaster.OnAutoCastChanged -= HandleAutoCastChanged;
    }

    private void UnsubscribeInput()
    {
        CCombatInputHandler input = CCombatInputHandler.Instance;

        if (input == null)
        {
            return;
        }

        input.OnAuto -= HandleAuto;
        input.OnSpeed -= HandleSpeed;
    }
}
