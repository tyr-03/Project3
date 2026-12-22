using UnityEngine;

/// <summary>
/// CWeaponShooter.OnFired 이벤트 구독시켜 사격 시 총구 파티클 구현
/// </summary>
public class CWeaponMuzzleFlash : MonoBehaviour
{
	#region Inspector
	[Header("References")]
	[SerializeField] private CWeaponShooter _shooter;
	[SerializeField] private ParticleSystem _muzzleParticle;
	[SerializeField] private Light _muzzleLight;
	[SerializeField] private Transform _flashVisual;

	[Header("Light Flash Settings")]
	[SerializeField] private float _peakIntensity = 5.0f;
	[SerializeField] private float _intensityRandomRatio = 0.2f;
	[SerializeField] private float _lightDuration = 0.06f;

	[Header("Visual Flash Settings")]
	[SerializeField] private float _visualDuration = 0.045f;
	[SerializeField] private bool _randomizeZRotation = true;
	#endregion

	#region Fields
	private float _lightTimer;
	private float _visualTimer;
	private float _currentPeakIntensity;
    #endregion

    private void Awake()
    {
        if (_shooter == null)
		{
			_shooter = GetComponentInParent<CWeaponShooter>();
		}

		TurnOffImmediate();
    }

    private void OnEnable()
    {
        if (_shooter != null)
		{
			_shooter.OnFired += HandleFired;
		}
    }

    private void OnDisable()
    {
        if (_shooter != null)
		{
			_shooter.OnFired -= HandleFired;
		}

		TurnOffImmediate();
    }

	public void SetMuzzleEffect(ParticleSystem muzzleParticle, Light muzzleLight, Transform flashVisual = null)
	{
        TurnOffImmediate();

		_muzzleParticle = muzzleParticle;
		_muzzleLight = muzzleLight;
		_flashVisual = flashVisual;

        TurnOffImmediate();
    }

    private void Update()
    {
		UpdateLight();
		UpdateFlashVisual();
    }

	private void HandleFired()
	{
		PlayParticle();
		TriggerLight();
		TriggerFlashVisual();
	}

	private void PlayParticle()
	{
		if (_muzzleParticle == null)
		{
			return;
		}

		if (_randomizeZRotation)
		{
			Vector3 euler = _muzzleParticle.transform.localEulerAngles;
			euler.z = Random.Range(0.0f, 360.0f);
			_muzzleParticle.transform.localEulerAngles = euler;
		}

		_muzzleParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
		_muzzleParticle.Play(true);
	}

	private void TriggerLight()
	{
		if (_muzzleLight == null || _lightDuration <= 0.0f)
		{
			return;
		}

		float variance = Random.Range(1.0f - _intensityRandomRatio, 1.0f + _intensityRandomRatio);
		_currentPeakIntensity = Mathf.Max(0.1f, _peakIntensity * variance);
		_lightTimer = _lightDuration;

		_muzzleLight.intensity = _currentPeakIntensity;
		_muzzleLight.enabled = true;
	}

	private void TriggerFlashVisual()
	{
		if (_flashVisual == null || _visualDuration <= 0.0f)
		{
			return;
		}

		if (_randomizeZRotation)
		{
			Vector3 euler = _flashVisual.localEulerAngles;
			euler.z = Random.Range(0.0f, 360.0f);
			_flashVisual.localEulerAngles = euler;
		}

		_visualTimer = _visualDuration;
		_flashVisual.gameObject.SetActive(true);
	}

	private void UpdateLight()
	{
		if (_muzzleLight == null || !_muzzleLight.enabled)
		{
			return;
		}

		_lightTimer -= Time.deltaTime;
		if (_lightTimer <= 0.0f)
		{
			_muzzleLight.intensity = 0.0f;
			_muzzleLight.enabled = false;
			return;
		}

		float t = _lightTimer / _lightDuration;
		_muzzleLight.intensity = _currentPeakIntensity * (t * t);
	}

	private void UpdateFlashVisual()
	{
		if (_flashVisual == null || !_flashVisual.gameObject.activeSelf)
		{
			return;
		}

		_visualTimer -= Time.deltaTime;
		if (_visualTimer <= 0.0f)
		{
			_flashVisual.gameObject.SetActive(false);
		}
	}

	private void TurnOffImmediate()
	{
		_lightTimer = 0.0f;
		_visualTimer = 0.0f;

		if (_muzzleLight != null)
		{
			_muzzleLight.intensity = 0.0f;
			_muzzleLight.enabled = false;
		}

		if (_flashVisual != null)
		{
			_flashVisual.gameObject.SetActive(false);
		}
	}
}
