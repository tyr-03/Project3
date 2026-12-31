using UnityEngine;

/// <summary>
/// 캠프 구역 NPC의 대기, 대화 동작 전환 용도
/// 사용 방법
///  - 씬에 배치한 NPC(Animator가 있는 오브젝트)에 붙이고, 짝인 구역 줄(CCampSlot)의 _npc에 연결한다.
///  - 애니메이터 컨트롤러에 IsTalking(bool)과 Dialogue 상태가 있어야 한다.
/// </summary>
[RequireComponent(typeof(Animator))]
public class CCampNpc : MonoBehaviour
{
    #region 내부 변수
    private static readonly int _animIsTalkingHash = Animator.StringToHash("IsTalking");
    private static readonly int _animDialogueHash = Animator.StringToHash("Dialogue");

    private Animator _animator;
    private bool _isTalking;    // 구역이 강조 중인지
    private bool _isPlaying;    // 대화 동작을 재생 중인지
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        _animator = GetComponent<Animator>();
    }

    // 꺼지면 애니메이터 값이 처음으로 돌아가므로 켜질 때 다시 넣음
    private void OnEnable()
    {
        SetPlaying(_isTalking);
    }

    private void Update()
    {
        if (_isPlaying && IsDialogueFinished())
        {
            SetPlaying(false);
        }
    }
    #endregion

    /// <summary>
    /// 대화 동작을 한 번 재생한다. 끄면 재생 중이어도 대기 동작으로 돌아간다.
    /// </summary>
    /// <param name="isTalking">대화 동작이면 true</param>
    public void SetTalking(bool isTalking)
    {
        if (_isTalking == isTalking)
        {
            return;
        }

        _isTalking = isTalking;

        if (isActiveAndEnabled)
        {
            SetPlaying(isTalking);
        }
    }

    private void SetPlaying(bool isPlaying)
    {
        _isPlaying = isPlaying;
        _animator.SetBool(_animIsTalkingHash, isPlaying);
    }

    // 대기로 돌아가는 중에 다시 강조되면 이전 재생을 끝난 것으로 보지 않게, 전환 중에는 확인하지 않음
    private bool IsDialogueFinished()
    {
        if (_animator.IsInTransition(0))
        {
            return false;
        }

        AnimatorStateInfo state = _animator.GetCurrentAnimatorStateInfo(0);
        return state.shortNameHash == _animDialogueHash && state.normalizedTime >= 1f;
    }
}
