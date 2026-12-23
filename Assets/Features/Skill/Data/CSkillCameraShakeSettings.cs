using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// [SK] 스킬 시전 시 카메라 흔들림 설정
/// 흔들리는 조건 (둘 중 하나만 만족해도 흔들림)
///  1. 적에게 피해를 주는 효과 (_damageEffects): 직업 / 성급과 무관
///  2. 고성급 스킬 (_minStar 이상 + _targetTypes 직업): 피해가 없는 효과도 포함 (예: 에스퍼 ★4 넉백, ★5 무적)
/// 세기 / 조건은 이 에셋에서 조정 (코드 수정 없이 기획 변경 반영)
/// 사용처: CSkillCameraShake
/// </summary>
[CreateAssetMenu(menuName = "GameData/Skill Camera Shake", fileName = "SkillCameraShake")]
public class CSkillCameraShakeSettings : ScriptableObject
{
    #region 인스펙터
    [Header("적용 조건 1: 적에게 피해를 주는 효과")]
    [Tooltip("이 효과를 시전하면 직업 / 성급과 무관하게 카메라가 흔들림")]
    [SerializeField] private List<SkillEffectType> _damageEffects = new List<SkillEffectType>
    {
        SkillEffectType.Arrow,
        SkillEffectType.Fireball,
        SkillEffectType.WindField,
        SkillEffectType.Lightning
    };

    [Header("적용 조건 2: 고성급 스킬")]
    [Tooltip("시전한 스킬 효과의 성급이 이 값 이상이고 아래 직업이면 피해가 없는 효과라도 흔들림 (캠프에서 고른 성급 기준)")]
    [SerializeField, Range(1, 5)] private int _minStar = 4;

    [Tooltip("고성급 흔들림을 적용할 동료 직업")]
    [SerializeField] private List<CompanionType> _targetTypes = new List<CompanionType> { CompanionType.Dealer, CompanionType.Esper };

    [Header("흔들림 세기")]
    [Tooltip("흔들림 최대 이동 거리 (월드 단위)")]
    [SerializeField, Min(0f)] private float _amplitude = 0.08f;

    [Tooltip("흔들림 최대 회전 각도 (카메라 앞 방향 축, 도)")]
    [SerializeField, Min(0f)] private float _rollAngle = 1f;

    [Tooltip("흔들림 최대 상하 / 좌우 회전 각도 (도). 1인칭 카메라에서 가장 잘 느껴지는 흔들림")]
    [SerializeField, Min(0f)] private float _pitchYawAngle = 0.8f;

    [Tooltip("흔들림 지속 시간 (초). 시간이 지날수록 약해짐")]
    [SerializeField, Min(0.01f)] private float _duration = 0.35f;

    [Tooltip("흔들리는 속도 (클수록 잘게 떨림)")]
    [SerializeField, Min(0.1f)] private float _frequency = 20f;

    [Tooltip("★1보다 1성 높을 때마다 세기에 더할 비율 (0.1 = ★5는 ★1보다 40% 강함)")]
    [SerializeField, Min(0f)] private float _bonusPerStar = 0.1f;

    [Header("타이밍")]
    [Tooltip("켜면 화살 / 화염구처럼 피해가 늦게 들어가는 스킬은 CSkillSystem의 착탄 지연 뒤에 흔들림")]
    [SerializeField] private bool _syncImpactDelay = true;
    #endregion

    #region 프로퍼티
    public int MinStar => _minStar;
    public float Amplitude => _amplitude;
    public float RollAngle => _rollAngle;
    public float PitchYawAngle => _pitchYawAngle;
    public float Duration => _duration;
    public float Frequency => _frequency;
    public bool SyncImpactDelay => _syncImpactDelay;
    #endregion

    #region 커스텀 (public)
    /// <summary>
    /// 해당 직업, 효과, 성급의 스킬이 카메라 흔들림 대상인지
    /// </summary>
    public bool ShouldShake(CompanionType type, SkillEffectType effect, int skillStar)
    {
        if (_damageEffects.Contains(effect))
        {
            return true;
        }

        return skillStar >= _minStar && _targetTypes.Contains(type);
    }

    /// <summary>
    /// 성급에 따른 세기 배율 (★1 = 1)
    /// </summary>
    public float GetStrength(int skillStar)
    {
        int extra = Mathf.Max(0, skillStar - 1);
        return 1f + extra * _bonusPerStar;
    }
    #endregion
}
