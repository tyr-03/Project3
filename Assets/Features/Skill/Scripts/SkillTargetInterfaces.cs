using UnityEngine;

/// <summary>
/// [SK] 스킬로 회복을 받을 수 있는 대상 (주인공 전용)
/// 동료와 무기는 체력 스탯이 없으므로 주인공 컨트롤러에서만 구현
/// </summary>
public interface IHealable
{
    bool IsAlive { get; }
    float CurrentHp { get; }
    float MaxHp { get; }

    /// <summary>
    /// 체력을 회복하고, 실제로 회복된 양을 반환. (최대 체력 초과분은 버려짐)
    /// </summary>
    float Heal(float amount);
}

/// <summary>
/// [SK] 디버프를 가진 대상. 디버프 시스템을 가진 쪽에서 구현 (선택)
/// </summary>
public interface IDebuffable
{
    /// <summary>
    /// 지금 지울 디버프가 있는지. 없으면 힐러 ★2는 디버프 제거 대신 회복을 시전
    /// </summary>
    bool HasDebuff { get; }

    void CleanseDebuffs();
}

/// <summary>
/// [SK] 군중 제어(넉백, 끌어당김, 스턴)를 받을 수 있는 대상 (적 컨트롤러에서 구현)
/// 구현하지 않은 적은 Rigidbody가 있으면 힘만 가해짐.
/// </summary>
public interface IStatusEffectTarget
{
    bool IsAlive { get; }
    Transform Transform { get; }

    /// <summary>
    /// direction 방향으로 force만큼 밀어냄. (끌어당김은 중심 방향을 넘겨줌)
    /// </summary>
    void ApplyKnockback(Vector3 direction, float force);

    void ApplyStun(float duration);
}

/// <summary>
/// [SK-04] 이동속도 감소를 받을 수 있는 대상 (적 컨트롤러에서 구현)
/// 에스퍼 ★2 중력이 사용. 구현하지 않은 적에게는 효과 없음
/// </summary>
public interface ISlowable
{
    /// <summary>
    /// duration 동안 이동속도를 ratio만큼 감소 (0.4 = 40% 감소)
    /// </summary>
    void ApplySlow(float ratio, float duration);
}
