using System;
using System.Threading;
using UnityEngine;
using Cysharp.Threading.Tasks;

#region 상세 설명
/*
[멈춤을 켜면]
게임이 멈추고 화면이 어두워지며, 가리키는 것만 밝게 남아 그것만 누를 수 있다. 끝 조건이 맞을 때까지 닫히지 않는다.
확인 입력으로도 누르기를 켜면 키보드와 패드의 확인 입력이 가리키는 것을 대신 누른다.
실제 키를 익혀야 하는 단계(스킬 사용 등)에서는 끈다.

[멈춤을 끄면]
게임은 그대로 진행되고 위쪽에 말풍선만 뜬다. 누를 수 없고 끝 조건이 맞으면 사라진다. 보통 시간 조건을 넣는다.

- 다른 안내가 화면을 쓰고 있으면 차례를 기다린다. 기다리는 한도를 넘기면 이 단계를 건너뛴다. (늦게 나오면 뜻이 없는 경고용)
- 가리킬 대상이 정해진 시간 안에 보이지 않으면 경고를 남기고 이 단계를 건너뛴다.
*/
#endregion
/// <summary>
/// 말풍선을 띄우고 끝 조건이 맞을 때까지 기다린다. 버튼, 구역, 적을 가리킬 수 있다.
/// </summary>
[Serializable]
public class CGuideBubbleStep : CGuideStep
{
    #region 상수
    // 화면이 바뀌는 동안 가리킬 대상이 나타나기를 기다리는 시간(초)
    private const float TargetWaitSeconds = 5f;
    #endregion

    #region 인스펙터
    [SerializeField] private CSpeakerData _speaker;
    [SerializeField] private ESpeakerExpression _expression;
    [SerializeField, TextArea(1, 2)] private string _text;

    [Header("가리키는 것")]
    [SerializeField] private CGuideTargetData _target;
    [Tooltip("켜면 이름표 대신 가장 가까운 적을 가리킨다")]
    [SerializeField] private bool _pointsAtEnemy;
    [Tooltip("켜면 확인 입력으로도 가리키는 것을 누를 수 있다")]
    [SerializeField] private bool _canConfirm = true;
    [Tooltip("가리키는 것을 대신 누를 키. 없으면 비운다. 예: Gameplay/Speed")]
    [SerializeField] private string _extraAction;

    [Header("보이는 방식")]
    [SerializeField] private bool _isPausing = true;
    [Tooltip("화면 가운데에서 옆으로 옮길 거리")]
    [SerializeField] private float _offsetX;
    [Tooltip("기본 자리에서 아래로 내릴 거리")]
    [SerializeField] private float _offsetY;
    [Tooltip("다른 안내가 끝나기를 기다리는 한도(초). 0이면 계속 기다린다")]
    [SerializeField] private float _waitLimit;

    [SerializeField] private CGuideConditionList _endConditions = new CGuideConditionList();
    #endregion

    #region 프로퍼티
    public override string MenuName => "말풍선";
    public CSpeakerData Speaker => _speaker;
    public ESpeakerExpression Expression => _expression;
    public string Text => _text;
    public CGuideTargetData Target => _target;
    public bool PointsAtEnemy => _pointsAtEnemy;
    public bool CanConfirm => _canConfirm;
    public string ExtraAction => _extraAction;
    public bool IsPausing => _isPausing;
    public Vector2 Offset => new Vector2(_offsetX, -_offsetY);
    private bool HasTarget => _pointsAtEnemy || _target != null;
    #endregion

    public override async UniTask PlayAsync(CGuideContext context, CancellationToken token)
    {
        if (!await context.TakeScreenAsync(_waitLimit, token))
        {
            return;
        }

        try
        {
            if (_isPausing && HasTarget && !await WaitTargetAsync(context, token))
            {
                Debug.LogWarning("[GuideBubbleStep] 가리킬 대상이 없어 건너뜁니다: " + context.Guide.name, context.Guide);
                return;
            }

            context.BeginWait();
            context.Views.Bubble.Open(this, context);

            while (!IsDone(context))
            {
                await UniTask.Yield(PlayerLoopTiming.Update, token);
            }
        }
        finally
        {
            context.Views.Bubble.Close();
            context.ReleaseScreen();
        }
    }

    private bool IsDone(CGuideContext context)
    {
        // 자동 넘기기를 켜 두면 기다리지 않고 지나감
        if (_isPausing && context.IsAutoAdvance && context.WaitSeconds >= context.Views.Bubble.AutoSeconds)
        {
            return true;
        }

        return _endConditions.IsMet(context);
    }

    // 가리킬 대상이 보이고 누를 수 있을 때까지 기다린다. 끝내 없으면 false
    private async UniTask<bool> WaitTargetAsync(CGuideContext context, CancellationToken token)
    {
        context.BeginWait();

        while (!IsTargetReady(context))
        {
            if (context.WaitSeconds >= TargetWaitSeconds)
            {
                return false;
            }

            await UniTask.Yield(PlayerLoopTiming.Update, token);
        }

        return true;
    }

    private bool IsTargetReady(CGuideContext context)
    {
        if (_pointsAtEnemy)
        {
            return context.Scene.FindVisibleEnemy() != null;
        }

        CGuideTarget target = CGuideTargetList.Find(_target);

        if (target == null)
        {
            return false;
        }

        target.Reveal();
        return target.CanPress;
    }
}
