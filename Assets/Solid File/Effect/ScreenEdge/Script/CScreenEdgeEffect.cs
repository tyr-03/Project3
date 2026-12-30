using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

#region 상세 설명
/*
[켜는 방법 두 가지]
- Show(초)   : 치료처럼 정해진 시간만 켠다. 이미 켜져 있으면 남은 시간이 더 긴 쪽을 따른다.
- Begin(켠 쪽) / End(켠 쪽) : 버프처럼 시작, 끝이 있는 효과. 켠 쪽을 목록에 기록해 두고,
  목록이 비고 남은 시간도 없을 때만 사라진다. (버프 두 개 중 하나가 끝나도 남은 버프 동안 유지)
  CCombatInputHandler의 AddInputBlock / RemoveInputBlock과 같은 방식
- "켠 쪽"을 object로 받는 이유: 버프 효과(CBuffEffect)처럼 MonoBehaviour가 아닌 클래스도 켤 수 있어야 해서다.
  목록에서는 같은 것인지(참조가 같은지)만 비교하므로 어떤 형이든 상관없다.

- 화면 전체를 덮는 테두리 이미지의 alpha만 바꿔서 나타남 → 유지(일렁임) → 사라짐을 그린다.
- 일렁임: Sin으로 _minAlpha ~ _maxAlpha 사이를 천천히 오간다. (치료처럼 부드러운 효과)
- 깜빡임: _flicker를 켜면 짧은 간격마다 무작위로 밝기가 튄다. (번개처럼 지직거리는 효과)
- 색은 이미지에 이미 들어 있으므로 Image 색은 흰색으로 둔다.
*/
#endregion
/// <summary>
/// 치료, 버프 같은 화면 테두리 효과를 켜고 끈다.
/// 사용 방법
///  - Prefab 폴더의 HealEdge / BuffEdge를 Canvas 아래에 넣는다.
///  - 정해진 시간은 Show(초), 시작과 끝이 있는 효과는 Begin(this) / End(this). Hide()는 모두 끈다.
///  - 인스펙터 컴포넌트 메뉴(점 세 개)의 "테스트: 3초 보이기"로 이벤트 없이 확인할 수 있다.
/// </summary>
public class CScreenEdgeEffect : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private Image _image;

    [Header("세기")]
    [SerializeField] [Range(0.0f, 1.0f)] private float _maxAlpha = 0.9f;
    [SerializeField] [Range(0.0f, 1.0f)] private float _minAlpha = 0.5f;
    [SerializeField] private float _pulseSpeed = 3.0f;     // 일렁이는 속도

    [Header("나타남, 사라짐")]
    [SerializeField] private float _fadeInSpeed = 4.0f;    // 초당 늘어나는 세기
    [SerializeField] private float _fadeOutSpeed = 2.0f;   // 초당 줄어드는 세기

    [Header("깜빡임 (번개용)")]
    [SerializeField] private bool _flicker;
    [SerializeField] private float _flickerInterval = 0.06f;            // 밝기를 다시 고르는 간격(초)
    [SerializeField] [Range(0.0f, 1.0f)] private float _flickerAmount = 0.5f;  // 어두워지는 최대 비율
    #endregion

    #region 내부 변수
    // Begin으로 켠 쪽 목록 (End로 빠짐)
    private readonly List<object> _sources = new List<object>();
    private float _strength;      // 나타남, 사라짐 진행 정도 (0 ~ 1)
    private float _remainTime;    // Show(초)로 남은 유지 시간
    private float _flickerValue = 1.0f;
    private float _flickerTimer;
    #endregion

    #region 프로퍼티
    // 켠 쪽이 남아 있거나 유지 시간이 남아 있으면 true
    public bool IsShowing => _sources.Count > 0 || _remainTime > 0.0f;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_image == null)
        {
            Debug.LogError("[ScreenEdgeEffect] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        // 화면 전체를 덮어도 클릭을 막지 않게
        _image.raycastTarget = false;
        SetAlpha(0.0f);
    }

    private void OnDisable()
    {
        _sources.Clear();
        _remainTime = 0.0f;
        _strength = 0.0f;
        SetAlpha(0.0f);
    }

    private void Update()
    {
        if (_remainTime > 0.0f)
        {
            _remainTime -= Time.deltaTime;
        }

        bool isShowing = IsShowing;
        float target = isShowing ? 1.0f : 0.0f;
        float speed = isShowing ? _fadeInSpeed : _fadeOutSpeed;
        _strength = Mathf.MoveTowards(_strength, target, speed * Time.deltaTime);

        if (_strength <= 0.0f)
        {
            SetAlpha(0.0f);
            return;
        }

        // Sin(-1 ~ 1)을 0 ~ 1로 바꿔 일렁임
        float pulse = (Mathf.Sin(Time.time * _pulseSpeed) + 1.0f) * 0.5f;
        float alpha = Mathf.Lerp(_minAlpha, _maxAlpha, pulse);

        if (_flicker)
        {
            _flickerTimer -= Time.deltaTime;

            if (_flickerTimer <= 0.0f)
            {
                _flickerTimer = _flickerInterval;
                _flickerValue = 1.0f - Random.value * _flickerAmount;
            }

            alpha *= _flickerValue;
        }

        SetAlpha(alpha * _strength);
    }
    #endregion

    /// <summary>
    /// 정해진 시간만 켠다. 이미 켜져 있으면 남은 시간이 더 긴 쪽을 따른다. (치료 등)
    /// </summary>
    /// <param name="duration">유지 시간(초)</param>
    public void Show(float duration)
    {
        _remainTime = Mathf.Max(_remainTime, duration);
    }

    /// <summary>
    /// End를 부를 때까지 켠다. 같은 쪽이 두 번 불러도 한 번만 기록한다. (버프 시작 등)
    /// </summary>
    /// <param name="source">켠 쪽 (보통 this 또는 버프 정보)</param>
    public void Begin(object source)
    {
        if (source == null || _sources.Contains(source))
        {
            return;
        }

        _sources.Add(source);
    }

    /// <summary>
    /// Begin으로 켠 것을 끈다. 다른 쪽이 아직 켜 두었으면 계속 보인다. (버프 끝 등)
    /// </summary>
    /// <param name="source">Begin에 넘겼던 쪽</param>
    public void End(object source)
    {
        _sources.Remove(source);
    }

    /// <summary>
    /// 켠 쪽과 남은 시간을 모두 지우고 서서히 끈다.
    /// </summary>
    public void Hide()
    {
        _sources.Clear();
        _remainTime = 0.0f;
    }

    [ContextMenu("테스트: 3초 보이기")]
    private void TestShow()
    {
        Show(3.0f);
    }

    private void SetAlpha(float alpha)
    {
        Color color = _image.color;
        color.a = alpha;
        _image.color = color;
    }
}
