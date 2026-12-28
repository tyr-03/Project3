using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 좀비를 클릭시 일점사 우선 타겟으로 지정
/// </summary>
public class CCombatTargetSelector : MonoBehaviour
{
	#region Inspector
	[Header("References")]
	[SerializeField] private CCombatManager _combatManager;
	[SerializeField] private Camera _targetCamera;

	[Header("Click Detection")]
	[SerializeField] private LayerMask _enemyLayerMask;
	[SerializeField] private float _maxRayDistance = 60.0f;
	[Tooltip("Raycast가 빗나갔을 시 보조로 감지할 반경")]
	[SerializeField] private float _assistSphereRadius = 0.35f;
	[Tooltip("이미 지정한 적 다시 클릭시 타겟 지정 해제 여부")]
	[SerializeField] private bool _toggleOffOnSameTarget = false;
    #endregion

    private void Awake()
    {
        if (_combatManager == null)
		{
			TryGetComponent(out _combatManager);
		}

		if (_targetCamera == null)
		{
			_targetCamera = Camera.main;
		}
    }

    private void Update()
    {
        if (_combatManager == null || !_combatManager.IsCombatActive)
		{
			return;
		}

		if (!TryGetClickScreenPosition(out Vector2 screenPos, out int pointerId))
		{
			return;
		}

		if (IsPointOverUI(pointerId))
		{
			Debug.Log("[TargetSelector] UI에 클릭 막힘");
			return;
		}

		TrySelectEnemyAt(screenPos);
    }

	private bool TryGetClickScreenPosition(out Vector2 screenPos, out int pointerId)
	{
		if (Input.touchCount > 0)
		{
			Touch touch = Input.GetTouch(0);
			if (touch.phase == TouchPhase.Began)
			{
				screenPos = touch.position;
				pointerId = touch.fingerId;
				return true;
			}
		}

		if (Input.GetMouseButtonDown(0))
		{
			screenPos = Input.mousePosition;
			pointerId = -1;
			return true;
		}

		screenPos = default;
		pointerId = -1;
		return false;
	}

	private bool IsPointOverUI(int pointerId)
	{
		if (EventSystem.current == null)
		{
			return false;
		}

		return pointerId >= 0
			? EventSystem.current.IsPointerOverGameObject(pointerId)
			: EventSystem.current.IsPointerOverGameObject();
	}

	private void TrySelectEnemyAt(Vector2 screenPos)
	{
		if (_targetCamera == null)
		{
			_targetCamera = Camera.main;
			if (_targetCamera == null)
			{
				return;
			}
		}

		Ray ray = _targetCamera.ScreenPointToRay(screenPos);
		CEnemyController clickedEnemy = FindEnemyAlongRay(ray);
		
		if (clickedEnemy == null || !clickedEnemy.IsAlive)
		{
			Debug.Log($"[TargetSelector] 클릭 감지 됐으나 적 미검출");
			return;
		}

		if (_toggleOffOnSameTarget && _combatManager.PriorityTarget == clickedEnemy)
		{
			_combatManager.ClearPriorityTarget();
			return;
		}

		Debug.Log($"[TargetSelector] 타겟 지정 성공: {clickedEnemy.name}, 플레이어와 거리: {Vector3.Distance(clickedEnemy.transform.position, _combatManager.transform.position):F1}");
		_combatManager.SetPriorityTarget(clickedEnemy);
	}

	private CEnemyController FindEnemyAlongRay(Ray ray)
	{
		if (Physics.Raycast(ray, out RaycastHit directHit, _maxRayDistance, _enemyLayerMask, QueryTriggerInteraction.Collide))
		{
			CEnemyController directEnemy = directHit.collider.GetComponentInParent<CEnemyController>();
			if (directEnemy != null && directEnemy.IsAlive)
			{
				return directEnemy;
			}
		}

		if (_assistSphereRadius > 0.0f &&
			Physics.SphereCast(ray, _assistSphereRadius, out RaycastHit assistHit, _maxRayDistance, _enemyLayerMask, QueryTriggerInteraction.Collide))
		{
			CEnemyController assistEnemy = assistHit.collider.GetComponentInParent<CEnemyController>();
			if (assistEnemy != null && assistEnemy.IsAlive)
			{
				return assistEnemy;
			}
		}

		return null;
	}
}
