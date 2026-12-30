using UnityEngine;
using UnityEngine.UI;

#region 상세 설명
/*
- 이미지는 Screen Damage 에셋(Assets/Solid File/Effect/ScreenDamage)의 Bloody Frame, Radial Blur를 쓴다.
- 맞으면 테두리가 진하게 나타났다가 사라지고, 블러가 짧게 번쩍인다.
- 체력이 체력 바의 위험 기준(CHpBar.LowRatio) 이하이면 테두리가 옅게 깜빡이며 계속 남아 있다.
- 에셋의 ScreenDamage.cs는 자기 체력과 자동 회복을 따로 가져서 쓰지 않고, 이미지만 가져와 플레이어 체력에 맞춘다.
*/
#endregion
/// <summary>
/// 맞았거나 체력이 낮을 때 화면 가장자리를 붉게 보여 준다.
/// 사용 방법
///  - CombatHUD 프리팹에 있다. CCombatUIBinder가 Bind(플레이어)로 넘겨 주면 체력 변경을 구독해 스스로 그린다.
///  - 세기, 시간은 인스펙터 값으로 조절한다.
/// </summary>
public class CHitVignette : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private Image _frameImage;  // 피 묻은 테두리 (Bloody Frame)
    [SerializeField] private Image _blurImage;   // 맞는 순간 번쩍이는 블러 (Radial Blur)

    [Header("맞았을 때")]
    [SerializeField] private float _hitAlpha = 0.6f;
    [SerializeField] private float _hitFadeSpeed = 2.0f;   // 초당 줄어드는 alpha
    [SerializeField] private float _blurAlpha = 0.5f;
    [SerializeField] private float _blurFadeSpeed = 5.0f;

    [Header("체력이 낮을 때")]
    [SerializeField] private CHpBar _hpBar;    // 낮은 체력의 기준(LowRatio)을 읽는 곳
    [SerializeField] private float _lowHpAlpha = 0.35f;
    [SerializeField] private float _lowHpPulseSpeed = 3.0f;
    #endregion

    #region 내부 변수
    private CPlayerController _player;  // Binder가 넘겨 줌 (씬 참조는 Binder 한 곳에서 연결)
    private float _lastHp;         // 지난번 체력 (켜질 때 현재 체력으로 채움)
    private float _hitValue;        // 맞은 테두리 세기 (시간이 지나며 0으로 줄어든다)
    private float _blurValue;       // 블러 세기
    private bool _isLowHp;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_frameImage == null || _blurImage == null || _hpBar == null)
        {
            Debug.LogError("[HitVignette] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        // 화면 전체를 덮어도 클릭을 막지 않게
        _frameImage.raycastTarget = false;
        _blurImage.raycastTarget = false;
        CUIColors.SetAlpha(_frameImage, 0.0f);
        CUIColors.SetAlpha(_blurImage, 0.0f);
    }

    private void OnEnable()
    {
        // Binder가 Bind로 넘겨 준 참조를 구독 (참조가 없으면 아무것도 안 함)
        Subscribe();
    }

    private void OnDisable()
    {
        Unsubscribe();
        // 꺼질 때 붉은 화면이 남지 않게
        _hitValue = 0.0f;
        _blurValue = 0.0f;
        CUIColors.SetAlpha(_frameImage, 0.0f);
        CUIColors.SetAlpha(_blurImage, 0.0f);
    }

    private void Update()
    {
        _hitValue = Mathf.MoveTowards(_hitValue, 0.0f, _hitFadeSpeed * Time.deltaTime);
        _blurValue = Mathf.MoveTowards(_blurValue, 0.0f, _blurFadeSpeed * Time.deltaTime);

        float lowValue = 0.0f;

        if (_isLowHp)
        {
            // Sin(-1 ~ 1)을 0 ~ 1로 바꿔 깜빡임
            float pulse = (Mathf.Sin(Time.time * _lowHpPulseSpeed) + 1.0f) * 0.5f;
            // 완전히 사라지지 않게 최솟값은 절반
            lowValue = Mathf.Lerp(_lowHpAlpha * 0.5f, _lowHpAlpha, pulse);
        }

        // 두 효과 중 진한 쪽 (더하면 너무 진해짐)
        CUIColors.SetAlpha(_frameImage, Mathf.Max(_hitValue, lowValue));
        CUIColors.SetAlpha(_blurImage, _blurValue);
    }
    #endregion

    /// <summary>
    /// 체력을 볼 플레이어를 정한다. (CCombatUIBinder가 이 부품의 OnEnable보다 먼저 부름)
    /// </summary>
    /// <param name="player">씬의 플레이어</param>
    public void Bind(CPlayerController player)
    {
        // 참조만 저장, 구독은 OnEnable에서
        _player = player;
    }

    // 체력 변경 구독 (중복 방지 -= 후 +=)
    private void Subscribe()
    {
        if (_player == null)
        {
            return;
        }

        _player.OnHpChanged -= HandleHpChanged;
        _player.OnHpChanged += HandleHpChanged;
        // 켜진 뒤 첫 피격도 알아보도록 지금 체력을 기준으로 둠
        _lastHp = _player.CurrentHp;
        RefreshLowHp(_player.CurrentHp, _player.MaxHp);
    }

    private void Unsubscribe()
    {
        if (_player == null)
        {
            return;
        }

        _player.OnHpChanged -= HandleHpChanged;
    }

    /// <summary>
    /// 플레이어 체력이 바뀌면 호출. 줄었으면 맞은 효과를 켜고 낮은 체력인지 다시 판단한다.
    /// </summary>
    /// <param name="current">현재 체력</param>
    /// <param name="max">최대 체력</param>
    private void HandleHpChanged(float current, float max)
    {
        // 회복했을 때는 맞은 것으로 보지 않음
        if (current < _lastHp)
        {
            _hitValue = _hitAlpha;
            _blurValue = _blurAlpha;
        }

        _lastHp = current;
        RefreshLowHp(current, max);
    }

    // 체력이 적은지 다시 판단. 0으로 나누기 방지, 죽었을 때는 깜빡이지 않음
    private void RefreshLowHp(float current, float max)
    {
        _isLowHp = max > 0.0f && current > 0.0f && current / max <= _hpBar.LowRatio;
    }
}
