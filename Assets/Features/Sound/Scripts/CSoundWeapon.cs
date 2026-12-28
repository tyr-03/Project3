using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CSoundWeapon : MonoBehaviour
{

    [SerializeField] CWeaponShooter _shooter;

    #region 내부 변수 
    private string _weaponName;
    private Transform _tr;
    private string _tutorial = "Tutorial";
    #endregion

    private void OnEnable()
    {
        _shooter.OnFired += FireSound;
    }

    private void OnDisable()
    {
        _shooter.OnFired -= FireSound;
    }

    private void FireSound()
    {
        if (_weaponName == null)
        {
            return; 
        }

        CSpawnSoundEffectGun.Instance.Play(_tr, _weaponName);
    }

    public void GetWeaponName(string weaponName = null, Transform tr = null)
    { 
        if(weaponName == null)
        {
            _weaponName = _tutorial;

        }

        if(tr == null)
        {
            _tr = transform;
        }

        _tr = tr;
        _weaponName = weaponName;
    }

}
