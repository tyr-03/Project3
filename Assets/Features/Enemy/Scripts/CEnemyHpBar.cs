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

	[Header("Armor References")]
	[SerializeField] private GameObject _armorBarRoot;
	[SerializeField] private Image _armorFillImage;

	[Header("Target Mark")]
	[SerializeField] private GameObject _targetMarkRoot;

	[Header("Options")]
	[SerializeField] private bool _hideWhenFull = true;
	[SerializeField] private float _delayedLerpSpeed = 5.0f;
	#endregion

	#region Fields
	private Camera _mainCamera;
	private float _targetRatio = 1.0f;
	private bool _hasActiveArmor;
	private bool _isTargeted;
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
		_enemy.OnArmorChanged += HandleArmorChanged;
		_enemy.OnTargetedChanged += HandleTargetedChanged;

		SyncImmediate(_enemy.CurrentHp, _enemy.MaxHp, _enemy.CurrentArmor, _enemy.MaxArmor, _enemy.IsTargeted);
    }

    private void OnDisable()
    {
        if (_enemy != null)
		{
			_enemy.OnHpChanged -= HandleHpChanged;
			_enemy.OnArmorChanged -= HandleArmorChanged;
			_enemy.OnTargetedChanged -= HandleTargetedChanged;
		}
    }

    private void LateUpdate()
    {
		bool anyVisible = _barRoot.activeSelf || (_targetMarkRoot != null && _targetMarkRoot.activeSelf);
		if (!anyVisible)
		{
			return;
		}

		UpdateBillboard();

        if (!_barRoot.activeSelf)
		{
			UpdateDelayedFill();
		}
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

	private void HandleArmorChanged(float currentArmor, float maxArmor)
	{
		_hasActiveArmor = maxArmor > 0.0f && currentArmor > 0.0f;
		float armorRatio = maxArmor > 0.0f ? Mathf.Clamp01(currentArmor / maxArmor) : 0.0f;

		if (_armorFillImage != null)
		{
			_armorFillImage.fillAmount = armorRatio;
		}

		if (_armorBarRoot != null)
		{
			_armorBarRoot.SetActive(_hasActiveArmor);
		}

		UpdateVisibility(_targetRatio);
	}

	private void HandleTargetedChanged(bool isTargeted)
	{
		_isTargeted = isTargeted;

		if (_targetMarkRoot != null)
		{
			_targetMarkRoot.SetActive(_isTargeted && _targetRatio > 0.0f);
		}

		if (_isTargeted)
		{
			UpdateBillboard();
		}
	}

	private void SyncImmediate(float currentHp, float maxHp, float currentArmor, float maxArmor, bool isTargeted)
	{
		_hasActiveArmor = maxArmor > 0.0f && currentArmor > 0.0f;
		_isTargeted = isTargeted;

		if (_armorFillImage != null)
		{
			_armorFillImage.fillAmount = maxArmor > 0.0f ? Mathf.Clamp01(currentArmor / maxArmor) : 0.0f;
		}

		if (_armorBarRoot != null)
		{
			_armorBarRoot.SetActive(_hasActiveArmor);
		}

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
		bool isAlive = ratio > 0.0f;

		bool shouldShowBar = isAlive && (!_hideWhenFull || ratio < 0.999f || _hasActiveArmor || _enemy.MaxArmor > 0.0f);

		if (_barRoot.activeSelf != shouldShowBar)
		{
			_barRoot.SetActive(shouldShowBar);
		}

		if (_armorBarRoot != null && !isAlive)
		{
			_armorBarRoot.SetActive(false);
		}

		if (_targetMarkRoot != null)
		{
			bool shouldShowMark = isAlive && _isTargeted;
			if (_targetMarkRoot.activeSelf != shouldShowMark)
			{
				_targetMarkRoot.SetActive(shouldShowMark);
			}
		}

		if (shouldShowBar || _isTargeted && isAlive)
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
