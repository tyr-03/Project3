using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using Cysharp.Threading.Tasks;

#region 상세 설명
/*
안내 에셋은 여러 번 다시 쓰이므로 진행 중에 바뀌는 값은 에셋이 아니라 여기에 둔다. 안내마다 하나씩 있다.
- 기다린 시간과 스킬 횟수는 단계가 시작될 때(BeginWait)부터 센다. 그래서 같은 조건을 여러 단계에 써도 섞이지 않는다.
- 감춘 버튼과 고정한 소환 배너는 여기서 기억하고, 안내가 어떻게 끝나든 Restore에서 되돌린다.
*/
#endregion
/// <summary>
/// 안내 하나의 진행 상태. 조건과 단계가 이것을 받아 값을 읽고 화면을 쓴다.
/// 사용 방법
///  - 조건은 Scene(전투 상황), WaitSeconds, WaitSkillCount를 읽는다.
///  - 화면을 띄우는 단계는 TakeScreenAsync로 차례를 받고, 끝나면 ReleaseScreen을 부른다.
/// </summary>
public class CGuideContext
{
    #region 내부 변수
    private readonly CGuidePlayer _player;
    private readonly List<CGuideTarget> _hiddenTargets = new List<CGuideTarget>();
    private int _skillCountAtWait;
    private bool _hasSummonLock;        // 이 안내가 소환 배너를 고정했는지
    #endregion

    #region 프로퍼티
    public CGuideData Guide { get; }
    public CGuideSceneLink Scene { get; }
    public CGuideViews Views { get; }
    // 자동 넘기기를 켠 전투인지
    public bool IsAutoAdvance => Guide.Place == EGuidePlace.Combat && CCombatSettings.GuideAutoAdvance;

    // 기다리기 시작한 뒤 지난 시간(초), 시작한 시각, 그 뒤 스킬을 쓴 횟수
    public float WaitSeconds { get; private set; }
    public float WaitStartTime { get; private set; }
    public int WaitSkillCount => Scene.SkillCount - _skillCountAtWait;

    // 진행 담당(CGuidePlayer)이 쓰는 값
    public CancellationTokenSource Cts { get; set; }    // 진행 중이 아니면 null
    public bool IsRunning => Cts != null;
    public bool IsWaitingForScreen { get; private set; }
    public bool IsSkipped { get; set; }
    // 다시 시작할 수 있는지. 시작하면 꺼지고, 새 전투가 시작되거나 조건이 한 번 어긋나면 켜진다
    public bool IsArmed { get; set; } = true;
    public int StepIndex { get; set; }
    #endregion

    public CGuideContext(CGuideData guide, CGuidePlayer player, CGuideSceneLink scene, CGuideViews views)
    {
        Guide = guide;
        _player = player;
        Scene = scene;
        Views = views;
    }

    /// <summary>
    /// 기다린 시간과 스킬 횟수를 처음부터 다시 센다.
    /// </summary>
    public void BeginWait()
    {
        WaitSeconds = 0f;
        WaitStartTime = Time.unscaledTime;
        _skillCountAtWait = Scene.SkillCount;
    }

    // 진행 담당이 매 프레임 부른다. 일시정지 메뉴가 열린 동안은 부르지 않는다
    public void Tick(float deltaTime)
    {
        WaitSeconds += deltaTime;
    }

    /// <summary>
    /// 화면을 쓸 차례를 기다린다. 한 번에 안내 하나만 화면에 나온다.
    /// </summary>
    /// <param name="limit">기다리는 한도(초). 0이면 계속 기다린다</param>
    /// <param name="token">취소 토큰</param>
    /// <returns>차례를 받았으면 true, 한도를 넘겼으면 false</returns>
    public async UniTask<bool> TakeScreenAsync(float limit, CancellationToken token)
    {
        BeginWait();

        IsWaitingForScreen = true;
        try
        {
            // 이번 프레임의 시작 조건과 대기 조건을 모두 확인한 다음 화면 차례를 정한다.
            await UniTask.Yield(PlayerLoopTiming.PreLateUpdate, token);

            while (!_player.TryTakeScreen(this))
            {
                if (limit > 0f && WaitSeconds >= limit)
                {
                    return false;
                }

                await UniTask.Yield(PlayerLoopTiming.PreLateUpdate, token);
            }

            BeginWait();
            return true;
        }
        finally
        {
            IsWaitingForScreen = false;
        }
    }

    public void ReleaseScreen()
    {
        _player.ReleaseScreen(this);
    }

    /// <summary>
    /// 이름표가 붙은 버튼을 감추거나 다시 보인다.
    /// </summary>
    public void SetTargetVisible(CGuideTargetData data, bool isVisible)
    {
        CGuideTarget target = CGuideTargetList.Find(data);

        if (target == null)
        {
            Debug.LogWarning("[GuideContext] 감추거나 보일 대상이 없습니다: " + Guide.name, Guide);
            return;
        }

        target.SetHidden(!isVisible);

        if (isVisible)
        {
            _hiddenTargets.Remove(target);
        }
        else if (!_hiddenTargets.Contains(target))
        {
            _hiddenTargets.Add(target);
        }
    }

    /// <summary>
    /// 소환 화면을 배너 하나로 고정한다. 안내가 끝나면 풀린다.
    /// </summary>
    public void LockSummon(int bannerIndex)
    {
        _hasSummonLock = true;
        Scene.LockSummon(bannerIndex);
    }

    /// <summary>
    /// 이 안내가 바꿔 둔 것을 되돌린다. (안내가 끝나거나 취소될 때)
    /// </summary>
    public void Restore()
    {
        for (int i = 0; i < _hiddenTargets.Count; i++)
        {
            if (_hiddenTargets[i] != null)
            {
                _hiddenTargets[i].SetHidden(false);
            }
        }

        _hiddenTargets.Clear();

        if (_hasSummonLock)
        {
            _hasSummonLock = false;
            Scene.UnlockSummon();
        }
    }
}
