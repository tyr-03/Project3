using System;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Cysharp.Threading.Tasks;

#region 상세 설명
/*
[큰 화면 공개 연출]
뒤 등급 글자가 한 자씩 찍힘(S → SS → SSR) → 그림이 내려앉고 뒤 글자가 흐려짐 → 등급, 이름, NEW가 나타남

- 1회 SR, SSR과 10회의 신규, SR 이상이 같은 연출을 쓴다.
- 게임이 멈춰 있어도 움직이도록 unscaled 시간을 쓴다.
- 중간에 멈추는 쪽은 토큰을 끊은 뒤 Finish로 끝 모습을 맞춘다.
*/
#endregion
/// <summary>
/// 소환 결과 하나를 크게 보여 주는 연출. 등급 글자, 그림, 정보의 모양을 시간에 맞춰 바꾼다.
/// 사용 방법
///  - CGachaResultPanel이 만들고, 그림과 글자를 채운 뒤 PlayAsync를 부른다.
/// </summary>
public class CGachaSpotReveal
{
    #region 상수
    public const float LetterGap = 0.165f;          // 글자 사이 간격
    private const float LetterTime = 0.124f;        // 글자 하나가 찍히는 시간
    private const float MarkFadeTime = 0.13f;       // 뒤 글자가 흐려지는 시간
    private const float LandLead = 0.045f;          // 그림은 hit보다 조금 먼저
    private const float LandTime = 0.18f;
    private const float InfoFadeTime = 0.115f;
    private const float MarkStartAlpha = 0.94f;
    #endregion

    #region 내부 변수
    private readonly TMP_Text _mark;        // 그림 뒤 큰 등급 글자
    private readonly float _markAlpha;      // 뒤 등급 글자의 원래 투명도
    private Image _art;                     // 연출 중인 그림 (연출이 없으면 null)
    private CanvasGroup[] _infos;           // 연출 중인 정보
    #endregion

    public CGachaSpotReveal(TMP_Text mark)
    {
        _mark = mark;
        _markAlpha = mark.color.a;
    }

    /// <summary>
    /// 연출을 보여 준다. 끝나면 끝 모습으로 맞춘다.
    /// </summary>
    /// <param name="art">내려앉을 그림</param>
    /// <param name="infos">나중에 나타날 정보</param>
    /// <param name="hit">글자가 다 나온 뒤 그림과 정보가 들어오는 시각(초)</param>
    /// <param name="isSkipped">true를 주면 바로 끝 모습으로 건너뛴다. 건너뛸 수 없으면 null</param>
    /// <param name="onFrame">한 프레임이 지날 때마다 할 일. 없으면 null</param>
    /// <param name="token">연출을 끊는 토큰</param>
    public async UniTask PlayAsync(Image art, CanvasGroup[] infos, float hit, Func<bool> isSkipped, Action onFrame, CancellationToken token)
    {
        _art = art;
        _infos = infos;

        Color startColor = _mark.color;
        startColor.a = MarkStartAlpha;
        Color artColor = art.color;
        artColor.a = 0f;

        SetInfoAlpha(0f);
        art.color = artColor;
        _mark.color = startColor;
        _mark.ForceMeshUpdate();

        TMP_TextInfo info = _mark.textInfo;
        TMP_MeshInfo[] source = info.CopyMeshInfoVertexData();
        int letters = info.characterCount;
        float end = hit + Mathf.Max(MarkFadeTime, InfoFadeTime, LandTime - LandLead);
        float time = 0f;

        while (time < end)
        {
            // 글자 색을 바꾸면 TMP가 모양을 다시 만들어 크기 조절이 풀리므로 꼭짓점 알파로 흐린다
            float fade = Mathf.Clamp01((time - hit) / MarkFadeTime);
            DrawLetters(info, source, letters, time, Mathf.Lerp(startColor.a, _markAlpha, fade));

            float land = (time - (hit - LandLead)) / LandTime;
            artColor.a = Mathf.Clamp01(land / 0.25f);
            art.color = artColor;
            art.rectTransform.localScale = Vector3.one * LandScale(land);

            SetInfoAlpha(Mathf.Clamp01((time - hit) / InfoFadeTime));

            if (isSkipped != null && isSkipped())
            {
                break;
            }

            await UniTask.Yield(PlayerLoopTiming.Update, token);
            time += Time.unscaledDeltaTime;
            onFrame?.Invoke();
        }

        Finish();
    }

