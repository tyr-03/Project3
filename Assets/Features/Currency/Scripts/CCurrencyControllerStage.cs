using UnityEngine;

public class CCurrencyControllerStage : MonoBehaviour
{ 
    [SerializeField] CCombatManager _combat;
    [SerializeField] CSaveLoadControllerCurrencyStage _save;
     

    private void Awake()
    {
        if(_combat == null || _save == null)
        {
            Debug.Log("인스펙터 확인");
        } 
    }

    private void OnEnable()
    {
        if (_combat == null)
        {
            return;
        }

        _combat.OnStageCleared += ReceiveClearReward;
        _combat.OnStageFailed += ReceiveFailReward;
        _combat.OnStageRetreated += ReceiveRetreatReward;
    }

    private void OnDisable()
    {
        if(_combat == null)
        {
            return;
        }

        _combat.OnStageCleared -= ReceiveClearReward;
        _combat.OnStageFailed -= ReceiveFailReward;
        _combat.OnStageRetreated -= ReceiveRetreatReward;
    }

    private void ReceiveClearReward(CStageDataSO stage, int earnedGold)
    {
        if (CCurrencyManager.Instance == null)
        {
            return;
        }

        //GetMultiplier는 기본 1배, 버프가 있으면 1.x배
        if (CSkillSystem.Instance != null)
        {
            earnedGold = Mathf.FloorToInt(earnedGold * CSkillSystem.Instance.Buffs.GetMultiplier(SkillEffectType.GoldGainUp));
        }
         
        CCurrencyManager.Instance.AddMaterial(earnedGold);

        if (stage != null)
        {
            CCurrencyManager.Instance.AddCore(stage.ClearCoreReward);
            CCurrencyManager.Instance.TryAddTicket(stage.ClearTicketReward);
        }

        if (_save != null)
        {
            _save.SaveCurrency?.Invoke();
        }
    }

    private void ReceiveFailReward(CStageDataSO stage, int earnedGold)
    {
        SaveEarnedMaterialOnly(earnedGold);
    }

    private void ReceiveRetreatReward(CStageDataSO stage, int earnedGold)
    {
        SaveEarnedMaterialOnly(earnedGold);
    }

    private void SaveEarnedMaterialOnly(int earnedGold)
    {
        if (CCurrencyManager.Instance == null)
        {
            return;
        }

        //GetMultiplier는 기본 1배, 버프가 있으면 1.x배
        if (CSkillSystem.Instance != null)
        {
            earnedGold = Mathf.FloorToInt(earnedGold * CSkillSystem.Instance.Buffs.GetMultiplier(SkillEffectType.GoldGainUp));
        }
             
        CCurrencyManager.Instance.AddMaterial(earnedGold);

        if (_save != null)
        {
            _save.SaveCurrency?.Invoke();
        }
    }
}
