using System.Collections;
using UnityEngine;

#region 상세 설명
/*
- 배너 표시(Show)는 완성되어 있다. 언제 보여 줄지는 전투 담당의 웨이브 시작 이벤트를 받아야 한다.
TODO: [요청 · 전투 담당 · CCombatManager.cs] 웨이브(호드) 시작 이벤트
      예: public event Action OnHordeStarted;  → 호드가 시작될 때 OnHordeStarted?.Invoke();
      연결: 아래 OnEnable / OnDisable의 TODO 자리
*/
#endregion
/// <summary>
/// 웨이브가 시작될 때 화면 가운데 위에 "WAVE 접근" 배너를 잠깐 보여 준다.
/// 사용 방법
///  - CombatHUD 프리팹에 있다. 배너를 띄우려면 Show()를 부른다. (웨이브 시작 이벤트가 생기면 자동 연결, 위 TODO)
/// </summary>
public class CWaveBanner : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private CCombatManager _combatManager;
    [SerializeField] private CanvasGroup _banner;   // alpha로 나타나고 사라지게 한다

    [SerializeField] private float _showTime = 2.5f;    // 완전히 보인 상태로 머무는 시간(초)
    [SerializeField] private float _fadeTime = 0.3f;    // 나타나기·사라지기에 걸리는 시간(초)
    #endregion

    #region 내부 변수
    // 멈출 때 필요해서 저장
    private Coroutine _showRoutine;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_combatManager == null || _banner == null)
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
        // TODO: _combatManager.OnHordeStarted += Show;
    }

    private void OnDisable()
    {
        // TODO: _combatManager.OnHordeStarted -= Show;
        // 꺼지면 코루틴도 멈추므로 반쯤 보인 채 남지 않게 숨김
        HideImmediate();
    }
    #endregion

    /// <summary>
    /// 배너를 보여 주고 _showTime 뒤에 사라지게 한다.
    /// </summary>
    public void Show()
    {
        // 보여 주는 중에 또 불리면 처음부터 다시
        if (_showRoutine != null)
        {
            StopCoroutine(_showRoutine);
        }

        Debug.Log("[WaveBanner] 웨이브 시작 배너 표시");
        _showRoutine = StartCoroutine(ShowRoutine());
    }

    /// <summary>
    /// 나타나기 → 머무르기 → 사라지기
    /// </summary>
    private IEnumerator ShowRoutine()
    {
        _banner.gameObject.SetActive(true);
        yield return Fade(0.0f, 1.0f);
        yield return new WaitForSeconds(_showTime);
        yield return Fade(1.0f, 0.0f);

        HideImmediate();
    }

    /// <summary>
    /// _fadeTime 동안 alpha를 from에서 to로 바꾼다.
    /// </summary>
    private IEnumerator Fade(float from, float to)
    {
        float time = 0.0f;

        while (time < _fadeTime)
        {
            time += Time.deltaTime;
            _banner.alpha = Mathf.Lerp(from, to, time / _fadeTime);
            yield return null;
        }

        // 마지막에 목표 값으로 확실히 맞춤
        _banner.alpha = to;
    }

    /// <summary>
    /// 배너를 바로 숨기고 코루틴 기록을 지운다.
    /// </summary>
    private void HideImmediate()
    {
        _showRoutine = null;
        _banner.alpha = 0.0f;
        _banner.gameObject.SetActive(false);
    }

    // 인스펙터 ⋮ 메뉴에서 바로 확인 (에디터 전용)
#if UNITY_EDITOR
    [ContextMenu("배너 테스트")]
    private void TestShow()
    {
        Show();
    }
#endif
}
