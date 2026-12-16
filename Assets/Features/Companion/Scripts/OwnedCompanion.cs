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

	/// <summary>
	/// 캠프에서 고른 스킬 성급 (★1~★5). 0 = 선택 안 함 → 해금된 것 중 가장 높은 성급 사용
	/// 패시브(딜러/힐러 ★5, 오퍼레이터)는 선택과 무관하게 항상 적용
	/// </summary>
	public int selectedSkillStar;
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

	#region 커스텀 (public)
	/// <summary>
	/// 실제로 시전할 스킬 성급 (선택이 잠겨 있거나 없으면 가장 높은 해금 성급). 고를 것이 없으면 0
	/// </summary>
	public int GetSkillStar(CSkillData skill)
	{
		return skill != null ? skill.ResolveSelectedStar(Star, selectedSkillStar) : 0;
	}
	#endregion

}
