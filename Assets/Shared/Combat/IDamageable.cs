using UnityEngine;

/// <summary>
/// 데미지 받을 대상에 대한 정보 입력
/// </summary>
public interface IDamageable
{
    bool IsAlive { get; }
    Transform Transform { get; }
    void ApplyDamage(in DamageContext context);
}