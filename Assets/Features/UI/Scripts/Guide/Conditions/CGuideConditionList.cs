using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 조건 여러 개를 어떻게 볼지
/// </summary>
public enum EGuideMatch
{
    [InspectorName("모두")]
    All,
    [InspectorName("하나라도")]
    Any
}

/// <summary>
/// 조건 묶음. 모두 맞아야 하는지, 하나라도 맞으면 되는지를 정한다.
/// 사용 방법
///  - 안내의 시작 조건과 단계의 넘어가는 조건에 쓴다. IsMet(context)으로 확인한다. 비어 있으면 맞는 것으로 본다.
/// </summary>
[Serializable]
public class CGuideConditionList
{
    #region 인스펙터
    [SerializeField] private EGuideMatch _match;
    [SerializeReference] private List<CGuideCondition> _conditions = new List<CGuideCondition>();
    #endregion

    #region 프로퍼티
    public bool IsEmpty => _conditions.Count == 0;
    #endregion

    public bool IsMet(CGuideContext context)
    {
        if (IsEmpty)
        {
            return true;
        }

        bool isAny = _match == EGuideMatch.Any;

        for (int i = 0; i < _conditions.Count; i++)
        {
            // 하나라도: 맞는 것을 찾으면 끝 / 모두: 틀린 것을 찾으면 끝
            if (_conditions[i] != null && _conditions[i].IsMet(context) == isAny)
            {
                return isAny;
            }
        }

        return !isAny;
    }

    /// <summary>
    /// 전투 승리 조건이 들어 있는지
    /// </summary>
    public bool HasWinCondition()
    {
        for (int i = 0; i < _conditions.Count; i++)
        {
            if (_conditions[i] is CGuideWinCondition)
            {
                return true;
            }
        }

        return false;
    }
}
