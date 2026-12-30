using System;
using UnityEngine;

#region 상세 설명
/*
[승리, 패배 창의 공통 부분]
두 창은 문구와 결과 처리만 다르고, 공용 확인 창(CConfirmDialog)을 띄우는 방식은 같다.
그래서 같은 부분은 이 부모 클래스에 두고, 자식은 SetRewards(...)와 OpenDialog(...)만 부른다.

- 창이 떠 있는 동안 전투 키를 막고, 닫히면 푼다. (CCombatInputHandler.AddInputBlock)
- 일시정지 중에는 카운트다운을 멈추고 버튼을 막는다. (CPauseMenu.OnPauseChanged → SetPaused)
- 뒤로가기는 확인 창이 스스로 취소로 처리한다. (CBackKeyStack)
*/
#endregion
/// <summary>
/// 전투 결과 창(승리, 패배)의 부모 클래스. 확인 창이 떠 있는 동안 전투 입력과 일시정지를 맞춘다.
/// 사용 방법
///  - 직접 붙이지 않고 상속한다. (CStageClearPanel, CStageFailPanel)
///  - 자식은 SetRewards(복제 물질, 복제 코어)로 획득한 자원을 쓴 뒤
///    OpenDialog(확인 글자, 취소 글자, 확인 시 함수, 취소 시 함수, 초)로 창을 연다.
/// </summary>
public abstract class CCombatResultPanel : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private CConfirmDialog _confirmDialog;
    #endregion

    #region 상수
    private const string RewardText = "획득한 자원";
    private const string AmountFormat = "+{0:N0}";
    #endregion

    /// <summary>자식이 OpenDialog 전에 제목을 정할 때 쓴다.</summary>
    protected CConfirmDialog Dialog => _confirmDialog;

    #region 내부 변수
    // OpenDialog에서 받은 함수 (창이 닫힐 때 입력을 푼 뒤 실행)
    private Action _onConfirm;
    private Action _onCancel;
    private bool _isStarted;    // Start가 불렸는지 (구독 시점 판단용)
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_confirmDialog == null)
        {
            Debug.LogError("[CombatResultPanel] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion
    }

    private void Start()
    {
        // 일시정지 메뉴 싱글톤의 Awake가 끝난 뒤 첫 구독
        _isStarted = true;
        SubscribePause();
    }

    private void OnEnable()
    {
        if (_isStarted)
        {
            SubscribePause();
        }
    }

    private void OnDisable()
    {
        UnsubscribePause();
        // 창이 열린 채로 꺼져도 전투 입력이 막힌 채로 남지 않게
        BlockCombatInput(false);
    }
    #endregion

    /// <summary>
    /// 획득한 자원의 수를 쓴다. 코어가 0이면 코어는 숨긴다.
    /// </summary>
    protected void SetRewards(int matter, int core)
    {
        // 자원 이름은 창에 놓인 아이콘이 대신한다
        _confirmDialog.SetDetail(string.Format(AmountFormat, matter));

        if (core > 0)
        {
            _confirmDialog.SetSecondDetail(string.Format(AmountFormat, core));
        }
    }

    /// <summary>
    /// 확인 창을 열고, 닫힐 때까지 전투 입력을 막는다. 일시정지 중이면 멈춘 채로 연다.
    /// </summary>
    /// <param name="confirmText">확인 버튼 글자. null이면 취소 버튼만 보이고, 시간이 끝나면 취소를 실행</param>
    /// <param name="cancelText">취소 버튼 글자</param>
    /// <param name="onConfirm">확인(또는 시간 끝) 시 실행할 함수</param>
    /// <param name="onCancel">취소(또는 뒤로가기) 시 실행할 함수</param>
    /// <param name="countdown">확인을 자동으로 실행할 때까지 시간(초). 0이면 카운트다운 없음</param>
    protected void OpenDialog(string confirmText, string cancelText, Action onConfirm, Action onCancel, float countdown)
    {
        _onConfirm = onConfirm;
        _onCancel = onCancel;
        _confirmDialog.Open(RewardText, confirmText, cancelText, HandleConfirm, HandleCancel, countdown, true);

        BlockCombatInput(true);
        _confirmDialog.SetPaused(IsPaused());
    }

    private void HandleConfirm()
    {
        BlockCombatInput(false);
        _onConfirm?.Invoke();
    }

    private void HandleCancel()
    {
        BlockCombatInput(false);
        _onCancel?.Invoke();
    }

    /// <summary>
    /// 전투 입력을 막거나 푼다. (전투 씬이 아니면 핸들러가 없을 수 있음)
    /// </summary>
    private void BlockCombatInput(bool isBlocked)
    {
        CCombatInputHandler combatInput = CCombatInputHandler.Instance;

        if (combatInput == null)
        {
            return;
        }

        if (isBlocked)
        {
            combatInput.AddInputBlock(this);
        }
        else
        {
            combatInput.RemoveInputBlock(this);
        }
    }

    // 일시정지 변화 구독 (중복 방지 -= 후 +=)
    private void SubscribePause()
    {
        CPauseMenu pauseMenu = CPauseMenu.Instance;

        if (pauseMenu != null)
        {
            pauseMenu.OnPauseChanged -= HandlePauseChanged;
            pauseMenu.OnPauseChanged += HandlePauseChanged;
        }
    }

    private void UnsubscribePause()
    {
        CPauseMenu pauseMenu = CPauseMenu.Instance;

        if (pauseMenu != null)
        {
            pauseMenu.OnPauseChanged -= HandlePauseChanged;
        }
    }

    // OnPauseChanged 이벤트를 받았을 때. 일시정지 중에는 카운트다운을 멈추고 버튼을 막음
    private void HandlePauseChanged(bool isPaused)
    {
        if (_confirmDialog.IsOpen)
        {
            _confirmDialog.SetPaused(isPaused);
        }
    }

    // 일시정지 메뉴가 있고 일시정지 중이면 true
    private bool IsPaused()
    {
        return CPauseMenu.Instance != null && CPauseMenu.Instance.IsPaused;
    }
}
