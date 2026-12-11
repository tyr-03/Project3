using UnityEngine;

#region 상세 설명
/*
- 맞으면 잠깐 진하게 나타났다가 사라진다.
- 체력이 _lowHpRatio 아래면 옅게 깜빡이며 계속 남아 있다.
- 붉은 가장자리 이미지와 색은 프리팹에서 정하고, 이 스크립트는 CanvasGroup의 alpha만 바꾼다.
피격 피드백 에셋이 있기 때문에 교체 될 가능성 높음
*/
#endregion
/// <summary>
/// 맞았거나 체력이 낮을 때 화면 가장자리를 붉게 보여 준다.
/// 사용 방법
///  - CombatHUD 프리팹에 있다. 전투 씬에서 Player(CPlayerController)를 연결하면 체력 변경을 구독해 스스로 그린다. 부를 것은 없다.
///  - 세기·시간은 인스펙터 값으로 조절한다.
/// </summary>
public class CHitVignette : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private CPlayerController _player;
    [SerializeField] private CanvasGroup _canvasGroup;  // alpha(투명도) 0 = 안 보임, 1 = 완전히 보임

    [Header("맞았을 때")]
    [SerializeField] private float _hitAlpha = 0.6f;
    [SerializeField] private float _hitFadeSpeed = 2.0f;   // 초당 줄어드는 alpha

    [Header("체력이 낮을 때")]
    [SerializeField] [Range(0.0f, 1.0f)] private float _lowHpRatio = 0.3f;
    [SerializeField] private float _lowHpAlpha = 0.35f;
    [SerializeField] private float _lowHpPulseSpeed = 3.0f;
    #endregion

    #region 내부 변수
    private float _lastHp = -1.0f;  // 지난번 체력. -1은 "아직 받은 적 없음" 표시
    private float _hitValue;        // 맞았을 때 효과의 현재 세기 (시간이 지나며 0으로 줄어든다)
    private bool _isLowHp;          // 체력이 낮은 상태인지
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_player == null || _canvasGroup == null)
        {
            Debug.LogError("[HitVignette] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        _canvasGroup.alpha = 0.0f;
        // 화면 전체를 덮어도 클릭을 막지 않게
        _canvasGroup.blocksRaycasts = false;
    }

    private void OnEnable()
    {
        _player.OnHpChanged += HandleHpChanged;
    }

    private void OnDisable()
    {
        _player.OnHpChanged -= HandleHpChanged;
        // 꺼질 때 붉은 화면이 남지 않게
        _hitValue = 0.0f;
        _canvasGroup.alpha = 0.0f;
    }

    private void Update()
    {
        // 맞은 효과를 서서히 없앰
        _hitValue = Mathf.MoveTowards(_hitValue, 0.0f, _hitFadeSpeed * Time.deltaTime);

        float lowValue = 0.0f;

        if (_isLowHp)
        {
            // Sin(-1 ~ 1)을 0 ~ 1로 바꿔 깜빡임
            float pulse = (Mathf.Sin(Time.time * _lowHpPulseSpeed) + 1.0f) * 0.5f;
            // 완전히 사라지지 않게 최솟값은 절반
            lowValue = Mathf.Lerp(_lowHpAlpha * 0.5f, _lowHpAlpha, pulse);
        }

        // 두 효과 중 진한 쪽 (더하면 너무 진해짐)
        _canvasGroup.alpha = Mathf.Max(_hitValue, lowValue);
    }
    #endregion

    /// <summary>
    /// 플레이어 체력이 바뀌면 호출. 줄었으면 맞은 효과를 켜고 낮은 체력인지 다시 판단한다.
    /// </summary>
    /// <param name="current">현재 체력</param>
    /// <param name="max">최대 체력</param>
    private void HandleHpChanged(float current, float max)
    {
        // 처음 값을 받거나 회복했을 때는 맞은 것으로 보지 않음
        if (_lastHp >= 0.0f && current < _lastHp)
        {
            _hitValue = _hitAlpha;
        }

        _lastHp = current;
        // 0으로 나누기 방지, 죽었을 때는 깜빡이지 않음
        _isLowHp = max > 0.0f && current > 0.0f && current / max <= _lowHpRatio;
    }
}
