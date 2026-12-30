using System; 
using System.Collections.Generic;
using UnityEngine; 

public enum ESpecialEnemy
{ 
    Elite,
    Boss,
}
public class CSoundControllerSpecialEnemy : CSoundController
{
    [SerializeField] private CCombatManager _combat;

    private Dictionary<ESpecialEnemy, string> _specialEnemyDi = new();

    #region 이벤트 함수 
    protected override void Awake()
    {
        base.Awake();

        InitDi();
    }
    protected override void OnEnable()
    {
        base.OnEnable();

        BindCombat();
    }
    protected override void OnDisable()
    {
        base.OnDisable();

        UnBindCombat();
    }
    #endregion

    #region 퍼블릭 함수 
    public void PlayCombatSound(ESpecialEnemy sound)
    {
        string name = _specialEnemyDi[sound];

        if (!_soundClip.Clips.ContainsKey(name))
        {
            Debug.Log("잘못된 키 입력");
            return;
        }

        _source.PlayOneShot(_soundClip.Clips[name]);
    }
    #endregion

    #region 내부 함수  
    private void InitDi()
    {  
        foreach (ESpecialEnemy key in Enum.GetValues(typeof(ESpecialEnemy)))
        {
            foreach(var clip in _soundClip.Clips)
            {
                if(clip.Key == key.ToString())
                {
                    _specialEnemyDi.Add(key, clip.Key);

                    break;
                }
            }
            
        }
    }
   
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
        PlayCombatSound(ESpecialEnemy.Elite);
    }
    private void BossSound()
    {
        PlayCombatSound(ESpecialEnemy.Boss);
    }
    #endregion
}
