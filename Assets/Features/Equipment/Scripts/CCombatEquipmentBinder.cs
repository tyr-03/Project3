using UnityEngine;

/// <summary>
/// 전투 씬 시작 시 장착 총기를 전투 씬의 주인공에게 연결한다.
///  - 스탯(공격력, 치명타 등): CEquipmentManager.BindPlayerStat → CPlayerStat에 합산
///  - 발사 방식 / 연사 배율: CWeaponShooter.SetWeapon (총기 SO의 attackSpeed = 연사 배율, 최종 연사 = 주인공 공속 x 배율)
/// CEquipmentManager는 마을 등 이전 씬에서 넘어온 것(DontDestroyOnLoad)을 그대로 사용
/// 장비는 마을에서만 바꿀 수 있으므로, 전투 씬에 있는 동안 장비 변경을 잠그고(SetLocked) 시작 시점의 장착 총기만 사용
/// 연동 방법: 전투 씬의 아무 오브젝트에 붙이고 Player Stat / Player Shooter 연결
/// </summary>
[DefaultExecutionOrder(10)]
public class CCombatEquipmentBinder : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private CPlayerStat _playerStat;
    [SerializeField] private CWeaponShooter _playerShooter;
    #endregion

    [Header("Options")]
    [SerializeField] private bool _lockEquipmentDuringCombat = true;

    #region 내부 변수
    private CEquipmentManager _manager;
    #endregion

    #region 이벤트 함수
    private void Start()
    {
        if (_playerStat == null || _playerShooter == null)
        {
            Debug.LogError($"{gameObject.name}: Player Stat / Player Shooter가 연결되지 않았습니다.");
            enabled = false;
            return;
        }

        _manager = CEquipmentManager.Instance;

        if (_manager == null)
        {
            Debug.Log("[CombatEquipmentBinder] CEquipmentManager가 없어 주인공 기본 스탯 / 단발로 전투합니다.");
            return;
        }

        // 전투 중 장비 변경 금지 (Equip 호출 시 Locked 반환)
        if (_lockEquipmentDuringCombat)
        {
            _manager.SetLocked(true);
        }

        _manager.OnEquippedGunChanged += HandleEquippedGunChanged;
        _manager.OnEquippedStatChanged += HandleEquippedStatChanged;

        _manager.BindPlayerStat(_playerStat);
        SyncShooter();

        CEquipmentData gun = _manager.EquippedGunData;
        Debug.Log(gun != null
            ? $"[CombatEquipmentBinder] 장착 총기 반영: {gun.displayName} ({gun.firePattern}, 연사 x{_playerShooter.FireRateMultiplier}) / 공격력 {_playerStat.FinalStat.Attack}, 공속 {_playerStat.FinalStat.AttackSpeed}"
            : "[CombatEquipmentBinder] 장착 총기 없음");
    }

    /// <summary>
    /// 전투 씬을 떠날 때(마을 복귀 등) 장비 잠금 해제
    /// </summary>
    private void OnDestroy()
    {
        if (_manager == null)
        {
            return;
        }

        _manager.OnEquippedGunChanged -= HandleEquippedGunChanged;
        _manager.OnEquippedStatChanged -= HandleEquippedStatChanged;

        if (_lockEquipmentDuringCombat)
        {
            _manager.SetLocked(false);
        }
    }
    #endregion

    #region 커스텀 (private)
    private void HandleEquippedGunChanged(CEquipmentData gunData)
    {
        SyncShooter();
    }

    private void HandleEquippedStatChanged(StatBlock stat)
    {
        SyncShooter();
    }

    private void SyncShooter()
    {
        _playerShooter.UpdateShooterStat(_playerStat.FinalStat);
        ApplyFirePattern();
    }

    /// <summary>
    /// 장착 총기의 발사 방식과 연사 배율을 주인공 슈터에 반영 (총기 없으면 단발 1배)
    /// </summary>
    private void ApplyFirePattern()
    {
        CEquipmentData gun = _manager != null ? _manager.EquippedGunData : null;

        if (gun == null)
        {
            _playerShooter.SetWeapon(FirePattern.Single, 1f);
            return;
        }

        float multiplier = _manager.GetEquippedGunStat().attackSpeed;
        _playerShooter.SetWeapon(gun.firePattern, multiplier > 0f ? multiplier : 1f, gun.projectileSpeed, gun.gunType);
    }
    #endregion
}
