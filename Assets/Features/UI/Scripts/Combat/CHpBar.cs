using UnityEngine;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[Filled 이미지로 바 만들기]
Image의 Image Type을 Filled로 두면 fillAmount(0 ~ 1)만큼만 그려진다.
체력 비율(현재 / 최대)을 fillAmount에 넣으면 그대로 체력 바가 된다.
잔상 바는 체력 바 뒤에 겹쳐 두고, 체력이 준 뒤 잠깐 기다렸다가 천천히 따라 줄어들게 해서 "얼마나 맞았는지"를 보여 준다.

[체력과 쉴드를 두 줄로 그리기]
아래 줄은 체력, 위 줄은 쉴드다. 두 줄 모두 전체 길이가 최대 체력이라서 쉴드가 체력의 어느 정도인지 바로 비교할 수 있다.
쉴드가 최대 체력보다 많으면 막대는 가득 찬 상태로 두고, 정확한 양은 숫자로 보여 준다.

- 쉴드가 0이면 쉴드 줄과 아이콘, 수치를 숨긴다.
- 쉴드는 두 곳에 있다. 플레이어 자신의 쉴드(CPlayerController)와 동료 스킬이 준 쉴드(CSkillStatusReceiver)를 더해서 보여 준다.
  동료 스킬의 쉴드는 시간이 지나면 사라지므로, 쉴드가 끝났다는 알림(CSkillSystem.OnBuffEnded)도 받아 다시 그린다.
- 체력 재생은 매 프레임 조금씩 들어온다. 회복할 때 잔상을 줄이지 않아야 맞은 직후의 잔상이 남는다.
- 잔상 바는 맞은 만큼 잠깐 남았다가 줄어든다.
- 체력 비율이 _lowRatio 이하이면 체력 바와 숫자를 위험 색으로 바꾼다. 화면 가장자리 표시(CHitVignette)도 이 기준을 쓴다.
*/
#endregion
/// <summary>
/// 전투 HUD 왼쪽 아래 플레이어 체력 바(체력, 잔상, 쉴드, 숫자).
/// 사용 방법
///  - CombatHUD 프리팹에 있다. CCombatUIBinder가 Bind(플레이어)로 넘겨 주면 체력, 쉴드 변경을 구독해 스스로 그린다.
///  - 쉴드 항목은 없어도 된다. 연결된 것만 그린다.
/// </summary>
public class CHpBar : MonoBehaviour
{
    #region 상수
    private const string ValueFormat = "{0:N0}";    // 현재 체력 (예: 1,170)
    private const string MaxFormat = "/ {0:N0}";    // 최대 체력 (예: / 1,500)
    #endregion

    #region 인스펙터
    [SerializeField] private Image _hpFill;         // Image Type: Filled
    [SerializeField] private Image _trailFill;      // 잔상, Image Type: Filled
    [SerializeField] private Image _shieldFill;     // 쉴드, Image Type: Filled (없어도 됨)
    [SerializeField] private TMP_Text _valueLabel;  // 현재 체력 "1,170"
    [SerializeField] private TMP_Text _maxLabel;    // 최대 체력 "/ 1,500"
    [Tooltip("쉴드 수치 글자 (없어도 됨)")]
    [SerializeField] private TMP_Text _shieldLabel;
    [Tooltip("쉴드 아이콘 (없어도 됨)")]
    [SerializeField] private Graphic _shieldIcon;
    [Tooltip("쉴드 바와 배경을 묶은 줄 (없어도 됨). 쉴드가 있을 때만 켠다")]
    [SerializeField] private GameObject _shieldRow;

    [Header("위험 표시 (체력이 적을 때)")]
    [SerializeField, Range(0.0f, 1.0f)] private float _lowRatio = 0.3f;
    [SerializeField] private Color _hpColor = new Color(0.420f, 0.463f, 0.259f);        // #6B7642
    [SerializeField] private Color _lowHpColor = new Color(0.910f, 0.290f, 0.204f);     // #E84A34
    [SerializeField] private Color _valueColor = new Color(0.867f, 0.835f, 0.753f);     // #DDD5C0
    [SerializeField] private Color _lowValueColor = new Color(1.0f, 0.416f, 0.322f);    // #FF6A52

    [Header("잔상")]
    [SerializeField] private float _trailDelay = 0.4f;  // 줄어들기 시작하기 전 기다리는 시간(초)
    [SerializeField] private float _trailSpeed = 0.6f;  // 초당 줄어드는 비율 (최대 체력 기준)
    #endregion

