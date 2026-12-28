using System;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Cysharp.Threading.Tasks;

#region 상세 설명
/*
[UniTask로 나타남 → 아이콘 깜빡임 → 머무름 → 사라짐]
연출 흐름은 async 함수 하나(ShowAsync)에 순서대로 적고, await로 한 단계씩 기다린다.
보여 주는 중에 Show()가 다시 불리면 이전 흐름을 토큰(CancellationTokenSource)으로 끊고 처음부터 다시 시작한다.
오브젝트가 꺼지면(OnDisable) 같은 토큰으로 끊고, 파괴될 때는 GetCancellationTokenOnDestroy 토큰으로도 끊긴다.
(두 토큰은 CreateLinkedTokenSource로 하나로 합친다. 예제 CPauseUIBinder_UniTask와 같은 방식)

- 전투 쪽 CCombatManager.OnHordeStarted(호드 지속 초)가 오면 배너를 띄운다. 지속 시간은 배너에 쓰지 않는다.
- 전투가 끝나거나 새 스테이지가 시작되면 보여 주는 중이어도 바로 숨긴다. (결과 창이나 다음 층에 남지 않게)
- 글자는 그대로 두고 경고 아이콘만 _blinkCount번 깜빡인다.
- 시간은 Time.deltaTime 기준이다. 배속이면 같이 빨라지고, 일시정지면 멈춘다. (CCombatTimeScale)

TODO: [요청 · 전투 담당 · CCombatManager.cs] 보스가 나타날 때 알려 주는 이벤트
      예: public event Action<string> OnBossAppeared;   // 보스 이름
      연결: Subscribe에서 구독하고 ShowBoss()를 부른다.
TODO: [요청 · 사운드 담당 · CSoundManager.cs] 웨이브와 보스 접근 경고음
      예: UI 효과음을 이름으로 재생하는 함수
      연결: Play에서 배너를 띄울 때 함께 부른다.
*/
#endregion
/// <summary>
/// 웨이브가 시작될 때 화면 가운데 위에 "WAVE 접근" 배너를 잠깐 보여 준다.
/// 사용 방법
///  - CombatHUD 프리팹에 있다. 호드(웨이브)가 시작되면 자동으로 뜨고, 직접 띄우려면 Show()를 부른다. 보스는 ShowBoss().
///  - 전투 매니저는 CCombatUIBinder가 Bind(전투 매니저)로 넘겨 준다.
/// </summary>
public class CWaveBanner : MonoBehaviour
{
    #region 상수
    private const string WaveText = "WAVE 접근";
    private const string BossText = "BOSS 접근";
    #endregion

    #region 인스펙터
    [SerializeField] private CanvasGroup _banner;   // alpha로 나타나고 사라지게 한다
    [SerializeField] private TMP_Text _label;       // "WAVE 접근"
    [SerializeField] private Image _icon;           // 글자 왼쪽 경고 아이콘
    [SerializeField] private Color _waveColor = new Color32(228, 118, 11, 255);  // 웨이브 아이콘 색
    [SerializeField] private Color _bossColor = new Color32(228, 67, 58, 255);   // 보스 아이콘 색

    [Header("시간")]
    [SerializeField] private int _blinkCount = 3;               // 아이콘이 깜빡이는 횟수
    [SerializeField] private float _blinkOnTime = 0.5f;         // 한 번 깜빡일 때 밝은 시간(초)
    [SerializeField] private float _blinkOffTime = 0.3f;        // 한 번 깜빡일 때 흐린 시간(초)
    [SerializeField, Range(0.0f, 1.0f)] private float _blinkAlpha = 0.3f;   // 흐릴 때의 투명도
    [SerializeField] private float _showTime = 1.5f;    // 깜빡임이 끝난 뒤 머무는 시간(초)
    [SerializeField] private float _fadeTime = 0.3f;    // 나타나기·사라지기에 걸리는 시간(초)
    #endregion

