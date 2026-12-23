using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 캠프에서 장착한 총기의 모습으로 전투 씬 주인공의 총을 바꿈. (모델 / 애니메이션 / 카메라 위치 / 총구와 발사 이펙트)
/// 능력치와 발사 방식은 CCombatEquipmentBinder가 담당하고, 이 클래스는 보이는 것만 담당
///  - 총별 프리팹(CEquipmentData.combatPrefab, Features/Player/Gun)은 손과 뼈대가 같고 켜져 있는 모델, Controller, 카메라 위치, 총구만 다름.
///    씬에 있는 총 안에 메인 카메라가 들어 있으므로, 총을 통째로 바꾸지 않고 다른 부분만 프리팹에서 가져옴.
///    그래서 총구 위치나 이펙트는 총별 프리팹에서 고치면 전투에 그대로 반영
///  - 장착 총기가 없거나 combatPrefab이 비어 있으면 씬에 배치된 총을 그대로 사용
/// 연동 방법: 씬에 배치할 것 없음. 씬이 열릴 때 CPlayerController가 있으면 자동으로 붙음.
/// </summary>
public class CPlayerWeaponView : MonoBehaviour
{
    #region 상수
    private const string ModelRootPath = "Geo";
    private const string CartridgeRootPath = "Geo/Cartridges_geo";
    private const string CameraPath = "camera1";
    private const string MuzzlePath = "Muzzle";
    private const string FireClipSuffix = "-fire";

    // 발사 간격이 길 때 짧은 발사 동작(권총, 돌격소총 0.25초)을 늘리는 정도
    private const float FireMotionRatio = 0.7f;     // 발사 간격의 70%까지 늘림
    private const float MaxFireMotionTime = 0.5f;   // 최대 0.5초
    #endregion

    #region 내부 변수
    private CPlayerStat _playerStat;
    private CWeaponShooter _shooter;
    private Animator _animator;
    private CWeaponMuzzleFlash _muzzleFlash;
    private Transform _muzzle;
    private CEquipmentManager _manager;
    private float _fireClipLength;
    private float _fireEndTime;
    #endregion

    #region 초기화
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        CPlayerController player = FindObjectOfType<CPlayerController>();

