using TMPro;
using UnityEngine;
using UnityEngine.UI;

#region 상세 설명
/*
- 진행도는 CCombatManager.OnProgressChanged를 받아 그린다.
- 끝 구간(웨이브 구간)은 스테이지 데이터의 HordeTriggerProgress부터 끝까지 _waveZone으로 표시한다.
- CCombatManager에는 지금 스테이지를 알려 주는 값이나 이벤트가 없어서, 층 정보는 SetStage로 받는다.
TODO: [요청 · 전투 담당 · CCombatManager.cs] 스테이지 시작 이벤트 (층 번호, 웨이브 구간 표시)
      예: public event Action<CStageDataSO> OnStageStarted;  → 스테이지를 시작할 때 OnStageStarted?.Invoke(stageData);
      연결: _combatManager.OnStageStarted += SetStage; / -= SetStage;  (그 전까지는 _testStage로 표시)
*/
#endregion
/// <summary>
/// 전투 HUD 위쪽 가운데 층 표시(B3F)와 적 처치 진행도 바, 웨이브 구간 표시.
/// 사용 방법
///  - CombatHUD 프리팹에 있다. 전투 씬에서 Combat Manager를 연결하면 진행도는 자동으로 그린다.
///  - 스테이지가 바뀌면 SetStage(스테이지 데이터)를 불러 층 번호와 웨이브 구간을 바꾼다.
/// </summary>
public class CStageProgressBar : MonoBehaviour
{
    #region 상수
    // {0}에 층 번호 (12 → "B12F")
    private const string FloorFormat = "B{0}F";
    #endregion

    #region 인스펙터
    [SerializeField] private CCombatManager _combatManager;
    [SerializeField] private Image _progressFill;       // Image Type: Filled, Horizontal
    [SerializeField] private RectTransform _waveZone;   // 진행도 바의 자식. 왼쪽 앵커를 웨이브 시작 위치로 옮긴다.
    [SerializeField] private TMP_Text _floorLabel;      // "B12F"
    [SerializeField] private TMP_Text _percentLabel;    // "73%"

    [Header("테스트 (전투 연결 전 확인용)")]
    [SerializeField] private CStageDataSO _testStage;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        // _testStage는 테스트용이라 제외
        if (_combatManager == null || _progressFill == null || _waveZone == null || _floorLabel == null || _percentLabel == null)
        {
            Debug.LogError("[StageProgressBar] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion
    }

    private void Start()
    {
        // 스테이지 시작 이벤트가 생기기 전까지는 테스트 데이터로 표시
        if (_testStage != null)
        {
            SetStage(_testStage);
        }
    }

    private void OnEnable()
    {
        _combatManager.OnProgressChanged += HandleProgressChanged;
        // 켜지는 순간의 진행도로 한 번 그림
        HandleProgressChanged(_combatManager.Progress);
    }

    private void OnDisable()
    {
        _combatManager.OnProgressChanged -= HandleProgressChanged;
    }
    #endregion

    /// <summary>
    /// 스테이지가 시작될 때 층 번호와 웨이브 구간을 정한다.
    /// </summary>
    /// <param name="stageData">시작한 스테이지 데이터 (null이면 무시)</param>
    public void SetStage(CStageDataSO stageData)
    {
        if (stageData == null)
        {
            return;
        }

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
        _progressFill.fillAmount = progress;
        // 내림: 99.9%가 "100%"로 보이지 않게
        _percentLabel.text = Mathf.FloorToInt(progress * 100.0f) + "%";
    }
}
