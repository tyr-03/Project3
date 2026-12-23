using UnityEngine;

#region 상세 설명
/*
보상은 쌓이는 구간마다 그 구간의 최고 클리어 층으로 계산해 더한다. (구간 나누기는 CAFKRewardController)
[복제 물질] 항상 준다.
  분당 물질 = 기본 + 층당 추가 × 최고 클리어 층
  구간 물질 = 분당 물질 × 구간 분
[복제 코어] 전체 누적 분이 _coreMinMinutes 이상이거나 지금 최고 클리어 층이 _coreMinFloor 이상일 때만 준다.
  시간당 코어 = 기본 + 층당 추가 × 최고 클리어 층
  구간 코어 = 시간당 코어 × 구간 분 ÷ 60 (소수로 모은다)
  코어 = 모은 구간 코어의 합을 내림
- 누적 분은 _maxMinutes까지만 쌓인다. _minClaimMinutes보다 적으면 받을 수 없다.
- 최고 클리어 층은 아직 깬 층이 없으면 0으로 계산한다.
*/
#endregion
/// <summary>
/// 방치 보상 규칙 (누적 한도, 분당 물질, 코어 조건).
/// 사용 방법
///  - CAFKRewardController의 _rule에 연결한다.
///  - 구간마다 GetMaterial / GetCoreAmount로 물질과 코어(소수)를 구해 더하고, 받을 코어는 GetCore로 정한다.
/// </summary>
[CreateAssetMenu(fileName = "AFKReward", menuName = "ScriptableObjects/Currency/AFKReward")]
public class CAFKRewardSO : ScriptableObject
{
    #region 인스펙터
    [Header("누적 시간")]
    [Tooltip("최대로 쌓이는 시간(분)")]
    [SerializeField] private int _maxMinutes = 720;
    [Tooltip("받을 수 있는 최소 시간(분)")]
    [SerializeField] private int _minClaimMinutes = 1;

    [Header("복제 물질 (항상)")]
    [Tooltip("분당 기본 물질")]
    [SerializeField] private int _materialPerMinute = 10;
    [Tooltip("최고 클리어 층마다 분당 더 주는 물질")]
    [SerializeField] private int _materialPerFloor = 5;

    [Header("복제 코어 (조건)")]
    [Tooltip("이 시간(분) 이상 쌓이면 코어를 준다")]
    [SerializeField] private int _coreMinMinutes = 1;
    [Tooltip("최고 클리어 층이 이 층 이상이면 코어를 준다")]
    [SerializeField] private int _coreMinFloor = 2;
    [Tooltip("시간당 기본 코어")]
    [SerializeField] private int _corePerHour = 2;
    [Tooltip("최고 클리어 층마다 시간당 더 주는 코어")]
    [SerializeField] private int _corePerFloor = 1;
    #endregion

    #region 프로퍼티
    public int MaxMinutes => _maxMinutes;
    public int MinClaimMinutes => _minClaimMinutes;
    #endregion

    /// <summary>
    /// 구간 하나의 복제 물질
    /// </summary>
    public int GetMaterial(int minutes, int floor)
    {
        return (_materialPerMinute + _materialPerFloor * floor) * minutes;
    }

    /// <summary>
    /// 구간 하나의 복제 코어 (소수). 조건은 보지 않는다.
    /// </summary>
    public float GetCoreAmount(int minutes, int floor)
    {
        return (_corePerHour + _corePerFloor * floor) * minutes / 60f;
    }

    /// <summary>
    /// 받을 복제 코어. 시간 조건과 층 조건이 모두 안 맞으면 0, 맞으면 모은 코어를 내림
    /// </summary>
    /// <param name="totalMinutes">전체 누적 분</param>
    /// <param name="floor">지금 최고 클리어 층</param>
    /// <param name="coreAmount">구간마다 GetCoreAmount로 모은 코어</param>
    public int GetCore(int totalMinutes, int floor, float coreAmount)
    {
        if (totalMinutes < _coreMinMinutes && floor < _coreMinFloor)
        {
            return 0;
        }

        return Mathf.FloorToInt(coreAmount);
    }
}
