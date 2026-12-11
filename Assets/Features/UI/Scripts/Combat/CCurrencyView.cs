using TMPro;
using UnityEngine;

#region 상세 설명
/*
- 켜질 때 현재 값을 한 번 그린다. 값이 바뀔 때 다시 그리려면 재화 담당의 변경 이벤트가 필요하다.
TODO: [요청 · 재화 담당 · CCurrencyManager.cs] 재화 변경 이벤트
      예: public event Action OnCurrencyChanged;  → 재화 값이 바뀔 때 OnCurrencyChanged?.Invoke();
      연결: 아래 OnEnable / OnDisable의 TODO 자리
TODO: [확인 · 전투·재화 담당] 전투 중 얻은 골드가 복제 물질에 언제 더해지는지
*/
#endregion
/// <summary>
/// 전투 HUD 왼쪽 위 재화 표시(복제 물질, 복제 코어). CCurrencyManager.Instance의 값을 읽어 그린다.
/// 사용 방법
///  - CombatHUD 프리팹에 있고 글자 두 개만 연결한다. 다른 코드에서 부를 것은 없다.
///  - 지금은 켜질 때만 갱신된다. (재화 변경 이벤트가 생기면 자동 갱신, 위 TODO)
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
        Refresh();
        // TODO: CCurrencyManager.Instance.OnCurrencyChanged += Refresh;
    }

    private void OnDisable()
    {
        // TODO: CCurrencyManager.Instance.OnCurrencyChanged -= Refresh;
    }
    #endregion

    /// <summary>
    /// 재화 값을 읽어 바뀐 것만 글자를 다시 쓴다.
    /// </summary>
    private void Refresh()
    {
        var manager = CCurrencyManager.Instance;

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