    #region 내부 변수
    private CCombatManager _combatManager;  // Binder가 넘겨 줌 (호드 시작 이벤트를 구독)
    // 지금 보여 주는 흐름을 끊을 때 사용 (없으면 null)
    private CancellationTokenSource _showCts;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_banner == null || _label == null || _icon == null)
        {
            Debug.LogError("[WaveBanner] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        // 시작할 때는 숨김
        HideImmediate();
    }

    private void OnEnable()
    {
        Subscribe();
    }

    private void OnDisable()
    {
        Unsubscribe();
        // 진행 중인 흐름을 끊고, 반쯤 보인 채 남지 않게 숨김
        Hide();
    }
    #endregion

    /// <summary>
    /// 웨이브 시작을 받을 전투 매니저를 정한다. (CCombatUIBinder가 이 부품의 OnEnable보다 먼저 부름)
    /// </summary>
    /// <param name="combatManager">씬의 전투 매니저</param>
    public void Bind(CCombatManager combatManager)
    {
        // 참조만 저장, 구독은 OnEnable에서
        _combatManager = combatManager;
    }

    private void Subscribe()
    {
        if (_combatManager == null)
        {
            return;
        }

        // 중복 방지 -= 후 +=
        _combatManager.OnHordeStarted -= HandleHordeStarted;
        _combatManager.OnHordeStarted += HandleHordeStarted;
        _combatManager.OnStageStarted -= HandleStageStarted;
        _combatManager.OnStageStarted += HandleStageStarted;
        _combatManager.OnStageCleared -= HandleStageEnded;
        _combatManager.OnStageCleared += HandleStageEnded;
        _combatManager.OnStageFailed -= HandleStageEnded;
        _combatManager.OnStageFailed += HandleStageEnded;
    }

    private void Unsubscribe()
    {
        if (_combatManager == null)
        {
            return;
        }

        _combatManager.OnHordeStarted -= HandleHordeStarted;
        _combatManager.OnStageStarted -= HandleStageStarted;
        _combatManager.OnStageCleared -= HandleStageEnded;
        _combatManager.OnStageFailed -= HandleStageEnded;
    }

    // OnStageStarted 이벤트를 받았을 때
    private void HandleStageStarted(CStageDataSO stage)
    {
        Hide();
    }

    // OnStageCleared, OnStageFailed 이벤트를 받았을 때
    private void HandleStageEnded(CStageDataSO stage, int earnedGold)
    {
        Hide();
    }

    // 호드가 시작되면 배너 표시 (지속 시간은 쓰지 않음)
    private void HandleHordeStarted(float duration)
    {
        Show();
    }

    /// <summary>
    /// 웨이브 배너를 보여 준다. 보여 주는 중에 또 부르면 처음부터 다시
    /// </summary>
    public void Show()
    {
        Play(WaveText, _waveColor);
    }

    /// <summary>
    /// 보스 배너를 보여 준다. 보여 주는 중에 또 부르면 처음부터 다시
    /// </summary>
    public void ShowBoss()
    {
        Play(BossText, _bossColor);
    }

    // 글자와 아이콘 색을 정하고 처음부터 보여 줌
    private void Play(string text, Color iconColor)
    {
        if (!isActiveAndEnabled)
        {
            return;
        }

        CancelShow();
        _showCts = new CancellationTokenSource();
        _label.text = text;
        _icon.color = iconColor;

        Debug.Log("[WaveBanner] 배너 표시: " + text);
        // 기다리지 않고 실행만 (Forget). 이번 표시용 토큰 + 오브젝트 파괴 시 토큰을 함께 넘김
        ShowAsync(_showCts.Token, this.GetCancellationTokenOnDestroy()).Forget();
    }

    /// <summary>
    /// 보여 주는 중이면 끊고 바로 숨긴다.
    /// </summary>
    public void Hide()
    {
        CancelShow();
        HideImmediate();
    }

    /// <summary>
    /// 나타나기 → 아이콘 깜빡이기 → 머무르기 → 사라지기
    /// </summary>
    /// <param name="localToken">다시 시작하거나 꺼질 때 끊는 토큰</param>
    /// <param name="destroyToken">오브젝트가 파괴될 때 끊는 토큰 (안전 장치)</param>
    private async UniTask ShowAsync(CancellationToken localToken, CancellationToken destroyToken)
    {
        // 두 토큰 중 하나라도 끊기면 끊기는 토큰으로 합침 (using: 끝나면 자동 Dispose)
        using CancellationTokenSource linkedCts = CancellationTokenSource.CreateLinkedTokenSource(localToken, destroyToken);
        CancellationToken token = linkedCts.Token;

        try
        {
            _banner.gameObject.SetActive(true);
            await FadeAsync(0.0f, 1.0f, token);
            await BlinkAsync(token);
            await UniTask.Delay(TimeSpan.FromSeconds(_showTime), cancellationToken: token);
            await FadeAsync(1.0f, 0.0f, token);

            HideImmediate();
        }
        catch (OperationCanceledException)
        {
            // 끊긴 경우: 다시 시작했거나 꺼졌거나 파괴된 것이라 여기서 할 일은 없음
        }
    }

    /// <summary>
    /// _fadeTime 동안 alpha를 from에서 to로 바꾼다.
    /// </summary>
    private async UniTask FadeAsync(float from, float to, CancellationToken token)
    {
        float time = 0.0f;

        while (time < _fadeTime)
        {
            time += Time.deltaTime;
            _banner.alpha = Mathf.Lerp(from, to, time / _fadeTime);
            // 다음 프레임까지 대기
            await UniTask.Yield(PlayerLoopTiming.Update, token);
        }

        // 마지막에 목표 값으로 확실히 맞춤
        _banner.alpha = to;
    }

    // 아이콘만 밝게 → 흐리게를 되풀이하고 밝은 상태로 끝냄
    private async UniTask BlinkAsync(CancellationToken token)
    {
        for (int i = 0; i < _blinkCount; i++)
        {
            SetIconAlpha(1.0f);
            await UniTask.Delay(TimeSpan.FromSeconds(_blinkOnTime), cancellationToken: token);
            SetIconAlpha(_blinkAlpha);
            await UniTask.Delay(TimeSpan.FromSeconds(_blinkOffTime), cancellationToken: token);
        }

        SetIconAlpha(1.0f);
    }

    private void SetIconAlpha(float alpha)
    {
        Color color = _icon.color;
        color.a = alpha;
        _icon.color = color;
    }

    // 진행 중인 흐름이 있으면 끊고 토큰 정리
    private void CancelShow()
    {
        if (_showCts == null)
        {
            return;
        }

        _showCts.Cancel();
        _showCts.Dispose();
        _showCts = null;
    }

    /// <summary>
    /// 배너를 바로 숨긴다.
    /// </summary>
    private void HideImmediate()
    {
        _banner.alpha = 0.0f;
        _banner.gameObject.SetActive(false);
    }

    // 인스펙터 ⋮ 메뉴에서 바로 확인 (에디터 전용)
#if UNITY_EDITOR
    [ContextMenu("배너 테스트")]
    private void TestShow()
    {
        // 플레이 중에만 동작 (편집 중에 켜면 배너가 켜진 채로 씬에 저장된다)
        if (!Application.isPlaying)
        {
            Debug.LogWarning("[WaveBanner] 배너 테스트는 플레이 중에만 쓸 수 있습니다.", this);
            return;
        }

        Show();
    }

    [ContextMenu("보스 배너 테스트")]
    private void TestShowBoss()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("[WaveBanner] 배너 테스트는 플레이 중에만 쓸 수 있습니다.", this);
            return;
        }

        ShowBoss();
    }
#endif
}
