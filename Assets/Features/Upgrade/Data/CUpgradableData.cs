using UnityEngine;

/// <summary>
/// [CM-01] 동료 / 총기 / 방어구가 공유하는 강화 대상 기반 SO
/// </summary>
public abstract class CUpgradableData : ScriptableObject, IDataId
{
	#region 인스펙터
	[Header("공통")]
	[SerializeField] private string _id;

    [Tooltip("화면에 그대로 나오는 이름. 띄어쓰기 포함 한국어 7자(띄어쓰기가 없으면 6자), 영어 10자, 일본어 6자, 중국어 6자까지")]
    public string displayName;
	public Grade grade;
	public Sprite icon;
	public CUpgradeTableData upgradeTable;
	#endregion

	#region 프로퍼티
	public string Id => _id;

	/// <summary>
	/// 등급별 시작 성급
	/// ex) C=1성, R=2성, SR=3성, SSR=4성
	/// </summary>
	public int StartStar
	{
		get
		{
			switch (grade)
			{
				case Grade.C:
					return 1;

				case Grade.R:
                    return 2;

                case Grade.SR:
                    return 3;

                case Grade.SSR:
                    return 4;

                default:
                    return 1;
            }
		}
	}
	#endregion

}
