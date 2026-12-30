using System.Collections;
using UnityEngine;
using TMPro;

#region 상세 설명
/*
- 켜질 때와 Start에서 현재 값을 그리고, 재화가 바뀔 때마다 다시 그린다.
- 재화 변경 신호는 CCurrencyManager.OnSaveRequested를 쓴다. 재화 값이 실제로 바뀔 때마다 불리는 이벤트다.
  저장 파일을 불러올 때는 불리지 않는다. 불러오기는 재화 저장 컨트롤러의 Start에서 하고 Start끼리는 순서가 정해져 있지 않아,
  Start에서 한 번 그리고 한 프레임 뒤에 한 번 더 그린다.
- 재화 매니저가 이 컴포넌트보다 늦게 생기면 OnEnable에서 구독하지 못하므로 Start에서 한 번 더 구독한다.
- 전투 중 얻은 골드는 전투 중에는 물질에 더해지지 않는다. 클리어, 패배, 후퇴 때 CCurrencyControllerStage가
  그 층에서 모은 골드를 한 번에 물질에 더하고 저장한다. (전투 중 게임을 끄면 그 층의 골드는 들어가지 않는다)
*/
#endregion
/// <summary>
/// 재화 표시(복제 물질, 복제 코어). CCurrencyManager.Instance의 값을 읽어 그린다.
/// 사용 방법
///  - CombatHUD(왼쪽 위)와 UICampHub(오른쪽 위) 프리팹에 있고 글자 두 개만 연결한다.
///  - 재화가 바뀌면 스스로 다시 그린다. 다른 코드에서 부를 것은 없다.
/// </summary>
public class CCurrencyView : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private TMP_Text _materialLabel;   // 복제 물질
    [SerializeField] private TMP_Text _coreLabel;       // 복제 코어
    #endregion

    #region 내부 변수
    // 화면에 보여 주는 값 (-1로 시작해 첫 Refresh에서 반드시 그림)
    private int _shownMaterial = -1;
    private int _shownCore = -1;
    private CCurrencyManager _subscribed;   // 구독 중인 재화 매니저 (중복 구독 방지)
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_materialLabel == null || _coreLabel == null)
        {
            Debug.LogError("[CurrencyView] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion
    }

    private void OnEnable()
    {
        Subscribe();
        Refresh();
    }

    // 코루틴 Start: 한 번 그리고, 모든 Start가 끝난 다음 프레임에 다시 그린다.
    private IEnumerator Start()
    {
        Subscribe();
        Refresh();

        yield return null;

        Subscribe();
        Refresh();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }
    #endregion

    private void Subscribe()
    {
        CCurrencyManager manager = CCurrencyManager.Instance;

        if (manager == null || manager == _subscribed)
        {
            return;
        }

        Unsubscribe();
        manager.OnSaveRequested += HandleCurrencyChanged;
        _subscribed = manager;
    }

    private void Unsubscribe()
    {
        if (_subscribed == null)
        {
            return;
        }

        _subscribed.OnSaveRequested -= HandleCurrencyChanged;
        _subscribed = null;
    }

    private void HandleCurrencyChanged()
    {
        Refresh();
    }

    /// <summary>
    /// 재화 값을 읽어 바뀐 것만 글자를 다시 쓴다.
    /// </summary>
    private void Refresh()
    {
        CCurrencyManager manager = CCurrencyManager.Instance;

        // 재화 매니저가 준비되지 않았으면 건너뜀
        if (manager == null || manager.Container == null)
        {
            return;
        }

        int material = manager.Container.RepliMaterial;
        int core = manager.Container.RepliCore;

        if (material != _shownMaterial)
        {
            _shownMaterial = material;
            // "N0": 천 단위 쉼표 (12345 → "12,345")
            _materialLabel.text = material.ToString("N0");
        }

        if (core != _shownCore)
        {
            _shownCore = core;
            _coreLabel.text = core.ToString("N0");
        }
    }
}
