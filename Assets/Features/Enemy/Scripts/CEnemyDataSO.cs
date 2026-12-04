using UnityEngine;

[CreateAssetMenu(fileName = "EnemyData", menuName = "ScriptableObjects/Enemy/EnemyData")]
public class CEnemyDataSO : ScriptableObject
{
	#region Inspector
	[Header("Identity")]
	[SerializeField] private string _enemyId;
	[SerializeField] private EEnemyType _enemyType;
	[SerializeField] protected GameObject _visualPrefab;

	[Header("Base Stats")]
	[SerializeField]
	private EnemyStatData _baseStat = new EnemyStatData
	{
		MaxHp = 100.0f,
		Attack = 10.0f,
		AttackSpeed = 1.0f,
		MoveSpeed = 2.0f,
		AttackRange = 1.5f,
		Defense = 0.0f
	};

	[Header("Reward")]
	[SerializeField] private int _goldReward = 10;
	#endregion

	#region Properties
	public string EnemyId => _enemyId;
	public EEnemyType EnemyType => _enemyType;
	public GameObject VisualPrefab => _visualPrefab;
	public EnemyStatData BaseStat => _baseStat;
	public int GoldReward => _goldReward;
	#endregion
}