        if (player != null && player.GetComponent<CPlayerWeaponView>() == null)
        {
            player.gameObject.AddComponent<CPlayerWeaponView>();
        }
    }
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        _playerStat = GetComponent<CPlayerStat>();
        _shooter = GetComponent<CWeaponShooter>();
        _animator = GetComponentInChildren<Animator>();

        // 총 모델이 없는 테스트 씬에서는 할 일이 없음
        if (_playerStat == null || _shooter == null || _animator == null || _animator.transform.Find(ModelRootPath) == null)
        {
            enabled = false;
            return;
        }

        _muzzleFlash = GetComponent<CWeaponMuzzleFlash>();
        _muzzle = _animator.transform.Find(MuzzlePath);
    }

    private void Start()
    {
        _shooter.OnFired += HandleFired;
        _manager = CEquipmentManager.Instance;

        if (_manager == null)
        {
            return;
        }

        _manager.OnEquippedGunChanged += Apply;
        Apply(_manager.EquippedGunData);
    }

    private void Update()
    {
        if (!Mathf.Approximately(_animator.speed, 1f) && Time.time >= _fireEndTime)
        {
            _animator.speed = 1f;
        }
    }

    private void OnDestroy()
    {
        if (_shooter != null)
        {
            _shooter.OnFired -= HandleFired;
        }

        if (_manager != null)
        {
            _manager.OnEquippedGunChanged -= Apply;
        }
    }
    #endregion

    #region 커스텀 (private)
    private void Apply(CEquipmentData gun)
    {
        if (gun == null || gun.combatPrefab == null)
        {
            return;
        }

        Transform source = gun.combatPrefab.transform;
        Animator sourceAnimator = source.GetComponent<Animator>();

        if (sourceAnimator == null || sourceAnimator.runtimeAnimatorController == null)
        {
            Debug.LogWarning($"[PlayerWeaponView] {gun.combatPrefab.name}: 프리팹에 Animator Controller가 없습니다.");
            return;
        }

        CopyModels(source, ModelRootPath);
        CopyModels(source, CartridgeRootPath);

        // Controller를 바꾸면 총을 꺼내는 동작(arm)부터 다시 시작하므로, 다른 총일 때만 바꾼다.
        if (_animator.runtimeAnimatorController != sourceAnimator.runtimeAnimatorController)
        {
            _animator.runtimeAnimatorController = sourceAnimator.runtimeAnimatorController;
        }

        _animator.speed = 1f;
        _fireClipLength = GetFireClipLength(_animator.runtimeAnimatorController);

        ApplyCameraPosition(source);
        ApplyMuzzle(source);
    }

    private void ApplyCameraPosition(Transform source)
    {
        Transform sourceCamera = source.Find(CameraPath);
        Transform targetCamera = _animator.transform.Find(CameraPath);

        if (sourceCamera != null && targetCamera != null)
        {
            targetCamera.localPosition = sourceCamera.localPosition;
        }
    }

    /// <summary>
    /// 총구(발사 위치, 발사 이펙트, 조명)를 프리팹의 것으로 바꾼다.
    /// </summary>
    private void ApplyMuzzle(Transform source)
    {
        Transform sourceMuzzle = source.Find(MuzzlePath);

        if (sourceMuzzle == null)
        {
            return;
        }

        Transform oldMuzzle = _muzzle;
        _muzzle = Instantiate(sourceMuzzle, _animator.transform);
        _muzzle.name = MuzzlePath;

        _shooter.SetWeaponVisual(_animator, _muzzle);

        if (_muzzleFlash != null)
        {
            _muzzleFlash.SetMuzzleEffect(_muzzle.GetComponentInChildren<ParticleSystem>(), _muzzle.GetComponentInChildren<Light>());
        }

        if (oldMuzzle != null)
        {
            Destroy(oldMuzzle.gameObject);
        }
    }

    /// <summary>
    /// 원본 프리팹에서 켜져 있는 자식만 씬의 총에서도 켠다. (이름으로 짝을 맞춤)
    /// </summary>
    private void CopyModels(Transform source, string rootPath)
    {
        Transform sourceRoot = source.Find(rootPath);
        Transform targetRoot = _animator.transform.Find(rootPath);

        if (sourceRoot == null || targetRoot == null)
        {
            return;
        }

        foreach (Transform sourceChild in sourceRoot)
        {
            Transform targetChild = targetRoot.Find(sourceChild.name);

            if (targetChild == null)
            {
                continue;
            }

            bool isActive = sourceChild.gameObject.activeSelf;
            targetChild.gameObject.SetActive(isActive);

            if (isActive)
            {
                CopyMaterials(sourceChild, targetChild);
            }
        }
    }

    /// <summary>
    /// 각 총기 프리팹은 자기 총에만 재질이 연결되어 있고 꺼진 총은 비어 있으므로, 원본에서 재질을 가져온다.
    /// </summary>
    private static void CopyMaterials(Transform source, Transform target)
    {
        foreach (Transform sourcePart in source)
        {
            Transform targetPart = target.Find(sourcePart.name);

            if (targetPart != null
                && sourcePart.TryGetComponent(out Renderer sourceRenderer)
                && targetPart.TryGetComponent(out Renderer targetRenderer))
            {
                targetRenderer.sharedMaterials = sourceRenderer.sharedMaterials;
            }
        }
    }

    private static float GetFireClipLength(RuntimeAnimatorController controller)
    {
        foreach (AnimationClip clip in controller.animationClips)
        {
            if (clip.name.EndsWith(FireClipSuffix))
            {
                return clip.length;
            }
        }

        return 0f;
    }

    /// <summary>
    /// 발사 간격에 맞춰 발사 동작의 재생 속도를 바꾼다. 동작이 끝나면 Update에서 원래 속도로 되돌린다.
    ///  - 동작이 간격보다 길면(저격총 등) 다음 발사 전에 끝나도록 빠르게 재생
    ///  - 동작이 간격에 비해 너무 짧으면(권총 등) 순식간에 끝나 보이지 않도록 느리게 재생
    /// </summary>
    private void HandleFired()
    {
        if (_fireClipLength <= 0f)
        {
            return;
        }

        float fireRate = Mathf.Max(0.1f, _playerStat.FinalStat.AttackSpeed) * _shooter.FireRateMultiplier;
        float interval = 1f / fireRate;
        float slowMotionTime = Mathf.Min(interval * FireMotionRatio, MaxFireMotionTime);
        float motionTime = Mathf.Min(Mathf.Max(_fireClipLength, slowMotionTime), interval);

        _animator.speed = _fireClipLength / motionTime;
        _fireEndTime = Time.time + motionTime;
    }
    #endregion
}
