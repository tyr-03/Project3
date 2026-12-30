using Cysharp.Threading.Tasks;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

public enum ECombatSound
{
    Horde,
    Clear,
    Defeat, 
}
public class CSoundControllerCombat : CSoundController
{
    #region 인스펙터
    [SerializeField] private CCombatManager _combat;
    [SerializeField] private bool _isFadeout;
    [SerializeField] private float _fadeSpeed = 1f;
    #endregion

    #region 내부 변수
    private Dictionary<ECombatSound, string> _combatSoundDi = new();
    private CancellationTokenSource _cts;
    #endregion

    #region 이벤트 함수 

    protected override void Awake()
    {
        base.Awake();

        InitDi();
    }

    protected override void Start()
    {
        base.Start();
           
        FadeIn(); 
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
    public void PlayCombatSound(ECombatSound sound)
    {
        string name = _combatSoundDi[sound];

        if (!_soundClip.Clips.ContainsKey(name))
        {
            Debug.Log("잘못된 키 입력");
            return;
        }

        _source.PlayOneShot(_soundClip.Clips[name]);
    }
     
    /// <summary>
    /// 재생하던 음원을 페이드 아웃하면서 멈추는 것
    /// </summary> 
    public async UniTask PlayingSoundFadeOut()
    {
        if (_cts != null)
        {
            _cts.Cancel();
            _cts.Dispose();
            _cts = null;
        }

        _cts = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());

        CancellationToken token = _cts.Token;

        await FadeOutSound(token);

        _source.Stop();

        _source.volume = _bassVol;
    }
    #endregion

    #region 내부 함수  
    private void InitDi()
    {
        foreach (ECombatSound key in Enum.GetValues(typeof(ECombatSound)))
        {
            foreach (var clip in _soundClip.Clips)
            {
                if (clip.Key == key.ToString())
                {
                    _combatSoundDi.Add(key, clip.Key);

                    break;
                }
            }

        }
    }

    private async UniTask FadeOutSound(CancellationToken token)
    {

        while (_source.volume > 0f)
        {
            _source.volume -= Time.deltaTime * _fadeSpeed;

            await UniTask.Yield(token);
        }
    }

    private void BindCombat()
    {
        
        _combat.OnHordeStarted += HordeSound;
        _combat.OnHordeEnded += HordeEnd;
        _combat.OnStageCleared += StageClearSound;
        _combat.OnStageFailed += StageDefeatSound;
    }
    private void UnBindCombat()
    {
        _combat.OnHordeStarted -= HordeSound;
        _combat.OnHordeEnded -= HordeEnd;
        _combat.OnStageCleared -= StageClearSound;
        _combat.OnStageFailed -= StageDefeatSound;
    }

    
    private void HordeSound(float time)
    { 
        PlayCombatSound(ECombatSound.Horde); 
    }

    private void HordeEnd()
    {
        if (_isFadeout)
        {
            PlayingSoundFadeOut().Forget();
        } 
    }

    private void StageClearSound(CStageDataSO data, int num)
    {
        PlayCombatSound(ECombatSound.Clear);
    }
    private void StageDefeatSound(CStageDataSO data, int num)
    {
        PlayCombatSound(ECombatSound.Defeat);
    } 
    #endregion
}
