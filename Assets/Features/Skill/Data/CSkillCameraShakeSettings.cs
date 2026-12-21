using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// [SK] 고성급 스킬 시전 시 카메라 흔들림 설정
/// 적용 기준 성급 / 적용 직업 / 세기를 이 에셋에서 조정 (코드 수정 없이 기획 변경 반영)
/// 사용처: CSkillCameraShake
/// </summary>
[CreateAssetMenu(menuName = "GameData/Skill Camera Shake", fileName = "SkillCameraShake")]
public class CSkillCameraShakeSettings : ScriptableObject
{
    #region 인스펙터
    [Header("적용 조건")]
    [Tooltip("시전한 스킬 효과의 성급이 이 값 이상이면 카메라가 흔들림 (캠프에서 고른 성급 기준)")]
    [SerializeField, Range(1, 5)] private int _minStar = 4;

    [Tooltip("카메라 흔들림을 적용할 동료 직업")]
    [SerializeField] private List<CompanionType> _targetTypes = new List<CompanionType> { CompanionType.Dealer, CompanionType.Esper };

    [Header("흔들림 세기")]
    [Tooltip("흔들림 최대 이동 거리 (월드 단위)")]
    [SerializeField, Min(0f)] private float _amplitude = 0.05f;

    [Tooltip("흔들림 최대 회전 각도 (카메라 앞 방향 축, 도)")]
    [SerializeField, Min(0f)] private float _rollAngle = 0.5f;

    [Tooltip("흔들림 지속 시간 (초). 시간이 지날수록 약해짐")]
    [SerializeField, Min(0.01f)] private float _duration = 0.25f;

    [Tooltip("흔들리는 속도 (클수록 잘게 떨림)")]
    [SerializeField, Min(0.1f)] private float _frequency = 20f;

    [Tooltip("기준 성급보다 1성 높을 때마다 세기에 더할 비율 (0.2 = ★5는 ★4보다 20% 강함)")]
    [SerializeField, Min(0f)] private float _bonusPerExtraStar = 0.2f;

    [Header("타이밍")]
    [Tooltip("켜면 화살 / 화염구처럼 피해가 늦게 들어가는 스킬은 CSkillSystem의 착탄 지연 뒤에 흔들림")]
    [SerializeField] private bool _syncImpactDelay = true;
    #endregion

    #region 프로퍼티
    public int MinStar => _minStar;
    public float Amplitude => _amplitude;
    public float RollAngle => _rollAngle;
    public float Duration => _duration;
    public float Frequency => _frequency;
    public bool SyncImpactDelay => _syncImpactDelay;
    #endregion

    #region 커스텀 (public)
    /// <summary>
    /// 해당 직업, 성급의 스킬이 카메라 흔들림 대상인지
    /// </summary>
    public bool ShouldShake(CompanionType type, int skillStar)
    {
        return skillStar >= _minStar && _targetTypes.Contains(type);
    }

    /// <summary>
    /// 성급에 따른 세기 배율 (기준 성급 = 1)
    /// </summary>
    public float GetStrength(int skillStar)
    {
        int extra = Mathf.Max(0, skillStar - _minStar);
        return 1f + extra * _bonusPerExtraStar;
    }
    #endregion
}
