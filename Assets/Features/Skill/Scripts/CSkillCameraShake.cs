using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// [SK] 스킬 시전 시 카메라 흔들림
/// CSkillSystem.OnSkillCast를 구독해서 시전한 효과 / 동료 직업 / 스킬 성급이 설정(CSkillCameraShakeSettings) 조건을 만족하면 흔듦
/// (적에게 피해를 주는 효과 전부 + 고성급 스킬)
/// 튜토리얼 등 특수 연출: Shake(배율)을 직접 호출하면 조건과 무관하게 흔듦 (배율 1 = 설정 세기)
/// 연동 방법
///  - 전투 씬의 아무 오브젝트(예: CSkillSystem 오브젝트)에 추가하고 _settings에 설정 에셋 연결
///  - 프리팹: Skill/Prefabs/SkillCameraShake. 씬에 놓으면 켜지고, 빼면 흔들림이 사라짐
///  - 카메라: 비우면 Camera.main → 없으면 켜져 있는 첫 카메라 자동 사용
/// 카메라를 따라가는 스크립트와 충돌하지 않도록, 흔들림 오프셋은 렌더링 직전(LateUpdate 마지막)에 더하고 렌더링이 끝나면 바로 되돌림
/// </summary>
[DefaultExecutionOrder(10000)]
public class CSkillCameraShake : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private CSkillCameraShakeSettings _settings;

    [Tooltip("흔들 카메라. 비우면 Camera.main, MainCamera 태그가 없으면 씬에서 켜져 있는 첫 카메라를 자동으로 찾음 (프리팹이라 씬 카메라를 직접 연결할 수 없을 때)")]
    [SerializeField] private Camera _targetCamera;
    #endregion

    #region 내부 변수
    private const float MaxStepPerFrame = 1f / 30f;

    private CSkillSystem _boundSkillSystem;
    private Camera _cachedCamera;   // 자동으로 찾은 카메라

    // 현재 흔들림 상태
    private float _peakStrength;    // 시작 세기 배율
    private float _elapsed;
    private float _shakeDuration;
    private float _noiseSeed;

    // 이번 프레임에 카메라에 더한 오프셋 (렌더링 후 정확히 그만큼 되돌림)
    private Transform _appliedTransform;
    private Vector3 _appliedOffset;
    private float _appliedRoll;
    private float _appliedPitch;
    private float _appliedYaw;
    private bool _hasOffset;
    #endregion

    #region 이벤트 함수
    private void OnEnable()
    {
        RenderPipelineManager.endCameraRendering += HandleEndCameraRendering;
        Camera.onPostRender += HandlePostRender;
        TryBind();
    }

    private void OnDisable()
    {
        RenderPipelineManager.endCameraRendering -= HandleEndCameraRendering;
        Camera.onPostRender -= HandlePostRender;
        Unbind();
        StopAllCoroutines();
        RemoveOffset();
        _peakStrength = 0f;
    }

    private void LateUpdate()
    {
        // 씬 로드 순서에 따라 CSkillSystem이 늦게 생길 수 있어 바인딩을 계속 확인
        if (!ReferenceEquals(_boundSkillSystem, CSkillSystem.Instance))
        {
            TryBind();
        }

        // 렌더링 후 되돌리지 못한 경우(카메라 비활성 등) 대비
        RemoveOffset();

        if (_peakStrength <= 0f || _settings == null)
        {
            return;
        }

        // 일시정지(timeScale 0) 중에는 흔들지 않음
        if (Time.timeScale <= 0f)
        {
            return;
        }

        // 스킬 이펙트 생성 등으로 한 프레임이 길어져도 흔들림이 보이기 전에 끝나지 않도록 프레임당 진행 시간을 제한
        _elapsed += Mathf.Min(Time.deltaTime, MaxStepPerFrame);

        if (_elapsed >= _shakeDuration)
        {
            _peakStrength = 0f;
            return;
        }

        ApplyOffset(GetCurrentStrength());
    }
    #endregion

    #region 커스텀 (public)
    /// <summary>
    /// 카메라를 흔든다. strength는 설정 세기에 곱하는 배율, duration은 지속 시간(0이면 설정 값). 이미 더 강하게 흔들리는 중이면 무시
    /// </summary>
    public void Shake(float strength, float duration = 0f)
    {
        if (_settings == null || strength <= 0f)
        {
            return;
        }

        if (strength < GetCurrentStrength())
        {
            return;
        }

        _peakStrength = strength;
        _elapsed = 0f;
        _shakeDuration = duration > 0f ? duration : _settings.Duration;
        _noiseSeed = Random.Range(0f, 100f);
    }
    #endregion

    #region 커스텀 (private) - 스킬 연동
    private void TryBind()
    {
        Unbind();
        _boundSkillSystem = CSkillSystem.Instance;

        if (_boundSkillSystem != null)
        {
            _boundSkillSystem.OnSkillCast += HandleSkillCast;
            _boundSkillSystem.OnCameraShakeRequested += Shake;
        }
    }

    private void Unbind()
    {
        if (_boundSkillSystem != null)
        {
            _boundSkillSystem.OnSkillCast -= HandleSkillCast;
            _boundSkillSystem.OnCameraShakeRequested -= Shake;
        }

        _boundSkillSystem = null;
    }

    private void HandleSkillCast(int slotIndex, CSkillData skill)
    {
        if (_settings == null || skill == null || slotIndex < 0)
        {
            return;
        }

        CPartyManager party = CPartyManager.Instance;
        CGameDatabase db = CGameDatabase.Instance;

        if (party == null || db == null)
        {
            return;
        }

        string id = party.Party.GetSlot(slotIndex);
        CCompanionData data = string.IsNullOrEmpty(id) ? null : db.GetCompanion(id);
        OwnedCompanion owned = string.IsNullOrEmpty(id) ? null : party.Inventory.Get(id);

        if (data == null || owned == null)
        {
            return;
        }

        // 실제로 시전된 효과 = 캠프에서 고른 성급의 효과 (CSkillSystem.TryCastSlot과 같은 기준)
        if (!skill.TryGetSelectedUnlock(owned.Star, owned.selectedSkillStar, out StarUnlock unlock))
        {
            return;
        }

        if (!_settings.ShouldShake(data.type, unlock.effect, unlock.star))
        {
            return;
        }

        float strength = _settings.GetStrength(unlock.star);
        float delay = _settings.SyncImpactDelay ? GetImpactDelay(unlock.effect) : 0f;

        if (delay > 0f)
        {
            StartCoroutine(ShakeAfter(delay, strength));
        }
        else
        {
            Shake(strength);
        }
    }

    /// <summary>
    /// 피해가 늦게 들어가는 효과의 착탄 지연 (CSkillSystem 인스펙터 값)
    /// </summary>
    private float GetImpactDelay(SkillEffectType effect)
    {
        if (_boundSkillSystem == null)
        {
            return 0f;
        }

        switch (effect)
        {
            case SkillEffectType.Arrow:
                return _boundSkillSystem.ArrowImpactDelay;

            case SkillEffectType.Fireball:
                return _boundSkillSystem.FireballImpactDelay;

            default:
                return 0f;
        }
    }

    private IEnumerator ShakeAfter(float delay, float strength)
    {
        yield return new WaitForSeconds(delay);
        Shake(strength);
    }
    #endregion

    #region 커스텀 (private) - 카메라
    private Camera GetCamera()
    {
        if (_targetCamera != null)
        {
            return _targetCamera;
        }

        if (_cachedCamera != null && _cachedCamera.isActiveAndEnabled)
        {
            return _cachedCamera;
        }

        _cachedCamera = Camera.main;

        if (_cachedCamera == null)
        {
            foreach (Camera cam in Camera.allCameras)
            {
                if (cam.cameraType == CameraType.Game)
                {
                    _cachedCamera = cam;
                    break;
                }
            }
        }

        return _cachedCamera;
    }

    /// <summary>
    /// 남은 시간에 따라 약해지는 현재 세기 배율 (흔들림 없으면 0)
    /// </summary>
    private float GetCurrentStrength()
    {
        if (_peakStrength <= 0f || _shakeDuration <= 0f)
        {
            return 0f;
        }

        float remain = 1f - Mathf.Clamp01(_elapsed / _shakeDuration);
        return _peakStrength * remain * remain;
    }

    private void ApplyOffset(float strength)
    {
        Camera cam = GetCamera();

        if (cam == null || strength <= 0f)
        {
            return;
        }

        Transform t = cam.transform;
        float time = _elapsed * _settings.Frequency;

        // 펄린 노이즈(0~1)를 -1~1로 바꿔 부드럽게 흔듦
        float x = (Mathf.PerlinNoise(_noiseSeed, time) * 2f - 1f);
        float y = (Mathf.PerlinNoise(_noiseSeed + 37f, time) * 2f - 1f);
        float r = (Mathf.PerlinNoise(_noiseSeed + 71f, time) * 2f - 1f);
        float pitchNoise = (Mathf.PerlinNoise(_noiseSeed + 113f, time) * 2f - 1f);
        float yawNoise = (Mathf.PerlinNoise(_noiseSeed + 157f, time) * 2f - 1f);

        Vector3 offset = (t.right * x + t.up * y) * (_settings.Amplitude * strength);
        float roll = r * _settings.RollAngle * strength;
        float pitch = pitchNoise * _settings.PitchYawAngle * strength;
        float yaw = yawNoise * _settings.PitchYawAngle * strength;

        t.position += offset;
        t.rotation = t.rotation * Quaternion.Euler(pitch, yaw, roll);

        _appliedTransform = t;
        _appliedOffset = offset;
        _appliedRoll = roll;
        _appliedPitch = pitch;
        _appliedYaw = yaw;
        _hasOffset = true;
    }

    /// <summary>
    /// 이번 프레임에 더한 오프셋만큼 되돌림 (그 사이 다른 스크립트가 옮긴 값은 유지)
    /// </summary>
    private void RemoveOffset()
    {
        if (!_hasOffset)
        {
            return;
        }

        _hasOffset = false;

        if (_appliedTransform == null)
        {
            return;
        }

        _appliedTransform.rotation = _appliedTransform.rotation * Quaternion.Inverse(Quaternion.Euler(_appliedPitch, _appliedYaw, _appliedRoll));
        _appliedTransform.position -= _appliedOffset;
    }

    private void HandleEndCameraRendering(ScriptableRenderContext context, Camera cam)
    {
        if (_hasOffset && _appliedTransform != null && cam.transform == _appliedTransform)
        {
            RemoveOffset();
        }
    }

    private void HandlePostRender(Camera cam)
    {
        if (_hasOffset && _appliedTransform != null && cam.transform == _appliedTransform)
        {
            RemoveOffset();
        }
    }
    #endregion
}
