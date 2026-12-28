using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using Cysharp.Threading.Tasks;

/// <summary>
/// 10회 소환의 카드가 자리에 튀어나오는 연출. 카드마다 시작 시각을 기억해 두고 같은 시계로 움직인다.
/// 사용 방법
///  - CGachaResultPanel이 Prepare로 준비하고, 카드 차례가 오면 Pop을 부른다.
///  - 시계는 Tick이 돌린다. WaitAsync로 기다리는 동안에는 스스로 돌고, 다른 연출 중에는 그 연출이 매 프레임 Tick을 부른다.
/// </summary>
public class CGachaCardReveal
{
    #region 상수
    private const float CardPopTime = 0.195f;
    private const float Waiting = -1f;      // 아직 차례가 오지 않은 카드
    #endregion

    #region 내부 변수
    private readonly List<CanvasGroup> _groups = new List<CanvasGroup>();
    private float[] _popStart;      // 카드마다 튀어나오기 시작한 시각
    private int _count;
    private float _clock;
    #endregion

    #region 프로퍼티
    // Prepare부터 흐른 시간(초)
    public float Clock => _clock;
    #endregion

    /// <summary>
    /// 앞에서부터 count장을 투명하게 켜 둔다. (격자 자리가 밀리지 않게 처음부터 켬)
    /// </summary>
    public void Prepare(List<CGachaCard> cards, int count)
    {
        _count = count;
        _clock = 0f;
        _popStart = new float[count];
        _groups.Clear();

        for (int i = 0; i < count; i++)
        {
            CanvasGroup group = CUICanvasGroup.GetOrAdd(cards[i].gameObject);
            group.gameObject.SetActive(true);
            group.alpha = 0f;
            _groups.Add(group);
            _popStart[i] = Waiting;
        }
    }

    /// <summary>
    /// 이 카드를 지금부터 튀어나오게 한다.
    /// </summary>
    public void Pop(int index)
    {
        _popStart[index] = _clock;
    }

    /// <summary>
    /// 시계를 한 프레임 돌리고 들어가는 중인 카드의 모양을 맞춘다.
    /// </summary>
    public void Tick()
    {
        _clock += Time.unscaledDeltaTime;

        for (int i = 0; i < _count; i++)
        {
            if (_popStart[i] < 0f)
            {
                continue;
            }

            float t = (_clock - _popStart[i]) / CardPopTime;
            _groups[i].alpha = Mathf.Clamp01(t / 0.5f);
            _groups[i].transform.localScale = Vector3.one * PopScale(t);
        }
    }

    public async UniTask WaitAsync(float seconds, CancellationToken token)
    {
        float end = _clock + seconds;

        while (_clock < end)
        {
            await UniTask.Yield(PlayerLoopTiming.Update, token);
            Tick();
        }
    }

    /// <summary>
    /// 모든 카드를 끝 모습으로 보여 준다.
    /// </summary>
    public void Finish()
    {
        for (int i = 0; i < _count; i++)
        {
            _groups[i].alpha = 1f;
            _groups[i].transform.localScale = Vector3.one;
        }
    }
    // 카드 등장 크기:1.23 → 0.96 → 1.018 → 1
    private static float PopScale(float t)
    {
        if (t <= 0f)
        {
            return 1.23f;
        }

        if (t < 0.5f)
        {
            return Mathf.Lerp(1.23f, 0.96f, t / 0.5f);
        }

        if (t < 0.78f)
        {
            return Mathf.Lerp(0.96f, 1.018f, (t - 0.5f) / 0.28f);
        }

        if (t < 1f)
        {
            return Mathf.Lerp(1.018f, 1f, (t - 0.78f) / 0.22f);
        }

        return 1f;
    }
}
