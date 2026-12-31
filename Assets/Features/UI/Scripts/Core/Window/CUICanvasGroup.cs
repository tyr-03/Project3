using UnityEngine;

/// <summary>
/// 연출이 투명도를 바꿀 때 쓰는 CanvasGroup 도우미
/// 사용 방법
///  - CUICanvasGroup.GetOrAdd(오브젝트)로 받는다. 붙어 있지 않으면 붙여서 준다.
/// </summary>
public static class CUICanvasGroup
{
    public static CanvasGroup GetOrAdd(GameObject target)
    {
        CanvasGroup group = target.GetComponent<CanvasGroup>();
        return group != null ? group : target.AddComponent<CanvasGroup>();
    }

    /// <summary>
    /// 여러 오브젝트의 CanvasGroup을 같은 순서로 준다. 빈 칸은 null이다.
    /// </summary>
    public static CanvasGroup[] GetOrAdd(GameObject[] targets)
    {
        int count = targets != null ? targets.Length : 0;
        CanvasGroup[] groups = new CanvasGroup[count];

        for (int i = 0; i < count; i++)
        {
            groups[i] = targets[i] != null ? GetOrAdd(targets[i]) : null;
        }

        return groups;
    }
}
