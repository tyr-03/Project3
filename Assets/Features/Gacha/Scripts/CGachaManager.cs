using System; 
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.SocialPlatforms.Impl;
using UnityEngine.UIElements;
/// <summary>
/// 마을에서만 사용하는 가챠 클래스 OnGacha로 가챠를 뽑는 판정에 성공했을 때 구독발행을 통해 이벤트 발생 
/// </summary>
public class CGachaManager : MonoBehaviour
{ 
    [SerializeField] CCurrencyRepositoryVillage _currency; 
    [SerializeField] List<CCompanionData>  _companionDatas;
    [SerializeField] List<CEquipmentData> _equipmentDatas;
     
    public Action OnWeaponSingleGacha;
    public Action OnWeaponMultiGacha;

    public Action OnCompanionSingleGacha;
    public Action OnCompanionMultiGacha;

    public Action<EquipmentAddResult,float> OnWeaponResult;
    public Action<CompanionAddResult,float> OnCompanionResult;

    private void Awake()
    {
        if(_currency == null || _companionDatas.Count == 0 || _equipmentDatas.Count == 0)
        {
            Debug.Log("인스펙터 확인");
        }
    }
 
    public void WeaponSingleGacha(float core)
    {  
        if(_currency.UpdateCore(core))
        {
            SummonEquipment(core);
            OnWeaponSingleGacha?.Invoke();
        } 
    }
    public void WeaponMultiGacha(float core, int num)
    {
        if (_currency.UpdateCore(core * num))
        {
            SummonEquipment(core,num);
            OnWeaponMultiGacha?.Invoke();
        }
    }

    public void CompanionSingleGacha(float core)
    {  
        if(_currency.UpdateCore(core))
        { 
            SummonCompanion(core);

            OnCompanionSingleGacha?.Invoke();
        } 
    }

    public void CompanionMultiGacha(float core, int num)
    {
        if (_currency.UpdateCore(core * num))
        {
            SummonCompanion(core,num);

            OnCompanionMultiGacha?.Invoke();
        }
    }
     
    private void SummonCompanion(float core, int num = 1)
    { 
        for(int i = 0; i < num; i++)
        { 
            int ranNum = UnityEngine.Random.Range(0, _companionDatas.Count);

            CCompanionData companion = Instantiate(_companionDatas[ranNum]);

            companion.grade = GetGrade();

            CompanionAddResult Result = CPartyManager.Instance.Inventory.Add(companion);

            switch (Result)
            {
                case CompanionAddResult.New:
                    break;
                case CompanionAddResult.Duplicate:
                    _currency.UpdateCore(Refund(core));
                    break;
                case CompanionAddResult.Invalid:
                    continue;
            }

            OnCompanionResult?.Invoke(Result, Refund(core)); 
        } 
    }
     
    private void SummonEquipment(float core, int num = 1)
    {
        for (int i = 0; i < num; i++)
        {
            int ranNum = UnityEngine.Random.Range(0, _equipmentDatas.Count);

            CEquipmentData equipment = Instantiate(_equipmentDatas[ranNum]);

            equipment.grade = GetGrade();

            EquipmentAddResult Result = CEquipmentManager.Instance.Inventory.Add(equipment);

            switch (Result)
            {
                case EquipmentAddResult.New:
                    break;
                case EquipmentAddResult.Duplicate:
                    _currency.UpdateCore(Refund(core));
                    break;
                case EquipmentAddResult.Invalid:
                    continue;
            }

            OnWeaponResult?.Invoke(Result, Refund(core));
        }
    }

    private Grade GetGrade()
    {
        //TODO
        //가챠표
        //지금은 임의 설정값

        float ranNum = UnityEngine.Random.Range(0f, 100f);

        switch (ranNum)
        {
            case > 90f:
                return Grade.SSR;
            case > 50f:
                return Grade.SR;
            case > 25:
                return Grade.R;
            default:
                return Grade.C;
        }
    }
     
    private float Refund(float core)
    {
        float refundCore = -core;

        return refundCore;
    }
      
}
