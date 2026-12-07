using System.Collections.Generic;
using UnityEngine;

public class CCombatSandboxTester : MonoBehaviour
{
	#region Inspector
	[Header("Core References")]
	[SerializeField] private CCombatManager _combatManager;
	[SerializeField] private CPlayerController _player;
	[SerializeField] private CPlayerStat _playerStat;
	[SerializeField] private CStageDataSO _testStage;

	[Header("Skill Test Prefabs")]
	[SerializeField] private CSkillHitbox _fireballPrefab;
	[SerializeField] private CSkillHitbox _windAreaPrefab;

	[Header("Options")]
	[SerializeField] private bool _autoStartOnPlay = true;
	#endregion

	#region Fields
	private bool _isBuffActive;
	private readonly List<CEnemyController> _chainBuffer = new List<CEnemyController>(8);
    #endregion

    private void Awake()
    {
		#region NullCheck
		if (_combatManager == null || _player == null || _playerStat == null || _testStage == null)
		{
			Debug.LogError($"{gameObject.name}: 테스트 필수 참조가 누락되었습니다.");
			enabled = false;
			return;
		}
		#endregion
	}

    private void OnEnable()
    {
		_combatManager.OnProgressChanged += HandleProgressChanged;
		_combatManager.OnStageCleared += HandleStageCleared;
		_combatManager.OnStageFailed += HandleStageFailed;
		_player.OnHpChanged += HandlePlayerHpChanged;

		if (_combatManager.DamagePipeline != null)
		{
			_combatManager.DamagePipeline.OnDamageApplied += HandleDamageApplied;
		}
    }

    private void OnDisable()
    {
        _combatManager.OnProgressChanged -= HandleProgressChanged;
		_combatManager.OnStageCleared -= HandleStageCleared;
		_combatManager.OnStageFailed -= HandleStageFailed;
		_player.OnHpChanged -= HandlePlayerHpChanged;

		if (_combatManager.DamagePipeline != null)
		{
			_combatManager.DamagePipeline.OnDamageApplied -= HandleDamageApplied;
		}
    }

    private void Start()
    {
		_combatManager.DamagePipeline.OnDamageApplied -= HandleDamageApplied;
		_combatManager.DamagePipeline.OnDamageApplied += HandleDamageApplied;

		if (_autoStartOnPlay)
		{
			StartTestStage();
		}
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
		{
			StartTestStage();
		}

		if (Input.GetKeyDown(KeyCode.Alpha1))
		{
			CastFireballWithKnockback();
		}

		if (Input.GetKeyDown(KeyCode.Alpha2))
		{
			CastWindDotArea();
		}

		if (Input.GetKeyDown(KeyCode.Alpha3))
		{
			CastChainLightning();
		}

		if (Input.GetKeyDown(KeyCode.Alpha4))
		{
			CastHealerSupport();
		}

		if (Input.GetKeyDown(KeyCode.Alpha5))
		{
			ToggleAttackPercentBuff();
		}
    }

	[ContextMenu("0. Start Test Stage (Space)")]
	public void StartTestStage()
	{
		Debug.Log($"=== 테스트 시작 ===");
		_combatManager.StartStage(_testStage);
	}

	[ContextMenu("1. Cast Fireball + Knockback (Key 1)")]
	public void CastFireballWithKnockback()
	{
		if (_fireballPrefab == null)
		{
			return;
		}

		IDamageable target = _combatManager.GetCachedNearestEnemy(25.0f);
		if (target == null)
		{
			Debug.Log("[Skill] 사거리 내 적이 없어 파이어볼을 취소했습니다.");
			return;
		}

		CSkillHitbox hitbox = Instantiate(_fireballPrefab, target.Transform.position, Quaternion.identity);
		CombatStatData stat = _playerStat.FinalStat;

		hitbox.OnSkillHitTarget += HandleFireballHit;

		DamageContext context = new DamageContext
		{
			Attacker = _player.gameObject,
			SourceType = EDamageSourceType.ActiveSkill,
			Tags = EDamageTag.CanCrit,
			BaseDamage = stat.Attack,
			DamageMultiplier = 2.5f,
			CritChance = stat.CritChance,
			CritDamageMultiplier = stat.CritDamageMultiplier,
			ArmorPenetration = stat.ArmorPenetration
		};

		hitbox.Activate
		(
			_combatManager.DamagePipeline,
			in context,
			0.2f,
			0.0f,
			true,
			ReleaseTempHitbox
		);

		Debug.Log($"[Skill 1] 파이어볼 시전");
	}

