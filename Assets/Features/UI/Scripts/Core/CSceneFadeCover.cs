using UnityEngine;
using UnityEngine.SceneManagement;

#region 상세 설명
/*
씬 전환 페이드는 CSceneManager(SceneLoadManager 프리팹)의 자식 캔버스가 그린다.
그 캔버스의 순서가 UI 화면보다 낮으면 엘리베이터 창이나 메뉴 버튼이 검은 화면 위에 남는다.
그래서 씬이 열릴 때마다 페이드 캔버스를 찾아 맨 앞 순서로 올린다.

- 열려 있던 창은 여기서 닫지 않는다. 씬이 바뀌면 이전 씬의 창이 모두 사라지고, 그때 창마다 OnDisable에서 스스로 정리한다.
- 페이드가 시작되면(CSceneManager.IsSceneFadeOut) 떠나는 씬의 전투 키를 막는다. 막지 않으면 가려진 화면에서 배속이 바뀌고 저장된다.
  전투 입력 처리기는 씬과 함께 사라지므로 다시 풀지 않는다.
- CSceneManager는 페이드하는 동안에만 캔버스를 켠다. IsFading은 캔버스가 켜져 있는지를 본다.
- CSceneManager는 Awake에서 자신을 등록하므로 Start와 sceneLoaded에서 찾는다.
*/
#endregion
/// <summary>
/// 씬 전환 페이드가 모든 UI를 덮게 하고, 지금 페이드 중인지 알려 준다.
/// 사용 방법
///  - UISystems에 하나만 둔다. 씬이 바뀌어도 함께 유지된다.
///  - 페이드 중에 막을 동작이 있으면 CSceneFadeCover.IsFading을 확인한다. 페이드가 없는 씬에서는 항상 false이다.
///  - 새 화면 캔버스의 Sort Order는 _sortingOrder보다 작게 둔다.
/// </summary>
public class CSceneFadeCover : MonoBehaviour
{
    #region 인스펙터
    [Tooltip("페이드 캔버스의 순서. UI 화면 캔버스의 Sort Order보다 커야 한다")]
    [SerializeField] private int _sortingOrder = 100;
    #endregion

    #region 내부 변수
    private static Canvas _fadeCanvas;      // CSceneManager의 페이드 캔버스 (없으면 null)
    #endregion

    #region 프로퍼티
    public static bool IsFading => _fadeCanvas != null && _fadeCanvas.gameObject.activeInHierarchy;
    #endregion

    #region 이벤트 함수
    private void OnEnable()
    {
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private void Start()
    {
        ConnectSceneManager();
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;

        if (CSceneManager.Instance != null)
        {
            CSceneManager.Instance.IsSceneFadeOut -= HandleFadeOutStarted;
        }
    }
    #endregion

    // sceneLoaded 이벤트를 받았을 때
    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ConnectSceneManager();
    }

    // 화면이 어두워지기 시작했을 때
    private void HandleFadeOutStarted()
    {
        if (CCombatInputHandler.Instance != null)
        {
            CCombatInputHandler.Instance.AddInputBlock(this);
        }
    }

    /// <summary>
    /// 페이드 캔버스를 찾아 맨 앞 순서로 올리고 페이드 시작을 구독한다. 씬에 CSceneManager가 없으면 아무것도 하지 않는다.
    /// </summary>
    private void ConnectSceneManager()
    {
        if (CSceneManager.Instance == null)
        {
            return;
        }

        // 씬이 열릴 때마다 불리므로 중복 등록 방지
        CSceneManager.Instance.IsSceneFadeOut -= HandleFadeOutStarted;
        CSceneManager.Instance.IsSceneFadeOut += HandleFadeOutStarted;

        // 페이드 중이 아니면 캔버스가 꺼져 있어 꺼진 자식까지 찾음
        _fadeCanvas = CSceneManager.Instance.GetComponentInChildren<Canvas>(true);

        if (_fadeCanvas == null)
        {
            Debug.LogWarning("[SceneFadeCover] CSceneManager에 페이드 캔버스가 없습니다.", this);
            return;
        }

        _fadeCanvas.sortingOrder = _sortingOrder;
    }
}
