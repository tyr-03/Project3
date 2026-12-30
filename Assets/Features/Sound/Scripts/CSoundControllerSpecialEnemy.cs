using System.Collections.Generic;
using UnityEngine; 

public enum ESpecialEnemy
{ 
    Elite,
    Boss,
}
 
public class CSoundControllerSpecialEnemy : CSoundMiddleContoller<ESpecialEnemy>
{
    [SerializeField] private CCombatManager _combat;
      
    #region 이벤트 함수 
   
    private void OnEnable()
    { 
        BindCombat();
    }
    private void OnDisable()
    { 
        UnBindCombat();
    }
    #endregion
      
    #region 내부 함수   
    private void BindCombat()
    {
        _combat.OnEliteSpawned += EliteSound;
        _combat.OnBossSpawned += BossSound;
    }
    private void UnBindCombat()
    { 
        _combat.OnEliteSpawned -= EliteSound;
        _combat.OnBossSpawned -= BossSound;
    }

    private void EliteSound()
    {
        PlaySound(ESpecialEnemy.Elite);
    }
    private void BossSound()
    {
        PlaySound(ESpecialEnemy.Boss);
    }
    #endregion
}
