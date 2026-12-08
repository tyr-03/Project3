using System;

/// <summary>
/// [EQ-01] 플레이어가 보유한 장비 1개 (저장 대상)
/// 정적 데이터(총기 종류, 기본 스탯 등)는 ID로 CGameDatabase에서 조회
/// </summary>
[Serializable]
public class OwnedEquipment
{
    #region 내부 변수
    public string equipmentId;
    public UpgradeState upgrade;
    #endregion

    #region 생성자
    public OwnedEquipment(CEquipmentData data)
    {
        equipmentId = data.Id;
        upgrade = new UpgradeState(data.Id, data.StartStar); // 등급별 시작 성급, 레벨 1
    }
    #endregion

    #region 프로퍼티
    public int Level => upgrade.level;
    public int Star => upgrade.star;
    #endregion
}
