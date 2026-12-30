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
- 배너를 보여 주는 중에 호드가 끝나면(OnHordeEnded) 남은 깜빡임을 건너뛰고 사라진다.
- 엘리트나 보스가 나오면(OnEliteSpawned, OnBossSpawned) 같은 배너로 출현을 알린다. _useEnemyAlert를 켰을 때만 알리고, 끄면 웨이브만 알린다.
- 알림이 겹치면 보스, 엘리트, 웨이브 순으로 우선한다(EAlertType). 떠 있는 알림보다 낮은 것은 띄우지 않고, 높은 것이 오면 바꾼다.
  호드가 끝나도 엘리트, 보스 알림은 그대로 둔다.
- 전투가 끝나거나 새 스테이지가 시작되면 보여 주는 중이어도 바로 숨긴다. (결과 창이나 다음 층에 남지 않게)
- 글자는 그대로 두고 경고 아이콘만 _blinkCount번 깜빡이고, 머무르는 동안 한 번 더 밝게 남는다.
- 시간은 실제 시간(unscaled)이다. 경고음이 배속과 일시정지에 상관없이 실제 시간으로 나오므로 배너도 같은 시간을 쓴다.
- 기본값은 경고음(8.3초, 세 번 울림)에 맞춘 값이다. 울리는 때는 0.4초, 3.1초, 5.7초쯤이고 한 번에 약 1.3초 울린다.
*/
#endregion
/// <summary>
/// 웨이브가 시작될 때 화면 가운데 위에 배너를 잠깐 보여 준다. 설정에 따라 엘리트, 보스 출현도 알린다.
/// 사용 방법
///  - CombatHUD 프리팹에 있다. 호드(웨이브)가 시작되면 자동으로 뜬다.
///  - 전투 매니저는 CCombatUIBinder가 Bind(전투 매니저)로 넘겨 준다.
/// </summary>
public class CWaveBanner : MonoBehaviour
{
    /// <summary>
    /// 배너로 알리는 것. 아래에 있을수록 우선한다.
    /// </summary>
    private enum EAlertType
    {
        None,
        Wave,
        Elite,
        Boss
    }

    #region 상수
    private const string WaveText = "WAVE 접근";
    private const string EliteText = "엘리트 출현";
    private const string BossText = "보스 출현";
    #endregion

    #region 인스펙터
    [SerializeField] private CanvasGroup _banner;   // alpha로 나타나고 사라지게 한다
    [SerializeField] private TMP_Text _label;       // "WAVE 접근", "보스 출현"
    [SerializeField] private Image _icon;           // 글자 왼쪽 아이콘
    [SerializeField] private Sprite _waveIcon;
    [SerializeField] private Sprite _eliteIcon;
    [SerializeField] private Sprite _bossIcon;
    [SerializeField] private bool _useEnemyAlert;   // 켜면 엘리트, 보스 출현도 알린다

    [Header("시간 (실제 시간)")]
    [SerializeField] private int _blinkCount = 2;               // 아이콘이 깜빡이는 횟수
    [SerializeField] private float _blinkOnTime = 1.3f;         // 한 번 깜빡일 때 밝은 시간(초)
    [SerializeField] private float _blinkOffTime = 1.35f;       // 한 번 깜빡일 때 흐린 시간(초)
    [SerializeField, Range(0.0f, 1.0f)] private float _blinkAlpha = 0.3f;   // 흐릴 때의 투명도
    [SerializeField] private float _showTime = 1.3f;    // 깜빡임이 끝난 뒤 머무는 시간(초)
    [SerializeField] private float _fadeTime = 0.4f;    // 나타나기, 사라지기에 걸리는 시간(초)
    #endregion

