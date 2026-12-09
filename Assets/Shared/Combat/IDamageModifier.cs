using UnityEngine;

/// <summary>
/// 데미지 우선순위 정해야함
/// 데미지 정보도 넣어야 함
/// </summary>
public interface IDamageModifier
{
    int Priority { get; }
    void Modify(ref DamageContext context);
}
