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
    CCurrencyManager _currency; 

    [SerializeField] List<CCompanionData>  _companionDatas;
    [SerializeField] List<CEquipmentData> _equipmentDatas;
     
    //가챠 실행 시 한번만 실행되는 것
    public Action OnWeaponSingleGacha;
    public Action OnWeaponMultiGacha;

    public Action OnCompanionSingleGacha;
    public Action OnCompanionMultiGacha;

    //개별 아이템 효과 - Result,Grade마다 다른 이펙트, 조각얻음
    public Action<EquipmentAddResult, Grade, float> OnWeaponResult;
    public Action<CompanionAddResult,Grade,float> OnCompanionResult;

    private void Awake()
    {
        if(_companionDatas.Count == 0 || _equipmentDatas.Count == 0)
        {
            Debug.Log("인스펙터 확인");
        }
    }

    private void Start()
    {
        _currency = CCurrencyManager.Instance;
    }

    public void WeaponSingleGacha(int core)
    {
        if (_currency.SpendCore(core))
        {
            OnWeaponSingleGacha?.Invoke();

            SummonEquipment(core);
        } 
    }
    public void WeaponMultiGacha(int core, int num)
    {
        if (_currency.SpendCore(core * num))
        {
            OnWeaponMultiGacha?.Invoke();

            SummonEquipment(core,num);
        }
    }

    public void CompanionSingleGacha(int core)
    {  
        if(_currency.SpendCore(core))
        { 
            OnCompanionSingleGacha?.Invoke();

            SummonCompanion(core); 
        } 
    }

    public void CompanionMultiGacha(int core, int num)
    { 
        if (_currency.SpendCore(core * num))
        {
            OnCompanionMultiGacha?.Invoke();

            SummonCompanion(core,num);
        }
    }
     
    private void SummonCompanion(int core, int num = 1)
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
                    _currency.TryAddCompanionPieces(companion.grade, GetFrag(companion.grade));
                    break;
                case CompanionAddResult.Invalid:
                    continue;
            }

            OnCompanionResult?.Invoke(Result, companion.grade, GetFrag(companion.grade)); 
        } 
    }
     

    
    private void SummonEquipment(int core, int num = 1)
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
                    _currency.TryAddWeaponPieces(equipment.grade, GetFrag(equipment.grade));
                    break;
                case EquipmentAddResult.Invalid:
                    continue;
            }

            OnWeaponResult?.Invoke(Result, equipment.grade, GetFrag(equipment.grade));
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
     
    
    private int GetFrag(Grade grade)
    {
        //TODO
        //등급마다 다른 조각숫자?

        int Frag = 0;

        switch(grade)
        {
            case Grade.C:
                Frag = 1;
                break;
            case Grade.R:
                Frag = 2;
                break;
            case Grade.SR:
                Frag = 3;
                break;
            case Grade.SSR:
                Frag = 4;
                break;
        }

        return Frag;
    }
      
}
