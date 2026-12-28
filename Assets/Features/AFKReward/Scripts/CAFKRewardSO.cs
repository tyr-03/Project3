using UnityEngine;

/// <summary>
/// 방치 보상 규칙 (누적 한도, 분당 물질, 시간당 코어).
/// 사용 방법
///  - CAFKRewardController의 _rule에 연결한다.
///  - 구간마다 GetMaterial / GetCore로 물질과 코어(소수)를 구해 더한다.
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

    [Header("복제 코어 (항상)")]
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
    /// 구간 하나의 복제 코어 (소수)
    /// </summary>
    public float GetCore(int minutes, int floor)
    {
        return (_corePerHour + _corePerFloor * floor) * minutes / 60f;
    }
}
