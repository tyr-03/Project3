using Cysharp.Threading.Tasks; 
using System.Threading;
using UnityEngine;

public enum ECombatSound
{
    Horde,
    Clear,
    Defeat, 
}
public class CSoundControllerCombat : CSoundMiddleContoller<ECombatSound>
{
    #region 인스펙터
    [SerializeField] private CCombatManager _combat;
    [SerializeField] private bool _isFadeout;
    [SerializeField] private float _fadeSpeed = 1f;
    #endregion

    #region 내부 변수 
    private CancellationTokenSource _cts;
    #endregion

    #region 이벤트 함수 
     
    protected override void Start()
    {
        base.Start();
           
        FadeIn(); 
    }

    private void OnEnable()
    { 
        BindCombat();
    }
    private void OnDisable()
    { 
        UnBindCombat();
    }
    #endregion

    #region 퍼블릭 함수  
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
        
        _combat.OnHordeStarted += HordeStart;
        _combat.OnHordeEnded += HordeEnd;
        _combat.OnStageCleared += StageClearSound;
        _combat.OnStageFailed += StageDefeatSound;
    }
    private void UnBindCombat()
    {
        _combat.OnHordeStarted -= HordeStart;
        _combat.OnHordeEnded -= HordeEnd;
        _combat.OnStageCleared -= StageClearSound;
        _combat.OnStageFailed -= StageDefeatSound;
    }

    
    private void HordeStart(float time)
    { 
        PlaySound(ECombatSound.Horde); 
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
        PlaySound(ECombatSound.Clear);
    }
    private void StageDefeatSound(CStageDataSO data, int num)
    {
        PlaySound(ECombatSound.Defeat);
    } 
    #endregion
}
