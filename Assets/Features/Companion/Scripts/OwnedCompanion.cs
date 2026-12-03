using System;

/// <summary>
/// 플레이어가 보유한 동료 1명 (저장 대상)
/// 정적 데이터(등급, 유형, 스킬 등)는 ID로 CGameDatabase에서 조회
/// </summary>
[Serializable]
public class OwnedCompanion
{
	#region 내부 변수
	public string companionId;
	public UpgradeState upgrade;
	#endregion

	#region 생성자
	public OwnedCompanion(CCompanionData data)
	{
		companionId = data.Id;
		upgrade = new UpgradeState(data.Id, data.StartStar); // 등급별 시작 성급, 레벨 1
	}
	#endregion

	#region 프로퍼티
	public int Level => upgrade.level;
	public int Star => upgrade.star;
	#endregion

}
