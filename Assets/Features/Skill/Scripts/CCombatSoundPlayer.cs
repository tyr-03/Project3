using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 전투 사운드 연결: 스킬 발동음 / 주인공 총기 발사음 / 동료 총기 발사음
/// 소리를 내는 일은 사운드 파트의 CSpawnSoundEffectGun / CSpawnSoundEffectSkill이 하고, 이 클래스는 전투 이벤트에 맞는 클립 이름만 골라 넘긴다.
///  - 스킬: CSkillSystem.OnSkillCast → 캠프에서 고른 성급의 효과 이름 (SkillEffectType). 힐러 ★5 부활은 실제로 부활할 때 재생
///  - 총기: CWeaponShooter.OnFired → 장착 총기 종류 이름 (GunType). 튜토리얼 권총이거나 총기가 없으면 Tutorial
///  - 클립은 사운드 SO(SoundEffect_Gun / SoundEffect_Skill)의 이름으로 찾음. 새 클립은 SO에 enum과 같은 이름으로 추가하면 됨 (대소문자는 구분하지 않음)
/// 연동 방법: 전투 씬에 Skill/Prefabs/CombatSound 프리팹을 배치. SoundEffectSpawn과 AudioListener가 씬에 없으면 직접 만든다.
/// </summary>
public class CCombatSoundPlayer : MonoBehaviour
{
    #region 상수
    private const string TutorialGunSound = "Tutorial";
    #endregion

    #region 인스펙터
    [Tooltip("사운드 파트의 SoundEffectSpawn 프리팹. 씬에 이미 있으면 생성하지 않음")]
    [SerializeField] private GameObject _soundSpawnPrefab;

    [Tooltip("SoundEffectSpawn이 쓰는 총기 / 스킬 사운드 프리팹 (EffectGun / EffectSkill). 여기 연결된 SO에서 클립 이름을 찾음")]
    [SerializeField] private CSoundControllerEffect _gunSound;
    [SerializeField] private CSoundControllerEffect _skillSound;

    [Tooltip("비우면 씬의 주인공(CPlayerController)에서 자동으로 찾음")]
    [SerializeField] private CWeaponShooter _playerShooter;

    [Tooltip("비우면 씬에서 자동으로 찾음")]
    [SerializeField] private CCompanionCombatSpawner _companionSpawner;
    #endregion

    #region 내부 변수
    private CSkillSystem _skillSystem;
    private CSkillStatusReceiver _playerStatus;
    private Dictionary<string, string> _gunClipNames;
    private Dictionary<string, string> _skillClipNames;
    private readonly HashSet<string> _warnedNames = new HashSet<string>();
    #endregion

    #region 이벤트 함수
    private void Start()
    {
        if (_gunSound == null || _skillSound == null)
        {
            Debug.LogError($"{gameObject.name}: Gun Sound / Skill Sound가 연결되지 않았습니다.");
            enabled = false;
            return;
        }

        EnsureAudioListener();
        EnsureSoundSpawner();

        if (_playerShooter == null)
        {
            CPlayerController player = FindObjectOfType<CPlayerController>();
            _playerShooter = player != null ? player.GetComponent<CWeaponShooter>() : null;
        }

        if (_companionSpawner == null)
        {
            _companionSpawner = FindObjectOfType<CCompanionCombatSpawner>();
        }

        _skillSystem = CSkillSystem.Instance;
        _playerStatus = _skillSystem != null ? _skillSystem.PlayerStatus : null;

        if (_playerShooter != null)
        {
            _playerShooter.OnFired += HandlePlayerFired;
        }

        if (_companionSpawner != null)
        {
            _companionSpawner.OnCompanionFired += HandleCompanionFired;
        }

        if (_skillSystem != null)
        {
            _skillSystem.OnSkillCast += HandleSkillCast;
        }

        if (_playerStatus != null)
        {
            _playerStatus.OnRevived += HandleRevived;
        }
    }

    private void OnDestroy()
    {
        if (_playerShooter != null)
        {
            _playerShooter.OnFired -= HandlePlayerFired;
        }

        if (_companionSpawner != null)
        {
            _companionSpawner.OnCompanionFired -= HandleCompanionFired;
        }

        if (_skillSystem != null)
        {
            _skillSystem.OnSkillCast -= HandleSkillCast;
        }

        if (_playerStatus != null)
        {
            _playerStatus.OnRevived -= HandleRevived;
        }
    }
    #endregion

