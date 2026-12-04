using System;
using System.Collections.Generic;

/// <summary>
/// [PT-04] 보유 동료 목록과 파티 편성의 저장용 데이터 (JsonUtility 직렬화 가능)
/// 파일 저장/불러오기는 저장 파트가 담당하며, 이 클래스는 저장할 값만 담는다.
/// 생성: CPartyManager.CreateSaveData() / 적용: CPartyManager.ApplyData()
/// </summary>
[Serializable]
public class CPartySaveData
{
    #region 필드
    public List<OwnedCompanion> owned = new List<OwnedCompanion>();
    public string[] slotIds = new string[CPartyData.SlotCount];
    #endregion
}
