using System;
using UnityEngine;

/// <summary>
/// 기다리기 시작한 뒤 스킬을 정한 횟수만큼 썼는지
/// </summary>
[Serializable]
public class CGuideSkillCondition : CGuideCondition
{
    #region 인스펙터
    [SerializeField] private int _count = 1;
    #endregion

    public override string MenuName => "스킬 사용";

    public override bool IsMet(CGuideContext context)
    {
        return context.WaitSkillCount >= _count;
    }
}
