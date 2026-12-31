using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 허브의 방치 보상 칸. 누적 시간을 보여 주고, 누르면 받을 보상을 확인 창으로 보여 준 뒤 받는다.
/// 사용 방법
///  - UICampHub의 AFKReward에 붙이고 누적 시간 글자, 칸의 Button과 CUIRowStateView, 허브의 확인 창(UIConfirmDialog)을 연결한다.
/// </summary>
public class CAFKRewardView : MonoBehaviour
{
    #region 상수
    private const string ElapsedFormat = "{0:00}:{1:00}";
    private const string ConfirmTitleText = "방치 보상";
    private const string AmountFormat = "+{0:N0}";
    private const string ClaimText = "수령";
    private const string CancelText = "취소";
    private const float RefreshInterval = 30f;
    private const float RetryInterval = 0.5f;
    #endregion

    #region 인스펙터
    [SerializeField] private Button _button;            // 칸 전체 (누르면 수령)
    [SerializeField] private TMP_Text _elapsedLabel;    // 누적 시간 "02:18"
    [SerializeField] private CConfirmDialog _confirmDialog;
    [SerializeField] private CUIRowStateView _stateView;    // 칸의 상태별 색 (받을 수 있으면 알림 색)
    #endregion

    #region 내부 변수
    private float _nextRefresh;
    private bool _isConfirming;     // 이 칸이 연 확인 창이 열려 있는지
    private int _confirmMinutes;    // 확인 창에 보여 주는 누적 분
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_button == null || _elapsedLabel == null || _confirmDialog == null || _stateView == null)
        {
            Debug.LogError("[AFKRewardView] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        _button.onClick.AddListener(OnClickClaim);
    }

    private void OnEnable()
    {
        Refresh();
    }

    private void Update()
    {
        if (Time.unscaledTime >= _nextRefresh)
        {
            Refresh();
        }

        if (_isConfirming)
        {
            RefreshConfirm();
        }
    }
    #endregion

    // 받을 수 있으면 확인 창을 연다
    private void OnClickClaim()
    {
        CAFKRewardController controller = CAFKRewardController.Instance;

        if (controller == null || !controller.CanClaim())
        {
            return;
        }

        _isConfirming = true;
        _confirmMinutes = controller.GetMinutes();
        SetConfirmDetail(controller);
        _confirmDialog.SetTitle(ConfirmTitleText)
            .Open(string.Empty, ClaimText, CancelText, Claim, HandleConfirmCanceled);
    }

    // 확인 창이 열려 있는 동안 누적 분이 바뀌면 내용을 다시 그린다
    private void RefreshConfirm()
    {
        CAFKRewardController controller = CAFKRewardController.Instance;

        if (!_confirmDialog.IsOpen)
        {
            _isConfirming = false;
            return;
        }

        if (controller == null || !controller.CanClaim())
        {
            _confirmDialog.Cancel();
            return;
        }

        int minutes = controller.GetMinutes();

        if (minutes == _confirmMinutes)
        {
            return;
        }

        _confirmMinutes = minutes;
        SetConfirmDetail(controller);
        _confirmDialog.RefreshContent(string.Empty);
    }

    // 상세 줄: 받을 복제 물질. 코어를 받으면 두 번째 줄에 받을 복제 코어
    private void SetConfirmDetail(CAFKRewardController controller)
    {
        _confirmDialog.SetDetail(string.Format(AmountFormat, controller.GetMaterial()));

        int core = controller.GetCore();

        if (core > 0)
        {
            _confirmDialog.SetSecondDetail(string.Format(AmountFormat, core));
        }
    }

    private void HandleConfirmCanceled()
    {
        _isConfirming = false;
    }

    // 확인 창의 [수령]
    private void Claim()
    {
        _isConfirming = false;
        CAFKRewardController controller = CAFKRewardController.Instance;

        if (controller != null && controller.TryClaim())
        {
            Refresh();
        }
    }

    private void Refresh()
    {
        CAFKRewardController controller = CAFKRewardController.Instance;

        // 컨트롤러가 없거나 아직 불러오는 중이면 프리팹 글자를 두고 잠시 뒤 다시 본다
        if (controller == null || !controller.IsLoaded)
        {
            _nextRefresh = Time.unscaledTime + RetryInterval;
            return;
        }

        _nextRefresh = Time.unscaledTime + RefreshInterval;

        int minutes = controller.GetMinutes();
        _elapsedLabel.text = string.Format(ElapsedFormat, minutes / 60, minutes % 60);
        _stateView.SetNotice(controller.CanClaim());
    }
}
