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
    public List<TargetPrioritySaveData> targetPriorities = new List<TargetPrioritySaveData>();
    #endregion
}

/// <summary>
/// 동료 1명의 대상 우선순위 (JsonUtility가 Dictionary를 저장하지 못해 목록으로 저장)
/// </summary>
[Serializable]
public class TargetPrioritySaveData
{
    public string companionId;
    public ETargetPriority priority;
}
