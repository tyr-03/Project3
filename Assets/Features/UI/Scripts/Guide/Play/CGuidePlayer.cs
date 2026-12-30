using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using Cysharp.Threading.Tasks;

#region 상세 설명
/*
[하는 일]
목록(CGuideDatabase)에서 이 장소의 안내를 골라, 매 프레임 시작 조건을 확인하고 맞으면 단계를 차례로 실행한다.
안내의 종류나 순서는 여기에 적지 않는다. 무엇을 언제 보여 줄지는 모두 에셋에 있다.

- 여러 안내가 함께 진행될 수 있다. 화면은 한 번에 하나만 쓰고(TryTakeScreen), 같은 순간이면 목록 위쪽이 먼저다.
- 씬이 열리는 동안에는 화면을 내주지 않는다. 씬 전환이 시간을 멈춰 두므로 게임 시간으로 기다린다. 버튼 감추기는 그 전에 끝난다.
- 새 전투가 시작되거나 전투가 끝나면 진행 중인 안내를 취소한다. 취소된 안내는 본 것으로 기록하지 않는다.
- 승리한 순간에는 승리 조건이 있는 안내만 시작한다. 그 안내가 모두 끝나면 승리 창으로 넘긴다.
- 건너뛰면 남은 단계를 하지 않고, 어느 방식의 안내든 본 것으로 기록한다.
*/
#endregion
/// <summary>
/// 안내를 시작하고 진행한다.
/// 사용 방법
///  - GuideUI 프리팹에 있다. 캠프와 전투 UI에 하나씩 두고 _place를 맞춘다.
///  - 지금 화면에 나온 안내를 건너뛰려면 SkipCurrent()를 부른다.
/// </summary>
public class CGuidePlayer : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private EGuidePlace _place;
    [SerializeField] private CGuideDatabase _database;
    [SerializeField] private CGuideSceneLink _scene;
    [SerializeField] private CGuideViews _views;
    [SerializeField] private CGuideSkipHold _skipHold;
    [Tooltip("씬이 열린 뒤 첫 안내를 띄우기까지의 시간(초). 화면이 밝아지는 시간보다 길게 둔다")]
    [SerializeField] private float _startDelay = 1.2f;
    #endregion

    #region 내부 변수
    private readonly List<CGuideContext> _contexts = new List<CGuideContext>();
    private CGuideContext _shown;       // 지금 화면을 쓰는 안내 (없으면 null)
    private float _openedSeconds;       // 씬이 열린 뒤 지난 게임 시간
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_database == null || _scene == null || !_views.IsReady || _skipHold == null)
        {
            Debug.LogError("[GuidePlayer] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        for (int i = 0; i < _database.Guides.Count; i++)
        {
            CGuideData guide = _database.Guides[i];

            if (guide != null && guide.Place == _place)
            {
                _contexts.Add(new CGuideContext(guide, this, _scene, _views));
            }
        }
    }

    private void OnEnable()
    {
        _scene.OnBattleStarted += HandleBattleStarted;
        _scene.OnBattleEnded += HandleBattleEnded;
        _skipHold.OnCompleted += SkipCurrent;
    }

    private void OnDisable()
    {
        _scene.OnBattleStarted -= HandleBattleStarted;
        _scene.OnBattleEnded -= HandleBattleEnded;
        _skipHold.OnCompleted -= SkipCurrent;
        CancelAll();
    }

    private void Update()
    {
        _openedSeconds += Time.deltaTime;

        for (int i = 0; i < _contexts.Count; i++)
        {
            if (!_scene.IsMenuOpen)
            {
                _contexts[i].Tick(Time.unscaledDeltaTime);
            }

            TryStart(_contexts[i]);
        }

        if (_scene.IsVictoryHeld && !IsAnyRunning())
        {
            _scene.ReleaseVictory();
        }
    }
    #endregion

    /// <summary>
    /// 지금 화면에 나온 안내를 끝까지 건너뛴다. 나온 것이 없으면 아무것도 하지 않는다.
    /// </summary>
    public void SkipCurrent()
    {
        if (_shown == null || !_shown.IsRunning)
        {
            return;
        }

        _shown.IsSkipped = true;
        _shown.Cts.Cancel();
    }

    #region 화면 차례 (CGuideContext가 부름)
    public bool TryTakeScreen(CGuideContext context)
    {
        // 씬 전환 중에 게임을 멈추는 안내가 나오면 페이드도 멈춘다
        if (_shown != null || _openedSeconds < _startDelay || _scene.IsMenuOpen || CSceneFadeCover.IsFading)
        {
            return false;
        }

        // 데이터베이스 순서로 화면을 요청한 첫 안내만 받는다.
        for (int i = 0; i < _contexts.Count; i++)
        {
            CGuideContext waiting = _contexts[i];
            if (!waiting.IsWaitingForScreen || waiting.Cts == null || waiting.Cts.IsCancellationRequested)
            {
                continue;
            }

            if (waiting != context)
            {
                return false;
            }

            _shown = context;
            return true;
        }

        return false;
    }

    public void ReleaseScreen(CGuideContext context)
    {
        if (_shown == context)
        {
            _shown = null;
        }
    }
    #endregion

    #region 시작
    private void TryStart(CGuideContext context)
    {
        if (context.IsRunning || !CanShow(context.Guide))
        {
            return;
        }

        if (!context.Guide.StartConditions.IsMet(context))
        {
            context.IsArmed = true;
            return;
        }

        if (context.IsArmed)
        {
            RunAsync(context).Forget();
        }
    }

    // 조건을 보기 전에, 지금 나올 수 있는 안내인지
    private bool CanShow(CGuideData guide)
    {
        // 승리한 순간에는 승리 안내만, 그 밖에는 나머지만
        if (guide.IsForVictory != _scene.HasWon || CGuideRecord.HasSeenGuide(guide.Id))
        {
            return false;
        }

        if (guide.ShowMode != EGuideShowMode.UntilCleared || _scene.Combat == null)
        {
            return true;
        }

        CStageProgressManager progress = CStageProgressManager.Instance;
        return progress == null || !progress.IsFloorCleared(_scene.FloorIndex);
    }
    #endregion

    #region 진행
    private async UniTaskVoid RunAsync(CGuideContext context)
    {
        IReadOnlyList<CGuideStep> steps = context.Guide.Steps;
        context.Cts = new CancellationTokenSource();
        context.IsArmed = false;
        context.IsSkipped = false;
        using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource
        (
            context.Cts.Token,
            this.GetCancellationTokenOnDestroy()
        );
        CancellationToken token = linked.Token;

        try
        {
            for (context.StepIndex = 0; context.StepIndex < steps.Count; context.StepIndex++)
            {
                // 클래스가 사라진 단계는 비어 있다
                if (steps[context.StepIndex] == null)
                {
                    Debug.LogWarning("[GuidePlayer] 빈 단계를 건너뜁니다: " + context.Guide.name, context.Guide);
                    continue;
                }

                context.BeginWait();
                await steps[context.StepIndex].PlayAsync(context, token);
                token.ThrowIfCancellationRequested();
            }

            if (context.Guide.ShowMode == EGuideShowMode.Once)
            {
                CGuideRecord.MarkGuideSeen(context.Guide.Id);
            }
        }
        catch (OperationCanceledException)
        {
            if (context.IsSkipped)
            {
                CGuideRecord.MarkGuideSeen(context.Guide.Id);
                ApplySkipped(context, steps);
            }
        }
        finally
        {
            context.Restore();
            context.Cts.Dispose();
            context.Cts = null;
        }
    }

    // 멈춘 단계부터 끝까지, 건너뛰어도 꼭 해야 하는 일만
    private void ApplySkipped(CGuideContext context, IReadOnlyList<CGuideStep> steps)
    {
        for (int i = context.StepIndex; i < steps.Count; i++)
        {
            steps[i]?.ApplySkipped(context);
        }
    }

    private void CancelAll()
    {
        for (int i = 0; i < _contexts.Count; i++)
        {
            if (_contexts[i].IsRunning)
            {
                _contexts[i].Cts.Cancel();
            }
        }
    }

    private bool IsAnyRunning()
    {
        for (int i = 0; i < _contexts.Count; i++)
        {
            if (_contexts[i].IsRunning)
            {
                return true;
            }
        }

        return false;
    }
    #endregion

    #region 전투 알림
    private void HandleBattleStarted()
    {
        CancelAll();

        for (int i = 0; i < _contexts.Count; i++)
        {
            _contexts[i].IsArmed = true;
            _contexts[i].BeginWait();
        }
    }

    private void HandleBattleEnded()
    {
        CancelAll();

        if (_scene.HasWon && HasVictoryGuide())
        {
            _scene.HoldVictory();
        }
    }

    private bool HasVictoryGuide()
    {
        for (int i = 0; i < _contexts.Count; i++)
        {
            CGuideContext context = _contexts[i];

            if (CanShow(context.Guide) && context.Guide.StartConditions.IsMet(context))
            {
                return true;
            }
        }

        return false;
    }
    #endregion
}
