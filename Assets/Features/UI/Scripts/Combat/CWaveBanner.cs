using System;
using System.Threading;
using UnityEngine;
using Cysharp.Threading.Tasks;

#region 상세 설명
/*
[UniTask로 나타남 → 머무름 → 사라짐]
연출 흐름은 async 함수 하나(ShowAsync)에 순서대로 적고, await로 한 단계씩 기다린다.
보여 주는 중에 Show()가 다시 불리면 이전 흐름을 토큰(CancellationTokenSource)으로 끊고 처음부터 다시 시작한다.
오브젝트가 꺼지면(OnDisable) 같은 토큰으로 끊고, 파괴될 때는 GetCancellationTokenOnDestroy 토큰으로도 끊긴다.
(두 토큰은 CreateLinkedTokenSource로 하나로 합친다. 예제 CPauseUIBinder_UniTask와 같은 방식)

- 전투 쪽 CCombatManager.OnHordeStarted(호드 지속 초)가 오면 배너를 띄운다. 지속 시간은 배너에 쓰지 않는다.
- 시간은 Time.deltaTime 기준이다. 배속이면 같이 빨라지고, 일시정지면 멈춘다. (CCombatTimeScale)
*/
#endregion
/// <summary>
/// 웨이브가 시작될 때 화면 가운데 위에 "WAVE 접근" 배너를 잠깐 보여 준다.
/// 사용 방법
///  - CombatHUD 프리팹에 있다. 호드(웨이브)가 시작되면 자동으로 뜨고, 직접 띄우려면 Show()를 부른다.
///  - 전투 매니저는 CCombatUIBinder가 Bind(전투 매니저)로 넘겨 준다.
/// </summary>
public class CWaveBanner : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private CanvasGroup _banner;   // alpha로 나타나고 사라지게 한다

    [SerializeField] private float _showTime = 2.5f;    // 완전히 보인 상태로 머무는 시간(초)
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
        if (_banner == null)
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
        CancelShow();
        HideImmediate();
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
    }

    private void Unsubscribe()
    {
        if (_combatManager == null)
        {
            return;
        }

        _combatManager.OnHordeStarted -= HandleHordeStarted;
    }

    // 호드가 시작되면 배너 표시 (지속 시간은 쓰지 않음)
    private void HandleHordeStarted(float duration)
    {
        Show();
    }

    /// <summary>
    /// 배너를 보여 주고 _showTime 뒤에 사라지게 한다. 보여 주는 중에 또 부르면 처음부터 다시
    /// </summary>
    public void Show()
    {
        if (!isActiveAndEnabled)
        {
            return;
        }

        CancelShow();
        _showCts = new CancellationTokenSource();

        Debug.Log("[WaveBanner] 웨이브 시작 배너 표시");
        // 기다리지 않고 실행만 (Forget). 이번 표시용 토큰 + 오브젝트 파괴 시 토큰을 함께 넘김
        ShowAsync(_showCts.Token, this.GetCancellationTokenOnDestroy()).Forget();
    }

    /// <summary>
    /// 나타나기 → 머무르기 → 사라지기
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
#endif
}
