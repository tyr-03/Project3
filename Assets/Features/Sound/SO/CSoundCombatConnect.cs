using Cysharp.Threading.Tasks;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CSoundCombatConnect : MonoBehaviour
{

    [SerializeField] private CCombatManager _combat;
    [SerializeField] private bool _isFadeout;

    private CSoundControllerUI _uiInst;

    private void Start()
    {
        if (CSoundControllerUI.Instance == null)
        {
            Debug.Log("CSoundControllerUI가 널이다");
            return;
        }

        _uiInst = CSoundControllerUI.Instance;
    }
    private void OnEnable()
    {
        BindCombat();
    }
    private void OnDisable()
    {
        UnBindCombat();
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

    private void HordeSound(float a)
    {
        if(_isFadeout)
        {
            _uiInst.PlayUISound(EUISound.Horde);
        }
        
    }

    private void HordeEnd()
    {
        _uiInst.PlayingSoundFadeOut().Forget();
    }

    private void StageClearSound(CStageDataSO data, int num)
    {
        _uiInst.PlayUISound(EUISound.Clear);
    }
    private void StageDefeatSound(CStageDataSO data, int num)
    {
        _uiInst.PlayUISound(EUISound.Defeat);
    }

}
