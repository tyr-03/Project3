using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 좀비 머리 위 HP바
/// </summary>
public class CEnemyHpBar : MonoBehaviour
{
	#region Inspector
	[Header("References")]
	[SerializeField] private CEnemyController _enemy;
	[SerializeField] private GameObject _barRoot;
	[SerializeField] private Image _fillImage;
	[SerializeField] private Image _delayedFillImage;

	[Header("Options")]
	[SerializeField] private bool _hideWhenFull = true;
	[SerializeField] private float _delayedLerpSpeed = 5.0f;
	#endregion

	#region Fields
	private Camera _mainCamera;
	private float _targetRatio = 1.0f;
    #endregion

    private void Awake()
    {
        if (_enemy == null)
		{
			_enemy = GetComponentInParent<CEnemyController>();
		}

		if (_enemy == null || _barRoot == null || _fillImage == null)
		{
			Debug.LogError($"{gameObject.name}: CEnemyHpBar 필수 참조가 누락되었습니다.");
			enabled = false;
			return;
		}

		_mainCamera = Camera.main;
    }

    private void OnEnable()
    {
        if (_enemy == null)
		{
			return;
		}

		_enemy.OnHpChanged += HandleHpChanged;
		SyncImmediate(_enemy.CurrentHp, _enemy.MaxHp);
    }

    private void OnDisable()
    {
        if (_enemy != null)
		{
			_enemy.OnHpChanged -= HandleHpChanged;
		}
    }

    private void LateUpdate()
    {
        if (!_barRoot.activeSelf)
		{
			return;
		}

		UpdateBillboard();
		UpdateDelayedFill();
    }

	private void HandleHpChanged(float currentHp, float maxHp)
	{
		float ratio = maxHp > 0.0f ? Mathf.Clamp01(currentHp / maxHp) : 0.0f;
		_targetRatio = ratio;
		_fillImage.fillAmount = ratio;

		if (_delayedFillImage != null && _delayedFillImage.fillAmount < ratio)
		{
			_delayedFillImage.fillAmount = ratio;
		}

		UpdateVisibility(ratio);
	}

	private void SyncImmediate(float currentHp, float maxHp)
	{
		float ratio = maxHp > 0.0f ? Mathf.Clamp01(currentHp / maxHp) : 0.0f;
		_targetRatio = ratio;
		_fillImage.fillAmount = ratio;

		if (_delayedFillImage != null)
		{
			_delayedFillImage.fillAmount = ratio;
		}

		UpdateVisibility(ratio);
	}

	private void UpdateVisibility(float ratio)
	{
		bool shouldShow = ratio > 0.0f && (!_hideWhenFull || ratio < 0.999f);

		if (_barRoot.activeSelf != shouldShow)
		{
			_barRoot.SetActive(shouldShow);
		}

		if (shouldShow)
		{
			UpdateBillboard();
		}
	}

	private void UpdateBillboard()
	{
		if (_mainCamera == null)
		{
			_mainCamera = Camera.main;
			if (_mainCamera == null)
			{
				return;
			}
		}

		transform.rotation = _mainCamera.transform.rotation;
	}

	private void UpdateDelayedFill()
	{
		if (_delayedFillImage == null)
		{
			return;
		}

		if (_delayedFillImage.fillAmount > _targetRatio)
		{
			_delayedFillImage.fillAmount = Mathf.MoveTowards
			(
				_delayedFillImage.fillAmount,
				_targetRatio,
				_delayedLerpSpeed * Time.deltaTime
			);
		}
	}
}
