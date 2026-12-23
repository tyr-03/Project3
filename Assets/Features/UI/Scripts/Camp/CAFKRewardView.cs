using UnityEngine;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
[캠프 허브의 방치 보상 칸]
- 값은 방치 보상 컨트롤러(CAFKRewardController)에서 읽는다. 누적 시간은 마지막으로 받은 시각부터 지난 분이다.
- 분 단위 값이라 30초마다 다시 읽는다. 컨트롤러가 아직 불러오기 전이면 0.5초 뒤 다시 본다.
- 칸 전체가 버튼이다. 누르면 공용 확인 창(CConfirmDialog, 안내 색조)으로 받을 보상을 보여 주고, [수령]을 누르면 받은 뒤 바로 다시 그린다.
  받을 수 없을 때 누르면 아무 일도 없다.
  확인 창 본문에는 받을 물질(코어가 있으면 코어도)을, 상세 줄에는 보유 복제 물질 현재 → 수령 후를 쓴다.
  받을 코어가 있으면 두 번째 상세 줄에 보유 복제 코어 현재 → 수령 후를 쓴다. 없으면 두 번째 줄은 생기지 않는다.
  확인 창이 열려 있는 동안 누적 분이 바뀌면 본문과 상세 줄을 다시 그린다(RefreshContent). [수령]은 그 순간의 값으로 받으므로 표시와 같다.
  열린 동안 받을 수 없게 되면(시계를 되돌린 경우 등) 창을 취소로 닫는다.
  확인 창이 닫히면 선택은 창을 열기 전의 칸으로 돌아간다.
  버튼은 끄지 않는다. 꺼진 버튼은 방향 입력이 건너뛰거나 선택이 사라져서, 누적 중에도 칸을 고를 수 있게 둔다.
- 방향 입력 이동은 프리팹의 Navigation(Explicit)에 적었다. 위는 목록 접기 버튼, 오른쪽은 다음 도전 칸이다.
- 선택 표시는 칸의 CUIRowStateView가 맡는다.
- 보상 줄은 물질만, 코어를 받을 수 있을 때는 물질과 코어를 함께 쓴다.
- 컨트롤러가 없는 씬(UI 테스트 등)에서는 프리팹에 적힌 글자를 그대로 둔다.
*/
#endregion
/// <summary>
/// 허브의 방치 보상 칸. 누적 시간, 받을 보상, 수령 상태를 보여 주고 누르면 보상을 받는다.
/// 사용 방법
///  - UICampHub의 AFKReward에 붙이고 글자 세 개, 칸의 Button, 허브의 확인 창(UIConfirmDialog)을 연결한다.
/// </summary>
public class CAFKRewardView : MonoBehaviour
{
    #region 상수
    private const string ElapsedFormat = "누적 시간　{0:00}:{1:00}";
    private const string MaterialFormat = "물질 +{0:N0}";
    private const string MaterialCoreFormat = "물질 +{0:N0}　코어 +{1:N0}";
    private const string ReadyText = "수령 가능";
    private const string WaitingText = "누적 중";
    private const string ConfirmTitleText = "방치 보상 수령";
    private const string ConfirmMaterialFormat = "<hl>복제 물질 {0:N0}개</hl>를 받을까요?";
    private const string ConfirmBothFormat = "<hl>복제 물질 {0:N0}개</hl>와 <hl>복제 코어 {1:N0}개</hl>를 받을까요?";
    private const string MaterialDetailName = "복제 물질";
    private const string CoreDetailName = "복제 코어";
    private const string CountFormat = "{0:N0}개";
    private const string ClaimText = "수령";
    private const string CancelText = "취소";
    private const float RefreshInterval = 30f;
    private const float RetryInterval = 0.5f;
    #endregion

    #region 인스펙터
    [SerializeField] private Button _button;            // 칸 전체 (누르면 수령)
    [SerializeField] private TMP_Text _elapsedLabel;    // "누적 시간 02:18"
    [SerializeField] private TMP_Text _rewardLabel;     // "물질 +1,380"
    [SerializeField] private TMP_Text _stateLabel;      // "수령 가능" / "누적 중"
    [SerializeField] private CConfirmDialog _confirmDialog;
    [SerializeField] private Color _readyColor = new Color(0.475f, 0.851f, 1f, 1f);     // #79D9FF
    [SerializeField] private Color _waitingColor = new Color(0.537f, 0.612f, 0.682f, 1f); // #899CAE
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
        if (_button == null || _elapsedLabel == null || _rewardLabel == null || _stateLabel == null || _confirmDialog == null)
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
        _confirmDialog.SetStyle(ConfirmTitleText, EConfirmTone.Info)
            .Open(GetConfirmMessage(controller), ClaimText, CancelText, Claim, HandleConfirmCanceled);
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
        _confirmDialog.RefreshContent(GetConfirmMessage(controller));
    }

    // 본문: 받을 물질 (코어가 있으면 코어도)
    private string GetConfirmMessage(CAFKRewardController controller)
    {
        int material = controller.GetMaterial();
        int core = controller.GetCore();

        return core > 0 ? string.Format(ConfirmBothFormat, material, core) : string.Format(ConfirmMaterialFormat, material);
    }

    // 상세 줄: 보유 복제 물질 현재 → 수령 후. 코어를 받으면 두 번째 줄에 보유 복제 코어
    private void SetConfirmDetail(CAFKRewardController controller)
    {
        CCurrencyManager currency = CCurrencyManager.Instance;
        int material = currency.GetMaterial();
        _confirmDialog.SetDetail(MaterialDetailName, string.Format(CountFormat, material), string.Format(CountFormat, material + controller.GetMaterial()));

        int core = controller.GetCore();

        if (core > 0)
        {
            int ownedCore = currency.GetCore();
            _confirmDialog.SetSecondDetail(CoreDetailName, string.Format(CountFormat, ownedCore), string.Format(CountFormat, ownedCore + core));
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
        int material = controller.GetMaterial();
        int core = controller.GetCore();
        bool canClaim = controller.CanClaim();

        _elapsedLabel.text = string.Format(ElapsedFormat, minutes / 60, minutes % 60);
        _rewardLabel.text = core > 0 ? string.Format(MaterialCoreFormat, material, core) : string.Format(MaterialFormat, material);
        _stateLabel.text = canClaim ? ReadyText : WaitingText;
        _stateLabel.color = canClaim ? _readyColor : _waitingColor;
    }
}
