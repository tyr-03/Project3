using System;
using System.Collections.Generic;

/// <summary>
/// [EQ-01] 보유 장비 목록과 장착 상태의 저장용 데이터 (JsonUtility 직렬화 가능)
/// 파일 저장/불러오기는 저장 파트가 담당하며, 이 클래스는 저장할 값만 담는다.
/// 생성: CEquipmentManager.CreateSaveData() / 적용: CEquipmentManager.ApplyData()
/// </summary>
[Serializable]
public class CEquipmentSaveData
{
    #region 필드
    public List<OwnedEquipment> owned = new List<OwnedEquipment>();
    public string equippedGunId;
    #endregion
}
