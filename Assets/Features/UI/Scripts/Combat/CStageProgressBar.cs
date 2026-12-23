using UnityEngine;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
- 진행도는 CCombatManager.OnProgressChanged를 받아 그린다.
- 끝 구간(웨이브 구간)은 스테이지 데이터의 HordeTriggerProgress부터 끝까지 _waveZone으로 표시한다.
- 층 정보는 진행도 알림을 받을 때 CCombatManager.CurrentStage가 바뀌었는지 보고 다시 그린다.
  (스테이지 시작 이벤트는 없지만 StartStage가 마지막에 진행도 0을 알려서, 층이 바뀌는 순간 같이 갱신된다)
*/
#endregion
/// <summary>
/// 전투 HUD 위쪽 가운데 층 표시(B3F)와 적 처치 진행도 바, 웨이브 구간 표시.
/// 사용 방법
///  - CombatHUD 프리팹에 있다. CCombatUIBinder가 Bind(전투 매니저)로 넘겨 주면 진행도, 층 번호, 웨이브 구간을 스스로 그린다.
///  - 층이 바뀌는 것도 스스로 알아채므로 다른 코드에서 부를 것은 없다.
/// </summary>
public class CStageProgressBar : MonoBehaviour
{
    #region 상수
    // {0}에 층 번호 (12 → "B12F")
    private const string FloorFormat = "B{0}F";
    private const string PercentFormat = "{0}%";
    #endregion

    #region 인스펙터
    [SerializeField] private Image _progressFill;      // Image Type: Filled, Horizontal
    [SerializeField] private RectTransform _waveZone;   // 진행도 바의 자식. 왼쪽 앵커를 웨이브 시작 위치로 옮긴다.
    [SerializeField] private TMP_Text _floorLabel;      // "B12F"
    [SerializeField] private TMP_Text _percentLabel;    // "73%"
    [Tooltip("채움 끝의 흰 선 (진행도 바의 자식, 없어도 됨). 앵커 x를 진행도로 옮긴다")]
    [SerializeField] private RectTransform _fillEdge;
    #endregion

    #region 내부 변수
    private CCombatManager _combatManager;  // Binder가 넘겨 줌 (씬 참조는 Binder 한 곳에서 연결)
    private CStageDataSO _shownStage;       // 지금 표시 중인 스테이지
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        // _fillEdge는 없어도 되는 항목이라 제외
        if (_progressFill == null || _waveZone == null || _floorLabel == null || _percentLabel == null)
        {
            Debug.LogError("[StageProgressBar] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion
    }

    private void OnEnable()
    {
        // Binder가 Bind로 넘겨 준 참조를 구독 (참조가 없으면 아무것도 안 함)
        Subscribe();
    }

    private void OnDisable()
    {
        Unsubscribe();
    }
    #endregion

    /// <summary>
    /// 진행도를 받을 전투 매니저를 정한다. (CCombatUIBinder가 이 부품의 OnEnable보다 먼저 부름)
    /// </summary>
    /// <param name="combatManager">씬의 전투 매니저</param>
    public void Bind(CCombatManager combatManager)
    {
        // 참조만 저장, 구독은 OnEnable에서
        _combatManager = combatManager;
    }

    // 진행도 구독 (중복 방지 -= 후 +=), 켜지는 순간의 진행도로 한 번 그림
    private void Subscribe()
    {
        if (_combatManager == null)
        {
            return;
        }

        _combatManager.OnProgressChanged -= HandleProgressChanged;
        _combatManager.OnProgressChanged += HandleProgressChanged;
        HandleProgressChanged(_combatManager.Progress);
    }

    private void Unsubscribe()
    {
        if (_combatManager == null)
        {
            return;
        }

        _combatManager.OnProgressChanged -= HandleProgressChanged;
    }

    /// <summary>
    /// 층 번호와 웨이브 구간을 정한다. (스테이지가 바뀐 것을 알았을 때 HandleProgressChanged가 부름)
    /// </summary>
    /// <param name="stageData">시작한 스테이지 데이터 (null이면 무시)</param>
    public void SetStage(CStageDataSO stageData)
    {
        if (stageData == null)
        {
            return;
        }

        _shownStage = stageData;
        _floorLabel.text = string.Format(FloorFormat, stageData.FloorIndex);

        // 웨이브 구간: 시작 진행도부터 바 끝까지 (앵커 비율 = 진행도)
        Vector2 anchorMin = _waveZone.anchorMin;
        anchorMin.x = stageData.HordeTriggerProgress;
        _waveZone.anchorMin = anchorMin;

        Debug.Log($"[StageProgressBar] 층 표시 B{stageData.FloorIndex}F, 웨이브 구간 {stageData.HordeTriggerProgress:P0}부터");
    }

    /// <summary>
    /// 진행도가 바뀌면 바와 퍼센트 글자를 고친다.
    /// </summary>
    /// <param name="progress">진행도 (0 ~ 1)</param>
    private void HandleProgressChanged(float progress)
    {
        // 스테이지가 바뀌었으면 층 번호와 웨이브 구간 갱신
        CStageDataSO current = _combatManager.CurrentStage;

        if (current != null && current != _shownStage)
        {
            SetStage(current);
        }

        _progressFill.fillAmount = progress;

        if (_fillEdge != null)
        {
            // 채움 끝에 선을 붙임 (0이면 숨김)
            _fillEdge.gameObject.SetActive(progress > 0.0f);
            _fillEdge.anchorMin = new Vector2(progress, _fillEdge.anchorMin.y);
            _fillEdge.anchorMax = new Vector2(progress, _fillEdge.anchorMax.y);
        }

        // 내림: 99.9%가 "100%"로 보이지 않게
        _percentLabel.text = string.Format(PercentFormat, Mathf.FloorToInt(progress * 100.0f));
    }
}
