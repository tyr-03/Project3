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
    public float cooldown = 10f;   // 초. 등급별 감소 전 기본값 (실제 쿨타임은 CCompanionData.SkillCooldown)
    public float duration = 0f;    // 초 (쉴드, 장판 등)
    public float value = 0f;       // 기본 효과 수치 (회복량/데미지 등)
    public float range = 0f;       // 효과 범위

    [Header("상시 효과 (SK-06 오퍼레이터)")]
    [Tooltip("켜면 시전/쿨타임 없이 파티에 편성되어 있는 동안 버프가 항상 적용됨")]
    public bool isPassive = false;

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

    #region 캠프 스킬 선택
    /// <summary>
    /// 캠프에서 고를 수 있는 액티브 효과 목록 (현재 성급까지 해금, 패시브 제외, 성급 순)
    /// 상시 효과 스킬(오퍼레이터)은 고를 것이 없으므로 빈 목록
    /// </summary>
    public List<StarUnlock> GetSelectableUnlocks(int star)
    {
        List<StarUnlock> result = new List<StarUnlock>();

        if (isPassive)
        {
            return result;
        }

        foreach (StarUnlock u in starUnlocks)
        {
            if (u.star <= star && !u.isPassive)
            {
                result.Add(u);
            }
        }

        result.Sort((a, b) => a.star.CompareTo(b.star));
        return result;
    }

    /// <summary>
    /// 선택하지 않아도 적용되는 패시브 효과 목록 (현재 성급까지 해금된 것만, 성급 순)
    /// 같은 효과가 여러 성급에 있으면 가장 높은 성급 항목만 남긴다.
    /// </summary>
    public List<StarUnlock> GetPassiveUnlocks(int star)
    {
        List<StarUnlock> sorted = new List<StarUnlock>();

        foreach (StarUnlock u in starUnlocks)
        {
            if (u.star <= star && (isPassive || u.isPassive))
            {
                sorted.Add(u);
            }
        }

        sorted.Sort((a, b) => a.star.CompareTo(b.star));

        Dictionary<SkillEffectType, int> indexByEffect = new Dictionary<SkillEffectType, int>();
        List<StarUnlock> result = new List<StarUnlock>();

        foreach (StarUnlock u in sorted)
        {
            if (indexByEffect.TryGetValue(u.effect, out int index))
            {
                result[index] = u;
            }
            else
            {
                indexByEffect[u.effect] = result.Count;
                result.Add(u);
            }
        }

        return result;
    }

    /// <summary>
    /// 해당 성급에 선택 가능한 액티브 효과가 있는지
    /// </summary>
    public bool IsSelectableStar(int unlockStar, int currentStar)
    {
        foreach (StarUnlock u in GetSelectableUnlocks(currentStar))
        {
            if (u.star == unlockStar)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// 실제로 시전할 성급. 선택값(selectedStar)이 유효하면 그대로, 아니면(0 = 미선택, 잠김 등) 해금된 것 중 가장 높은 성급
    /// 고를 수 있는 효과가 없으면 0
    /// </summary>
    public int ResolveSelectedStar(int currentStar, int selectedStar)
    {
        List<StarUnlock> selectable = GetSelectableUnlocks(currentStar);

        if (selectable.Count == 0)
        {
            return 0;
        }

        foreach (StarUnlock u in selectable)
        {
            if (u.star == selectedStar)
            {
                return selectedStar;
            }
        }

        return selectable[selectable.Count - 1].star;
    }

    /// <summary>
    /// 선택된 성급의 액티브 효과. 없으면 false
    /// </summary>
    public bool TryGetSelectedUnlock(int currentStar, int selectedStar, out StarUnlock unlock)
    {
        int resolved = ResolveSelectedStar(currentStar, selectedStar);

        foreach (StarUnlock u in GetSelectableUnlocks(currentStar))
        {
            if (u.star == resolved)
            {
                unlock = u;
                return true;
            }
        }

        unlock = default;
        return false;
    }

    /// <summary>
    /// 같은 효과의 아래 성급 항목 (예: 힐러 ★4 쉴드 전환은 ★1 회복이 먼저 있어야 동작). 없으면 false
    /// </summary>
    public bool TryGetUnlock(SkillEffectType effect, int maxStar, out StarUnlock unlock)
    {
        bool found = false;
        unlock = default;

        foreach (StarUnlock u in starUnlocks)
        {
            if (u.effect == effect && u.star <= maxStar && (!found || u.star > unlock.star))
            {
                unlock = u;
                found = true;
            }
        }

        return found;
    }
    #endregion
}
