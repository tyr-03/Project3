using System.Collections.Generic;
using UnityEngine;


[CreateAssetMenu(menuName = "GameData/Skill", fileName = "Skill_")]
public class CSkillData : ScriptableObject, IDataId
{
    #region 인스펙터
    [SerializeField] private string _skillId;
    
    public string displayName;

    [TextArea] public string description;

    [Header("기본 수치")]
    public float cooldown = 10f;   // 초
    public float duration = 0f;    // 초 (쉴드, 장판 등)
    public float value = 0f;       // 기본 효과 수치 (회복량/데미지 등)
    public float range = 0f;       // 효과 범위

    [Header("성급별 해금 효과 (★1~★5)")]
    public List<StarUnlock> starUnlocks = new List<StarUnlock>();
    #endregion

    #region 프로퍼티
    public string Id => _skillId;
    #endregion

    // 현재 성급까지 해금된 효과 목록
    public List<StarUnlock> GetUnlocksUpTo(int star)
    {
        var result = new List<StarUnlock>();

        foreach (var u in starUnlocks)
        {
            if (u.star <= star)
            {
                result.Add(u);
            }
        }

        return result;
    }
}