    #region 내부 변수
    private CCombatManager _combatManager;  // Binder가 넘겨 줌 (호드 시작, 종료 이벤트를 구독)
    // 지금 보여 주는 흐름을 끊을 때 사용 (없으면 null)
    private CancellationTokenSource _showCts;
    private EAlertType _shownAlert;         // 지금 떠 있는 알림 (없으면 None)
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_banner == null || _label == null || _icon == null || _waveIcon == null || _eliteIcon == null || _bossIcon == null)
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
        _combatManager.OnHordeEnded -= HandleHordeEnded;
        _combatManager.OnHordeEnded += HandleHordeEnded;
        _combatManager.OnEliteSpawned -= HandleEliteSpawned;
        _combatManager.OnEliteSpawned += HandleEliteSpawned;
        _combatManager.OnBossSpawned -= HandleBossSpawned;
        _combatManager.OnBossSpawned += HandleBossSpawned;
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
        _combatManager.OnHordeEnded -= HandleHordeEnded;
        _combatManager.OnEliteSpawned -= HandleEliteSpawned;
        _combatManager.OnBossSpawned -= HandleBossSpawned;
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
        Show(EAlertType.Wave);
    }

    // 이름으로만 보스인 웨이브(튜토리얼 보스)도 이 이벤트로 온다
    private void HandleEliteSpawned()
    {
        if (!_useEnemyAlert)
        {
            return;
        }

        bool isBoss = CGiantWaveRule.IsLastWaveBoss(_combatManager.CurrentStage, _combatManager.Progress);
        Show(isBoss ? EAlertType.Boss : EAlertType.Elite);
    }

    private void HandleBossSpawned()
    {
        if (_useEnemyAlert)
        {
            Show(EAlertType.Boss);
        }
    }

    // 웨이브를 알리는 중이면 남은 연출을 건너뛰고 사라지게 함
    private void HandleHordeEnded()
    {
        if (_shownAlert != EAlertType.Wave)
        {
            return;
        }

        CancelShow();
        _showCts = new CancellationTokenSource();
        FadeOutAsync(_showCts.Token, this.GetCancellationTokenOnDestroy()).Forget();
    }

    // 배너를 보여 준다. 더 우선하는 알림이 떠 있으면 무시하고, 아니면 처음부터 다시 보여 준다
    private void Show(EAlertType alert)
    {
        if (!isActiveAndEnabled || alert < _shownAlert)
        {
            return;
        }

        CancelShow();
        _showCts = new CancellationTokenSource();
        _shownAlert = alert;
        DrawAlert(alert);

        Debug.Log("[WaveBanner] 배너 표시: " + _label.text);
        // 기다리지 않고 실행만 (Forget). 이번 표시용 토큰 + 오브젝트 파괴 시 토큰을 함께 넘김
        ShowAsync(_showCts.Token, this.GetCancellationTokenOnDestroy()).Forget();
    }

    private void DrawAlert(EAlertType alert)
    {
        switch (alert)
        {
            case EAlertType.Boss:
                _label.text = BossText;
                _icon.sprite = _bossIcon;
                break;

            case EAlertType.Elite:
                _label.text = EliteText;
                _icon.sprite = _eliteIcon;
                break;

            default:
                _label.text = WaveText;
                _icon.sprite = _waveIcon;
                break;
        }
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
            await FadeAsync(_banner.alpha, 1.0f, token);
            await BlinkAsync(token);
            await UniTask.Delay(TimeSpan.FromSeconds(_showTime), ignoreTimeScale: true, cancellationToken: token);
            await FadeAsync(1.0f, 0.0f, token);

            Hide();
        }
        catch (OperationCanceledException)
        {
            // 끊긴 경우: 다시 시작했거나 꺼졌거나 파괴된 것이라 여기서 할 일은 없음
        }
    }

    /// <summary>
    /// 지금 보이는 정도에서 사라지기만 한다. (토큰은 ShowAsync와 같음)
    /// </summary>
    private async UniTask FadeOutAsync(CancellationToken localToken, CancellationToken destroyToken)
    {
        using CancellationTokenSource linkedCts = CancellationTokenSource.CreateLinkedTokenSource(localToken, destroyToken);

        try
        {
            await FadeAsync(_banner.alpha, 0.0f, linkedCts.Token);
            Hide();
        }
        catch (OperationCanceledException)
        {
            // 다시 시작했거나 꺼졌거나 파괴된 것이라 여기서 할 일은 없음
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
            time += Time.unscaledDeltaTime;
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
            CUIColors.SetAlpha(_icon, 1.0f);
            await UniTask.Delay(TimeSpan.FromSeconds(_blinkOnTime), ignoreTimeScale: true, cancellationToken: token);
            CUIColors.SetAlpha(_icon, _blinkAlpha);
            await UniTask.Delay(TimeSpan.FromSeconds(_blinkOffTime), ignoreTimeScale: true, cancellationToken: token);
        }

        CUIColors.SetAlpha(_icon, 1.0f);
    }

    // 진행 중인 흐름이 있으면 끊고 토큰 정리
    private void CancelShow()
    {
        _shownAlert = EAlertType.None;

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

        Show(EAlertType.Wave);
    }
#endif
}
