using TMPro;
using UnityEngine;
using UnityEngine.UI;

#region 상세 설명
/*
[Filled 이미지로 바 만들기]
Image의 Image Type을 Filled로 두면 fillAmount(0 ~ 1)만큼만 그려진다.
체력 비율(현재 / 최대)을 fillAmount에 넣으면 그대로 체력 바가 된다.
잔상 바는 체력 바 뒤에 겹쳐 두고, 체력이 준 뒤 잠깐 기다렸다가 천천히 따라 줄어들게 해서 "얼마나 맞았는지"를 보여 준다.

- 쉴드가 있으면 쉴드 바를 체력 바 위에 겹쳐 보여 준다.
*/
#endregion
/// <summary>
/// 전투 HUD 왼쪽 아래 플레이어 체력 바(체력, 잔상, 쉴드, 숫자).
/// 사용 방법
///  - CombatHUD 프리팹에 있다. CCombatUIBinder가 Bind(플레이어)로 넘겨 주면 체력·쉴드 변경을 구독해 스스로 그린다.
///  - 쉴드 바는 현재 구현되어 있지 않기 때문에 현재 코드에서 필수가 아님
/// </summary>
public class CHpBar : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private Image _hpFill;         // Image Type: Filled
    [SerializeField] private Image _trailFill;      // 잔상, Image Type: Filled
    [SerializeField] private Image _shieldFill;     // 임시 항목
    [SerializeField] private TMP_Text _valueLabel;  // 예시: "70 / 100"

    [Header("잔상")]
    [SerializeField] private float _trailDelay = 0.4f;  // 줄어들기 시작하기 전 기다리는 시간(초)
    [SerializeField] private float _trailSpeed = 0.6f;  // 초당 줄어드는 비율
    #endregion

    #region 내부 변수
    private CPlayerController _player;  // Binder가 넘겨 줌 (씬 참조는 Binder 한 곳에서 연결)
    private float _maxHp;      // 쉴드 비율 계산에 쓰는 최대 체력
    private float _trailWait;   // 잔상이 줄기 시작할 때까지 남은 시간
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        // _shieldFill은 구현 시 추가
        if (_hpFill == null || _trailFill == null || _valueLabel == null)
        {
            Debug.LogError("[HpBar] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion
    }

    private void OnEnable()
    {
        // Binder가 Bind로 넘겨 준 참조를 구독 (참조가 없으면 아무것도 안 함)
        Subscribe();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }

    private void Update()
    {
        // 잔상이 체력 바보다 길지 않으면 줄일 것 없음
        if (_trailFill.fillAmount <= _hpFill.fillAmount)
        {
            return;
        }

        // 대기 시간이 남아 있으면 시간만 줄임
        if (_trailWait > 0.0f)
        {
            _trailWait -= Time.deltaTime;
            return;
        }

        // 대기가 끝나면 체력 바 길이까지 일정 속도로 줄임
        _trailFill.fillAmount = Mathf.MoveTowards(_trailFill.fillAmount, _hpFill.fillAmount, _trailSpeed * Time.deltaTime);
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

    // 체력·쉴드 변경 구독 (중복 방지 -= 후 +=), 켜지는 순간 값으로 한 번 그림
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

        _maxHp = _player.MaxHp;
        SetHpImmediate(_player.CurrentHp, _maxHp);
        HandleShieldChanged(_player.CurrentShield);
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

    /// <summary>
    /// 체력이 바뀌면 호출. 체력 바와 숫자를 고치고, 줄었으면 잔상 대기를 시작한다.
    /// </summary>
    private void HandleHpChanged(float current, float max)
    {
        float ratio = GetRatio(current, max);

        // 줄었을 때만 잔상, 회복이면 잔상도 같이 올림
        if (ratio < _hpFill.fillAmount)
        {
            _trailWait = _trailDelay;
        }
        else
        {
            _trailFill.fillAmount = ratio;
        }

        _maxHp = max;
        _hpFill.fillAmount = ratio;
        _valueLabel.text = FormatValue(current, max);
    }

    /// <summary>
    /// 쉴드가 바뀌면 호출. 쉴드 바가 연결돼 있을 때만 그린다.
    /// </summary>
    private void HandleShieldChanged(float shield)
    {
        if (_shieldFill == null)
        {
            return;
        }

        // 최대 체력 기준 비율 (체력 바와 같은 눈금)
        _shieldFill.fillAmount = GetRatio(shield, _maxHp);
    }

    /// <summary>
    /// 잔상 없이 체력 바와 잔상 바를 바로 맞춘다. (처음 켜질 때)
    /// </summary>
    private void SetHpImmediate(float current, float max)
    {
        float ratio = GetRatio(current, max);
        _hpFill.fillAmount = ratio;
        _trailFill.fillAmount = ratio;
        _valueLabel.text = FormatValue(current, max);
    }

    /// <summary>
    /// value / max 비율 (0 ~ 1). max가 0이면 0
    /// </summary>
    private float GetRatio(float value, float max)
    {
        return max > 0.0f ? Mathf.Clamp01(value / max) : 0.0f;
    }

    /// <summary>
    /// "70 / 100" 형태. 0.3 남았을 때 "0"으로 보이지 않게 올림
    /// </summary>
    private string FormatValue(float current, float max)
    {
        return Mathf.CeilToInt(current).ToString("N0") + " / " + Mathf.CeilToInt(max).ToString("N0");
    }
}
