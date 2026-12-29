using UnityEngine;

/// <summary>
/// 캠프의 배경 카메라를 시작 시점과 도착 시점 사이에서 이동한다.
/// </summary>
public class CCampCameraMotion : MonoBehaviour
{
    [System.Serializable]
    public class View
    {
        public Vector3 position;
        public float yaw;
        [Range(1f, 179f)] public float fov = 48f;
        public bool delayRotation;
    }

    #region 인스펙터
    [SerializeField] private Camera _camera;
    #endregion

    #region 내부 변수
    private Vector3 _homePosition;
    private Vector3 _homeAngles;
    private float _homeFov;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        if (_camera == null)
        {
            enabled = false;
            return;
        }

        _homePosition = _camera.transform.position;
        _homeAngles = _camera.transform.eulerAngles;
        _homeFov = _camera.fieldOfView;
    }
    #endregion

    /// <summary>
    /// 0은 캠프, 1은 시설이다. 복귀할 때는 같은 경로를 역순으로 사용한다.
    /// </summary>
    public void SetProgress(View view, float progress)
    {
        if (_camera == null)
        {
            return;
        }

        progress = Mathf.Clamp01(progress);
        float ratio = GetRatio(progress, 0.25f, 0.5f);
        float rotationRatio = ratio;
        if (view.delayRotation)
        {
            // 무기고는 첫 50ms 동안 위치만 이동한 후 남은 650ms 동안 회전한다.
            float time = Mathf.Clamp01((progress * 0.7f - 0.05f) / 0.65f);
            rotationRatio = GetRatio(time, 7f / 39f, 12f / 39f);
        }

        _camera.transform.position = Vector3.Lerp(_homePosition, view.position, ratio);
        float yaw = Mathf.LerpAngle(_homeAngles.y, view.yaw, rotationRatio);
        _camera.transform.rotation = Quaternion.Euler(_homeAngles.x, yaw, _homeAngles.z);
        _camera.fieldOfView = Mathf.Lerp(_homeFov, view.fov, ratio);
    }

    // 코사인 속도 곡선 아래 면적을 전체 이동 거리로 나눈다.
    private float GetRatio(float time, float acceleration, float deceleration)
    {
        float distance = 1f - (acceleration + deceleration) * 0.5f;

        if (time < acceleration)
        {
            return GetStartDistance(time, acceleration) / distance;
        }

        if (time > 1f - deceleration)
        {
            return 1f - GetStartDistance(1f - time, deceleration) / distance;
        }

        return (time - acceleration * 0.5f) / distance;
    }

    private float GetStartDistance(float time, float duration)
    {
        return (time - duration / Mathf.PI * Mathf.Sin(Mathf.PI * time / duration)) * 0.5f;
    }
}