    #region 커스텀 (private) - 전투 이벤트
    private void HandlePlayerFired()
    {
        CEquipmentManager manager = CEquipmentManager.Instance;
        PlayGun(manager != null ? manager.EquippedGunData : null, _playerShooter.transform);
    }

    private void HandleCompanionFired(string companionId, Transform firePoint)
    {
        CEquipmentManager manager = CEquipmentManager.Instance;
        PlayGun(manager != null ? manager.GetCompanionGunData(companionId) : null, firePoint);
    }

    private void HandleSkillCast(int slotIndex, CSkillData skill)
    {
        CPartyManager party = CPartyManager.Instance;

        if (party == null || skill == null || !party.Party.IsValidSlot(slotIndex))
        {
            return;
        }

        string id = party.Party.GetSlot(slotIndex);
        OwnedCompanion owned = string.IsNullOrEmpty(id) ? null : party.Inventory.Get(id);

        // 실제로 시전된 효과 = 캠프에서 고른 성급의 효과 (CSkillSystem.TryCastSlot과 같은 기준)
        if (owned != null && skill.TryGetSelectedUnlock(owned.Star, owned.selectedSkillStar, out StarUnlock unlock))
        {
            PlaySkill(unlock.effect);
        }
    }

    private void HandleRevived()
    {
        PlaySkill(SkillEffectType.Revive);
    }
    #endregion

    #region 커스텀 (private) - 재생
    private void PlayGun(CEquipmentData gun, Transform origin)
    {
        CSpawnSoundEffectGun spawner = CSpawnSoundEffectGun.Instance;

        if (spawner == null)
        {
            return;
        }

        if (_gunClipNames == null)
        {
            _gunClipNames = CollectClipNames(_gunSound.SoundClip);
        }

        string soundName = gun == null || gun.isTutorial ? TutorialGunSound : gun.gunType.ToString();

        if (TryGetClipName(_gunClipNames, soundName, out string clipName))
        {
            spawner.Play(origin, clipName);
        }
    }

    private void PlaySkill(SkillEffectType effect)
    {
        CSpawnSoundEffectSkill spawner = CSpawnSoundEffectSkill.Instance;

        if (spawner == null)
        {
            return;
        }

        if (_skillClipNames == null)
        {
            _skillClipNames = CollectClipNames(_skillSound.SoundClip);
        }

        if (TryGetClipName(_skillClipNames, effect.ToString(), out string clipName))
        {
            GameObject player = _skillSystem.Player;
            spawner.Play(player != null ? player.transform : _skillSystem.transform, clipName);
        }
    }

    /// <summary>
    /// 전투 씬의 카메라에는 AudioListener가 없어 모든 소리가 들리지 않으므로, 씬에 켜져 있는 것이 없을 때만 메인 카메라에 붙인다.
    /// </summary>
    private void EnsureAudioListener()
    {
        if (FindObjectOfType<AudioListener>() != null)
        {
            return;
        }

        Camera mainCamera = Camera.main;
        GameObject target = mainCamera != null ? mainCamera.gameObject : gameObject;
        target.AddComponent<AudioListener>();
    }

    private void EnsureSoundSpawner()
    {
        if (CSpawnSoundEffectGun.Instance != null && CSpawnSoundEffectSkill.Instance != null)
        {
            return;
        }

        if (_soundSpawnPrefab == null)
        {
            Debug.LogWarning("[CombatSoundPlayer] SoundEffectSpawn 프리팹이 연결되지 않아 전투 사운드가 나지 않습니다.");
            return;
        }

        Instantiate(_soundSpawnPrefab);
    }

    /// <summary>
    /// SO의 클립 이름 목록 (대소문자를 구분하지 않고 찾아서 SO에 적힌 이름을 돌려줌)
    /// SO의 Clips는 사운드 풀이 만들어질 때 채워지므로 재생 시점에 읽는다.
    /// </summary>
    private static Dictionary<string, string> CollectClipNames(CSoundClipSO clips)
    {
        Dictionary<string, string> names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        foreach (string clipName in clips.Clips.Keys)
        {
            names[clipName] = clipName;
        }

        return names;
    }

    private bool TryGetClipName(Dictionary<string, string> clipNames, string soundName, out string clipName)
    {
        if (clipNames.TryGetValue(soundName, out clipName))
        {
            return true;
        }

        // 매 발사마다 로그가 쌓이지 않도록 이름별로 한 번만 알림
        if (_warnedNames.Add(soundName))
        {
            Debug.LogWarning($"[CombatSoundPlayer] 사운드 SO에 '{soundName}' 클립이 없습니다.");
        }

        return false;
    }
    #endregion
}
