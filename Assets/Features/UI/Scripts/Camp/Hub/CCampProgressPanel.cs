using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 캠프 화면의 최고 클리어 층과 다음 도전 층 표시
/// 사용 방법
///  - 캠프 허브 캔버스의 패널에 붙이고 글자들, 다음 도전 칸과 그 버튼, 허브와 엘리베이터 구역 줄을 연결한다.
///  - 다른 코드에서 부를 것은 없다.
/// </summary>
public class CCampProgressPanel : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private TMP_Text _highestLabel;    // 최고 클리어 층 (B1)
    [SerializeField] private GameObject _nextRoot;      // 다음 도전 칸
    [SerializeField] private TMP_Text _nextLabel;       // 다음 도전 층 (B2)
    [SerializeField] private Button _nextButton;        // 다음 도전 칸 (누르면 엘리베이터 구역을 엶)
    [SerializeField] private CCampHub _hub;
    [SerializeField] private CCampSlot _elevatorSlot;   // 왼쪽 목록의 엘리베이터 줄
    #endregion

    #region 상수
    private const string NoRecordText = "없음";
    #endregion

    #region 내부 변수
    private CStageProgressManager _progress;    // 알림을 받고 있는 매니저 (끌 때 같은 대상에서 끄기 위해)
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_highestLabel == null || _nextRoot == null || _nextLabel == null
            || _nextButton == null || _hub == null || _elevatorSlot == null)
        {
            Debug.LogError("[CampProgressPanel] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        _nextButton.onClick.AddListener(OnClickNext);
    }

    private void OnEnable()
    {
        Watch();
        Refresh();
    }

    private void Start()
    {
        // 매니저가 같은 씬의 Awake, Start에서 준비, 불러오기를 하므로 한 번 더 읽음
        Watch();
        Refresh();
    }

    private void OnDisable()
    {
        if (_progress != null)
        {
            _progress.OnHighestClearedFloorChanged -= HandleFloorChanged;
            _progress = null;
        }
    }
    #endregion

    private void OnClickNext()
    {
        _hub.Open(_elevatorSlot);
    }

    private void Watch()
    {
        if (_progress != null || CStageProgressManager.Instance == null)
        {
            return;
        }

        _progress = CStageProgressManager.Instance;
        _progress.OnHighestClearedFloorChanged += HandleFloorChanged;
    }

    private void HandleFloorChanged(int floor)
    {
        Refresh();
    }

    /// <summary>
    /// 최고 클리어 층과 다음 도전 층을 다시 그린다.
    /// </summary>
    private void Refresh()
    {
        CStageProgressManager progress = CStageProgressManager.Instance;
        int highest = progress != null ? progress.HighestClearedFloor : 0;

        _highestLabel.text = highest >= CElevatorScreen.FirstFloor
            ? string.Format(CElevatorScreen.FloorFormat, highest)
            : NoRecordText;

        int next = highest + 1;
        bool hasNext = progress == null || progress.GetStageByFloor(next) != null;

        _nextRoot.SetActive(hasNext);
        _nextLabel.text = string.Format(CElevatorScreen.FloorFormat, next);
    }
}
