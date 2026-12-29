using System;
using UnityEngine;

/// <summary>
/// [총별 총알 모양] 총 종류에 맞는 총알 모델 하나만 켜고, 꼬리(Trail Renderer)의 굵기와 길이를 맞춘다.
/// 판정과 이동은 CProjectile이 하고, 이 컴포넌트는 보이는 모습만 담당한다.
/// </summary>
public class CProjectileAmmoVisual : MonoBehaviour
{
	[Serializable]
	private struct AmmoVisual
	{
		public GunType gunType;
		[Tooltip("이 총을 쏠 때 켤 총알 모델 (Ammo_ 프리팹)")]
		public GameObject model;
		[Tooltip("꼬리 길이 (m). 총알 속도가 달라도 이 길이로 보인다.")]
		[Min(0.0f)] public float trailLength;
		[Tooltip("꼬리 굵기 (m)")]
		[Min(0.0f)] public float trailWidth;
	}

	#region 인스펙터
	[SerializeField] private TrailRenderer _trail;
	[SerializeField] private AmmoVisual[] _ammoVisuals;
	[Tooltip("발사 속도가 0(프리팹 기본 속도)일 때 꼬리 길이 계산에 쓰는 속도. CProjectile의 Speed와 같게 둔다.")]
	[SerializeField] private float _defaultSpeed = 22.0f;
	#endregion

	/// <summary>
	/// 발사할 때마다 호출한다. 풀에서 재사용되므로 이전 총알의 꼬리도 여기서 지운다.
	/// </summary>
	public void Apply(GunType gunType, float projectileSpeed)
	{
		float speed = projectileSpeed > 0.0f ? projectileSpeed : _defaultSpeed;

		for (int i = 0; i < _ammoVisuals.Length; i++)
		{
			AmmoVisual visual = _ammoVisuals[i];
			bool isMatch = visual.gunType == gunType;

			if (visual.model != null)
			{
				visual.model.SetActive(isMatch);
			}

			if (isMatch && _trail != null && speed > 0.0f)
			{
				// Trail Renderer는 길이가 아니라 시간으로 꼬리를 남기므로 속도로 나눈다
				_trail.time = visual.trailLength / speed;
				_trail.widthMultiplier = visual.trailWidth;
			}
		}

		if (_trail != null)
		{
			_trail.Clear();
		}
	}
}