    /// <summary>
    /// 끝 모습으로 맞춘다. 연출 중이 아니면 아무것도 하지 않는다.
    /// </summary>
    public void Finish()
    {
        if (_art == null)
        {
            return;
        }

        Color markColor = _mark.color;
        markColor.a = _markAlpha;
        _mark.color = markColor;
        _mark.ForceMeshUpdate();

        Color artColor = _art.color;
        artColor.a = 1f;
        _art.color = artColor;
        _art.rectTransform.localScale = Vector3.one;
        _art = null;
        SetInfoAlpha(1f);
    }

    private void SetInfoAlpha(float alpha)
    {
        for (int i = 0; i < _infos.Length; i++)
        {
            if (_infos[i] != null)
            {
                _infos[i].alpha = alpha;
            }
        }
    }
    // 글자마다 시간차를 두고 크게 → 작게 튕기며 찍힌다
    private void DrawLetters(TMP_TextInfo info, TMP_MeshInfo[] source, int letters, float time, float markAlpha)
    {
        for (int i = 0; i < letters; i++)
        {
            TMP_CharacterInfo character = info.characterInfo[i];
            if (!character.isVisible)
            {
                continue;
            }

            float t = (time - i * LetterGap) / LetterTime;
            float scale = PunchScale(t);
            byte alpha = (byte)(t <= 0f ? 0 : Mathf.RoundToInt(markAlpha * 255f));

            int material = character.materialReferenceIndex;
            int vertex = character.vertexIndex;
            Vector3[] from = source[material].vertices;
            Vector3[] to = info.meshInfo[material].vertices;
            Color32[] colors = info.meshInfo[material].colors32;
            Vector3 center = (from[vertex] + from[vertex + 2]) * 0.5f;

            for (int k = 0; k < 4; k++)
            {
                to[vertex + k] = center + (from[vertex + k] - center) * scale;
                colors[vertex + k].a = alpha;
            }
        }

        _mark.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
    }

    private static float PunchScale(float t)
    {
        if (t <= 0f)
        {
            return 1.48f;
        }

        if (t < 0.2f)
        {
            return Mathf.Lerp(1.48f, 1.29f, t / 0.2f);
        }

        if (t < 0.46f)
        {
            return Mathf.Lerp(1.29f, 0.94f, (t - 0.2f) / 0.26f);
        }

        if (t < 0.72f)
        {
            return Mathf.Lerp(0.94f, 1.028f, (t - 0.46f) / 0.26f);
        }

        if (t < 1f)
        {
            return Mathf.Lerp(1.028f, 1f, (t - 0.72f) / 0.28f);
        }

        return 1f;
    }

    // 그림이 살짝 크게 들어와 내려앉는다
    private static float LandScale(float t)
    {
        if (t <= 0f)
        {
            return 1.18f;
        }

        if (t < 0.25f)
        {
            return Mathf.Lerp(1.18f, 1.09f, t / 0.25f);
        }

        if (t < 0.46f)
        {
            return Mathf.Lerp(1.09f, 0.986f, (t - 0.25f) / 0.21f);
        }

        if (t < 0.73f)
        {
            return Mathf.Lerp(0.986f, 1.008f, (t - 0.46f) / 0.27f);
        }

        if (t < 1f)
        {
            return Mathf.Lerp(1.008f, 1f, (t - 0.73f) / 0.27f);
        }

        return 1f;
    }
}