	[ContextMenu("2. Cast Wind Dot Area (Key2)")]
	public void CastWindDotArea()
	{
		if (_windAreaPrefab == null)
		{
			return;
		}

		IDamageable target = _combatManager.GetCachedNearestEnemy(25.0f);
		Vector3 spawnPos = target != null ? target.Transform.position
			: _player.Transform.position + (_player.Transform.forward * 8.0f);

		CSkillHitbox hitbox = Instantiate(_windAreaPrefab, spawnPos, Quaternion.identity);
		CombatStatData stat = _playerStat.FinalStat;

		DamageContext context = new DamageContext
		{
			Attacker = _player.gameObject,
			SourceType = EDamageSourceType.AreaDot,
			Tags = EDamageTag.CanCrit,
			BaseDamage = stat.Attack,
			DamageMultiplier = 0.6f,
			CritChance = stat.CritChance,
			CritDamageMultiplier = stat.CritDamageMultiplier
		};

		hitbox.Activate
		(
			_combatManager.DamagePipeline,
			in context,
			3.0f,
			0.5f,
			true,
			ReleaseTempHitbox
		);

		Debug.Log("[Skill 2] 바람 장판(3초 / 0.5초 틱)");
	}

	[ContextMenu("3. Cast Chain Lightning (Key 3)")]
	private void CastChainLightning()
	{
		IReadOnlyList<CEnemyController> enemies = _combatManager.ActiveEnemies;
		_chainBuffer.Clear();

		int maxTargets = Mathf.Min(3, enemies.Count);
		for (int i = 0; i < maxTargets; i++)
		{
			if (enemies[i] != null && enemies[i].IsAlive)
			{
				_chainBuffer.Add(enemies[i]);
			}
		}

		CombatStatData stat = _playerStat.FinalStat;
		for (int i = 0; i < _chainBuffer.Count; i++)
		{
			CEnemyController enemy = _chainBuffer[i];
			DamageContext context = new DamageContext
			{
				Attacker = _player.gameObject,
				Target = enemy,
				SourceType = EDamageSourceType.ActiveSkill,
				Tags = EDamageTag.CanCrit,
				BaseDamage = stat.Attack,
				DamageMultiplier = 1.5f,
				CritChance = stat.CritChance,
				CritDamageMultiplier = stat.CritDamageMultiplier,
				HitPoint = enemy.Transform.position
			};

			Debug.LogError($"[Skill 3] 스태틱 시전 (대상 {_chainBuffer.Count}명)");
		}
	}

	[ContextMenu("4. Cast Healer Buff (Key 4)")]
	public void CastHealerSupport()
	{
		_player.Heal(30.0f);
		_player.AddShield(25.0f);
		Debug.Log($"[Skill 4] 힐+쉴드 적용 → HP: {_player.CurrentHp:F1}, Shield: {_player.CurrentShield:F1}");
	}

	[ContextMenu("5. Toggle + 50% Attack Buff (Key 5)")]
	public void ToggleAttackPercentBuff()
	{
		_isBuffActive = !_isBuffActive;
		StatPercentData percent = new StatPercentData
		{
			AttackPercent = _isBuffActive ? 0.5f : 0.0f
		};

		_playerStat.SetBuffStat(default, percent);
		Debug.Log($"[Buff 5] 공격력 +50% 버프 {(_isBuffActive ? "ON" : "OFF")} → 최종 공격력: {_playerStat.FinalStat.Attack:F1}");
	}

	private void HandleFireballHit(IDamageable target, Vector3 hitPoint)
	{
		if (target is CEnemyController enemy)
		{
			Vector3 pushDir = (enemy.Transform.position - _player.Transform.position).normalized;
			enemy.ApplyKnockback(pushDir, 3.0f);
		}
	}

	private void ReleaseTempHitbox(CSkillHitbox hitbox)
	{
		if (hitbox != null)
		{
			Destroy(hitbox.gameObject);
		}
	}

	private void HandleDamageApplied(DamageContext context)
	{
		string critText = context.IsCritical ? " [CRIT!]" : string.Empty;
		string targetName = context.Target != null ? context.Target.Transform.name : "Unknown";
		Debug.Log($"[{context.SourceType}] → {targetName} | DMG: {context.FinalDamage:F1}{critText}");
	}

	private void HandleProgressChanged(float progress)
	{
		Debug.Log($"[Stage] 진행도: {progress * 100.0f:F0}% (상태: {_combatManager.State})");
	}

	private void HandlePlayerHpChanged(float current, float max)
	{
		Debug.Log($"[Player] HP: {current:F1} / {max:F1} (Shield: {_player.CurrentShield:F1})");
	}

	private void HandleStageCleared(CStageDataSO stage, int earnedGold)
	{
		Debug.Log($"=== {stage.FloorIndex}층 클리어! 흭득 복제물질: {earnedGold} ===");
	}

	private void HandleStageFailed(CStageDataSO stage, int earnedGold)
	{
        Debug.Log($"=== {stage.FloorIndex}층 실패! 유지된 복제물질: {earnedGold} ===");
    }
}
