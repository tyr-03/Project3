using UnityEngine;

/// <summary>
/// 튜토리얼 전용 스킬 "대폭격" 데이터. 성급 효과(starUnlocks)의 effect는 Bombardment로 지정한다.
///  - value: 마지막 대폭발 피해량 / range: 적을 찾고 대폭발이 닿는 거리 / 성급 효과의 vfx: 연속 폭격 이펙트
/// </summary>
[CreateAssetMenu(menuName = "GameData/Skill (Bombardment)", fileName = "Skill_")]
public class CBombardmentSkillData : CSkillData
{
    #region 인스펙터
    [Header("연속 폭격")]
    [Min(0)] public int strikeCount = 4;
    [Min(0f)] public float strikeInterval = 0.25f;
    [Tooltip("이펙트 생성 후 피해가 들어가기까지의 시간")]
    [Min(0f)] public float strikeImpactDelay = 0.2f;
    [Min(0f)] public float strikeRadius = 3f;
    [Tooltip("대폭발 피해량 대비 폭격 1발의 피해 비율")]
    [Range(0f, 1f)] public float strikeDamageRatio = 0.25f;
    [Tooltip("카메라 흔들림 세기 배율 (1 = 일반 스킬)")]
    [Min(0f)] public float strikeShake = 1.5f;

    [Header("마지막 대폭발")]
    public GameObject finalVfx;
    [Min(0f)] public float finalVfxScale = 2f;
    [Tooltip("피해가 들어가는 순간 함께 터지는 이펙트 (비우면 없음)")]
    public GameObject finalImpactVfx;
    [Min(0f)] public float finalImpactVfxScale = 2f;
    [Tooltip("마지막 폭격 뒤 대폭발 이펙트를 생성하기까지의 시간")]
    [Min(0f)] public float finalDelay = 0.4f;
    [Min(0f)] public float finalImpactDelay = 0.2f;
    [Tooltip("카메라 흔들림 세기 배율 (1 = 일반 스킬)")]
    [Min(0f)] public float finalShake = 4f;
    [Min(0f)] public float finalShakeDuration = 0.8f;
    #endregion
}