    #region 내부 변수
    private CPlayerController _player;  // Binder가 넘겨 줌 (씬 참조는 Binder 한 곳에서 연결)
    private float _hp;         // 현재 체력
    private float _maxHp;      // 최대 체력
    private float _shield;     // 현재 쉴드 (플레이어 쉴드 + 스킬 쉴드)
    private float _trailHp;    // 잔상이 가리키는 체력 (맞기 전 체력에서 _hp까지 줄어든다)
    private float _trailWait;   // 잔상이 줄기 시작할 때까지 남은 시간
    private int _shownHp = -1;      // 화면에 쓴 체력 숫자. 바뀔 때만 글자를 다시 쓴다
    private int _shownMaxHp = -1;   // 화면에 쓴 최대 체력 숫자
    private CSkillSystem _skillSystem;          // 쉴드가 끝났다는 알림을 받는 곳 (없으면 null)
    private CSkillStatusReceiver _skillStatus;  // 동료 스킬이 준 쉴드 (없으면 null)
    private bool _isStarted;    // Start가 불렸는지 (스킬 쪽 구독 시점 판단용)
    #endregion

    #region 프로퍼티
    // 이 비율 이하이면 체력이 적은 것으로 본다 (0 ~ 1)
    public float LowRatio => _lowRatio;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        // 쉴드 항목은 없어도 되므로 제외
        if (_hpFill == null || _trailFill == null || _valueLabel == null || _maxLabel == null)
        {
            Debug.LogError("[HpBar] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion
    }

    private void Start()
    {
        // 스킬 시스템 싱글톤의 Awake가 끝난 뒤 첫 구독
        _isStarted = true;
        SubscribeSkillShield();
    }

    private void OnEnable()
    {
        // Binder가 Bind로 넘겨 준 참조를 구독 (참조가 없으면 아무것도 안 함)
        Subscribe();

        if (_isStarted)
        {
            SubscribeSkillShield();
        }
    }

    private void OnDisable()
    {
        Unsubscribe();
        UnsubscribeSkillShield();
    }

    private void Update()
    {
        // 잔상이 체력보다 많지 않으면 줄일 것 없음
        if (_trailHp <= _hp)
        {
            return;
        }

        // 대기 시간이 남아 있으면 시간만 줄임
        if (_trailWait > 0.0f)
        {
            _trailWait -= Time.deltaTime;
            return;
        }

        // 대기가 끝나면 지금 체력까지 일정 속도로 줄임
        _trailHp = Mathf.MoveTowards(_trailHp, _hp, _trailSpeed * _maxHp * Time.deltaTime);
        DrawBars();
    }
    #endregion

    /// <summary>
    /// 그릴 플레이어를 정한다. (CCombatUIBinder가 이 부품의 OnEnable보다 먼저 부름)
    /// </summary>
    /// <param name="player">씬의 플레이어</param>
    public void Bind(CPlayerController player)
    {
        // 참조만 저장, 구독은 OnEnable에서
        _player = player;
    }

    // 체력, 쉴드 변경 구독 (중복 방지 -= 후 +=), 켜지는 순간 값으로 한 번 그림
    private void Subscribe()
    {
        if (_player == null)
        {
            return;
        }

        _player.OnHpChanged -= HandleHpChanged;
        _player.OnHpChanged += HandleHpChanged;
        _player.OnShieldChanged -= HandleShieldChanged;
        _player.OnShieldChanged += HandleShieldChanged;

        // 처음 켜질 때는 잔상 없이 바로 맞춤
        _hp = _player.CurrentHp;
        _maxHp = _player.MaxHp;
        _shield = GetTotalShield();
        _trailHp = _hp;
        DrawBars();
        DrawValue();
        DrawShieldValue();
    }

    private void Unsubscribe()
    {
        if (_player == null)
        {
            return;
        }

        _player.OnHpChanged -= HandleHpChanged;
        _player.OnShieldChanged -= HandleShieldChanged;
    }

    // 동료 스킬의 쉴드 구독 (중복 방지 -= 후 +=), 지금 쉴드로 한 번 그림
    private void SubscribeSkillShield()
    {
        _skillSystem = CSkillSystem.Instance;
        _skillStatus = _skillSystem != null ? _skillSystem.PlayerStatus : null;

        if (_skillStatus == null)
        {
            return;
        }

        _skillStatus.OnShieldChanged -= HandleShieldChanged;
        _skillStatus.OnShieldChanged += HandleShieldChanged;
        _skillSystem.OnBuffEnded -= HandleBuffEnded;
        _skillSystem.OnBuffEnded += HandleBuffEnded;
        RefreshShield();
    }

    private void UnsubscribeSkillShield()
    {
        if (_skillStatus != null)
        {
            _skillStatus.OnShieldChanged -= HandleShieldChanged;
        }

        if (_skillSystem != null)
        {
            _skillSystem.OnBuffEnded -= HandleBuffEnded;
        }
    }

    /// <summary>
    /// 체력이 바뀌면 호출. 줄었으면 잔상 대기를 시작하고 바와 숫자를 다시 그린다.
    /// </summary>
    private void HandleHpChanged(float current, float max)
    {
        // 줄었을 때만 잔상 대기를 시작. 회복이면 잔상이 체력보다 낮을 때만 체력까지 올림
        if (current < _hp)
        {
            _trailWait = _trailDelay;
        }
        else
        {
            _trailHp = Mathf.Max(_trailHp, current);
        }

        _hp = current;
        _maxHp = max;
        DrawBars();
        DrawValue();
    }

    // 플레이어 쉴드나 스킬 쉴드가 바뀌었을 때. 넘어온 값은 한쪽 쉴드라서 쓰지 않고 합계를 다시 구함
    private void HandleShieldChanged(float shield)
    {
        RefreshShield();
    }

    // 시간제 버프가 끝났을 때. 쉴드가 끝난 경우만 다시 그림
    private void HandleBuffEnded(SkillEffectType type)
    {
        if (type == SkillEffectType.Shield)
        {
            RefreshShield();
        }
    }

    /// <summary>
    /// 쉴드 합계를 다시 구해 바와 쉴드 수치를 그린다.
    /// </summary>
    private void RefreshShield()
    {
        _shield = GetTotalShield();
        DrawBars();
        DrawShieldValue();
    }

    // 플레이어 쉴드 + 동료 스킬 쉴드 (연결되지 않은 쪽은 0)
    private float GetTotalShield()
    {
        float playerShield = _player != null ? _player.CurrentShield : 0.0f;
        float skillShield = _skillStatus != null ? _skillStatus.Shield : 0.0f;
        return playerShield + skillShield;
    }

    /// <summary>
    /// 체력, 잔상, 쉴드 바의 길이를 맞춘다.
    /// </summary>
    private void DrawBars()
    {
        _hpFill.fillAmount = GetRatio(_hp, _maxHp);
        _trailFill.fillAmount = GetRatio(_trailHp, _maxHp);

        if (_shieldFill != null)
        {
            _shieldFill.fillAmount = GetRatio(_shield, _maxHp);
        }

        if (_shieldRow != null)
        {
            _shieldRow.SetActive(_shield > 0.0f);
        }
    }

    // 체력 숫자. 체력이 적으면 체력 바와 현재 체력 숫자를 위험 색으로
    private void DrawValue()
    {
        // 0.3 남았을 때 "0"으로 보이지 않게 올림
        int hp = Mathf.CeilToInt(_hp);
        int maxHp = Mathf.CeilToInt(_maxHp);

        // 체력 재생으로 매 프레임 불리므로 숫자가 바뀔 때만 글자를 다시 씀
        if (hp != _shownHp)
        {
            _shownHp = hp;
            _valueLabel.text = string.Format(ValueFormat, hp);
        }

        if (maxHp != _shownMaxHp)
        {
            _shownMaxHp = maxHp;
            _maxLabel.text = string.Format(MaxFormat, maxHp);
        }

        bool isLow = GetRatio(_hp, _maxHp) <= _lowRatio;
        _hpFill.color = isLow ? _lowHpColor : _hpColor;
        _valueLabel.color = isLow ? _lowValueColor : _valueColor;
    }

    // 쉴드 아이콘과 수치. 쉴드가 없으면 숨김
    private void DrawShieldValue()
    {
        bool hasShield = _shield > 0.0f;

        if (_shieldLabel != null)
        {
            _shieldLabel.gameObject.SetActive(hasShield);
            _shieldLabel.text = string.Format(ValueFormat, Mathf.CeilToInt(_shield));
        }

        if (_shieldIcon != null)
        {
            _shieldIcon.gameObject.SetActive(hasShield);
        }
    }

    /// <summary>
    /// value / max 비율 (0 ~ 1). max가 0이면 0
    /// </summary>
    private float GetRatio(float value, float max)
    {
        return max > 0.0f ? Mathf.Clamp01(value / max) : 0.0f;
    }
}
