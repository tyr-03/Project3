using UnityEngine;

/// <summary>
/// UI 오브젝트를 Z축으로 계속 돌린다. 자동 시전 테두리(AutoCastRing)의 빛을 돌리는 데 쓴다.
/// 사용 방법
///  - 돌릴 오브젝트에 붙이고 속도를 정한다. 일시정지(Time.timeScale = 0) 중에도 돌게 하려면 _useUnscaledTime을 켠다.
///  - 나중에 쉐이더로 바꾸면 이 컴포넌트만 빼면 된다.
/// </summary>
public class CUIRotator : MonoBehaviour
{
    #region 인스펙터
    [Tooltip("초당 회전 각도. 양수면 시계 방향")]
    [SerializeField] private float _degreesPerSecond = 180.0f;

    // 켜면 timeScale과 상관없이 실제 시간으로 회전
    [SerializeField] private bool _useUnscaledTime = false;
    #endregion

    #region 이벤트 함수
    private void Update()
    {
        float deltaTime = _useUnscaledTime ? Time.unscaledDeltaTime : Time.deltaTime;

        // Z축 양수는 반시계 방향이라 -를 붙여 시계 방향
        transform.Rotate(0.0f, 0.0f, -_degreesPerSecond * deltaTime);
    }
    #endregion
}
