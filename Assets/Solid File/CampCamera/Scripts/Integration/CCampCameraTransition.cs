using System;
using System.Threading;
using UnityEngine;
using UnityEngine.EventSystems;
using Cysharp.Threading.Tasks;

/// <summary>
/// 캠프 시설의 진입, 복귀와 구역 탭 전환을 한 번에 하나씩 실행한다.
/// </summary>
public class CCampCameraTransition : MonoBehaviour, IBackHandler
{
    [Serializable]
    private class Route
    {
        public CCampSlot slot;
        public CCampCameraMotion.View view;
    }

    #region 인스펙터
    [SerializeField] private CCampCameraMotion _motion;
    [SerializeField] private Route[] _routes;
    #endregion

    #region 내부 변수
    private const float Duration = 0.7f;
    private const float FadeTime = 0.15f;
    private const float DarkTime = 0.09f;
    private const float RestoreTime = 0.13f;

    private CancellationTokenSource _cts;
    private CanvasGroup _content;
    private CanvasGroup _hub;
    private CanvasGroup _screen;
    private CanvasGroup _cover;
    private CCampCameraMotion.View _view;
    #endregion

    public bool IsMoving => _cts != null;

    private void OnDisable()
    {
        Cancel();
    }

    public bool HandleBack()
    {
        return IsMoving;
    }

    private CCampCameraMotion.View FindView(CCampSlot slot)
    {
        if (slot == null || _routes == null)
        {
            return null;
        }

        foreach (Route route in _routes)
        {
            if (route != null && route.slot == slot)
            {
                return route.view;
            }
        }

        return null;
    }

    public bool TryPlay
    (
        CCampSlot slot,
        bool isEntering,
        CanvasGroup hub,
        CanvasGroup content,
        CanvasGroup screen,
        Action onComplete
    )
    {
        if (hub == null || !Begin(slot, content))
        {
            return false;
        }

        _hub = hub;
        _screen = screen != null ? screen : content;
        PlayAsync(isEntering, null, onComplete, _cts).Forget();
        return true;
    }

    public bool TryChangeZone
    (
        CCampSlot slot,
        CanvasGroup content,
        CanvasGroup cover,
        Action changeZone,
        Action onComplete
    )
    {
        if (cover == null || !Begin(slot, content))
        {
            return false;
        }

        _cover = cover;
        PlayAsync(false, changeZone, onComplete, _cts).Forget();
        return true;
    }

    private bool Begin(CCampSlot slot, CanvasGroup content)
    {
        if (IsMoving || !isActiveAndEnabled || _motion == null || !_motion.isActiveAndEnabled || content == null)
        {
            return false;
        }

        _view = FindView(slot);
        if (_view == null)
        {
            return false;
        }

        _content = content;
        _cts = new CancellationTokenSource();
        CBackKeyStack.Push(this);

        // 루트 Image는 뒤쪽 클릭을 계속 막고 자식만 입력에서 제외한다.
        _content.interactable = false;
        _content.blocksRaycasts = false;
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

        return true;
    }

    private async UniTask PlayAsync
    (
        bool isEntering,
        Action changeZone,
        Action onComplete,
        CancellationTokenSource source
    )
    {
        using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource
        (
            source.Token,
            this.GetCancellationTokenOnDestroy()
        );

        try
        {
            if (changeZone != null)
            {
                await ChangeZoneAsync(changeZone, linked.Token);
            }
            else
            {
                float elapsed = 0f;
                Apply(isEntering ? 0f : Duration);
                while (elapsed < Duration)
                {
                    await UniTask.NextFrame(cancellationToken: linked.Token);
                    linked.Token.ThrowIfCancellationRequested();
                    elapsed = Mathf.Min(Duration, elapsed + Time.unscaledDeltaTime);
                    Apply(isEntering ? elapsed : Duration - elapsed);
                }
            }
        }
        catch (OperationCanceledException)
        {
            return;
        }
        finally
        {
            if (_cts == source)
            {
                Release();
            }
            source.Dispose();
        }

        onComplete?.Invoke();
    }

    private async UniTask ChangeZoneAsync(Action changeZone, CancellationToken token)
    {
        float elapsed = 0f;
        bool changed = false;
        while (elapsed < DarkTime + RestoreTime)
        {
            await UniTask.NextFrame(cancellationToken: token);
            token.ThrowIfCancellationRequested();
            elapsed += Time.unscaledDeltaTime;
            if (elapsed < DarkTime)
            {
                _cover.alpha = elapsed / DarkTime;
            }
            else if (!changed)
            {
                // 프레임이 교체 시각을 지나더라도 한 번은 완전히 가린다.
                _cover.alpha = 1f;
                changed = true;
                _motion.SetProgress(_view, 1f);
                changeZone();
            }
            else
            {
                _cover.alpha = Mathf.Clamp01(1f - (elapsed - DarkTime) / RestoreTime);
            }
        }
    }

    private void Apply(float time)
    {
        _motion.SetProgress(_view, time / Duration);
        _hub.alpha = Mathf.Clamp01(1f - time / FadeTime);
        _screen.alpha = Mathf.Clamp01(1f - (Duration - time) / FadeTime);
    }

    public void Cancel()
    {
        if (_cts != null)
        {
            _cts.Cancel();
            Release();
        }

        if (_screen != null)
        {
            _screen.alpha = 1f;
        }

        if (_motion != null && _view != null)
        {
            _motion.SetProgress(_view, 0f);
        }
    }

    private void Release()
    {
        CBackKeyStack.Remove(this);
        _cts = null;
        if (_cover != null)
        {
            _cover.alpha = 0f;
            _cover = null;
        }
        if (_content != null)
        {
            _content.interactable = true;
            _content.blocksRaycasts = true;
        }
    }
}
