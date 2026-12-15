using System;
using System.Collections.Generic;

/// <summary>
/// 스테이지 진행도 및 컨텐츠 해금 저장용 데이터
/// 생성: CStageProgressManager.CreateSaveData() / 적용: CStageProgressManager.ApplyData()
/// </summary>
[Serializable]
public class CStageProgressSaveData
{
    public int highestClearedFloor = -1;
    public List<string> unlockedFeatureIds = new List<string>();
}
