using System;
using UnityEngine;

/// <summary>
/// [SK] 주인공에게 붙는 스킬 상태 (쉴드 / 무적 / 자동 부활)
/// 주인공 컨트롤러는 피격 처리에서 아래 두 함수만 호출하면 됨.
///   1) float dmg = receiver.AbsorbDamage(context.FinalDamage, context.Tags);
///   2) 체력이 0이 되면 if (receiver.TryConsumeRevive()) hp = MaxHp * receiver.ReviveHpRatio;
/// </summary>
public class CSkillStatusReceiver : MonoBehaviour
{
    #region 인스펙터
    [SerializeField, Range(0.05f, 1f)] private float _reviveHpRatio = 0.5f;
    #endregion

    #region 내부 변수
    private float _shield;
    private float _shieldEndTime;
    private float _invincibleEndTime;
    private int _reviveCharges;
    #endregion

    #region 이벤트
    public event Action<float> OnShieldChanged;
    public event Action OnRevived;
    #endregion

    #region 프로퍼티
    public float Shield => Time.time < _shieldEndTime ? _shield : 0f;
    public bool IsInvincible => Time.time < _invincibleEndTime;
    public int ReviveCharges => _reviveCharges;
    public float ReviveHpRatio => _reviveHpRatio;
    #endregion

    #region 커스텀 (public)
    /// <summary>
    /// 쉴드를 더하고 지속시간을 갱신한다.
    /// </summary>
    public void AddShield(float amount, float duration)
    {
        if (amount <= 0f)
        {
            return;
        }

        _shield = Shield + amount;
        _shieldEndTime = Mathf.Max(_shieldEndTime, Time.time + duration);
        OnShieldChanged?.Invoke(_shield);
    }

    /// <summary>
    /// 무적 시간을 부여한다. 이미 무적이면 더 긴 쪽으로 갱신
    /// </summary>
    public void SetInvincible(float duration)
    {
        _invincibleEndTime = Mathf.Max(_invincibleEndTime, Time.time + duration);
    }

    /// <summary>
    /// 자동 부활 횟수 부여. 쿨다운마다 쌓이지 않도록 최댓값만 유지
    /// </summary>
    public void GrantRevive(int charges)
    {
        _reviveCharges = Mathf.Max(_reviveCharges, charges);
    }

    /// <summary>
    /// 무적 / 쉴드를 거친 뒤 실제로 체력에서 깎을 피해량을 반환
    /// </summary>
    public float AbsorbDamage(float damage, EDamageTag tags)
    {
        if (damage <= 0f || IsInvincible)
        {
            return 0f;
        }

        float shield = Shield;

        if (shield <= 0f || (tags & EDamageTag.IgnoreShield) != 0)
        {
            return damage;
        }

        float absorbed = Mathf.Min(shield, damage);
        _shield = shield - absorbed;
        OnShieldChanged?.Invoke(_shield);

        return damage - absorbed;
    }

    /// <summary>
    /// 체력이 0이 되었을 때 호출. 부활 횟수가 남아 있으면 1회 소모하고 true
    /// </summary>
    public bool TryConsumeRevive()
    {
        if (_reviveCharges <= 0)
        {
            return false;
        }

        _reviveCharges--;
        OnRevived?.Invoke();
        return true;
    }
    #endregion
}
