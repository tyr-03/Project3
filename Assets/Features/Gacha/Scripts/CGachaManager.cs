using System; 
using System.Collections.Generic;
using Unity.Mathematics;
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

    List<CCompanionData>  _companionDatas;
    List<CEquipmentData> _equipmentDatas;

    [SerializeField] PieceReward _reward = new();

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

        foreach (var data in CGameDatabase.Instance.AllCompanions)
        {
            _companionDatas.Add(data);
        }

        foreach (var data in CGameDatabase.Instance.AllEquipments)
        {
            _equipmentDatas.Add(data);
        }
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
               
            Grade grade = GetGrade();
             
            CompanionAddResult Result = GachaStart(_companionDatas[ranNum], grade);

            switch (Result)
            {
                case CompanionAddResult.New:
                    break;
                case CompanionAddResult.Duplicate:
                    _currency.TryAddCompanionPieces(grade, GetPieces(grade));
                    break;
                case CompanionAddResult.Invalid:
                    continue;
            }

            OnCompanionResult?.Invoke(Result, grade, GetPieces(grade)); 
        } 
    }

    


    private void SummonEquipment(int core, int num = 1)
    {
        for (int i = 0; i < num; i++)
        {
            int ranNum = UnityEngine.Random.Range(0, _equipmentDatas.Count);
              
            Grade grade = GetGrade();

            EquipmentAddResult Result = GachaStart(_equipmentDatas[ranNum], grade);

            switch (Result)
            {
                case EquipmentAddResult.New: 
                    break;
                case EquipmentAddResult.Duplicate:
                    _currency.TryAddWeaponPieces(grade, GetPieces(grade));
                    break;
                case EquipmentAddResult.Invalid:
                    continue;
            }

            OnWeaponResult?.Invoke(Result, grade, GetPieces(grade));
        }
    }
    /// <summary>
    /// 가챠를 돌릴 때 쓴다
    /// Star = Grade + 1
    /// </summary>
    /// <param name="companion">랜덤 동료</param>
    /// <param name="grade">랜덤 등급</param>
    /// <returns>가챠 결과</returns>
    private CompanionAddResult GachaStart(CCompanionData companion, Grade grade)
    {
        if (companion == null || string.IsNullOrEmpty(companion.Id))
        {
            return CompanionAddResult.Invalid;
        }

        foreach (var party in CPartyManager.Instance.Inventory.owned)
        {
            if (party.Star == (int)grade + 1)
            {
                if (party.companionId == companion.Id)
                {
                    return CompanionAddResult.Duplicate;
                }
            }
        }

        CCompanionData newCompanion = Instantiate(companion);

        newCompanion.grade = grade;

        return CPartyManager.Instance.Inventory.Add(newCompanion);
    }
    /// <summary>
    /// 가챠를 돌릴 때 쓴다
    /// Star = Grade + 1
    /// </summary>
    /// <param name="equipment">랜덤 무기</param>
    /// <param name="grade">랜덤 등급</param>
    /// <returns>가챠 결과</returns>
    private EquipmentAddResult GachaStart(CEquipmentData equipment, Grade grade)
    {
        if (equipment == null || string.IsNullOrEmpty(equipment.Id))
        {
            return EquipmentAddResult.Invalid;
        }

        foreach (var party in CPartyManager.Instance.Inventory.owned)
        {
            if (party.Star == (int)grade + 1)
            {
                if (party.companionId == equipment.Id)
                {
                    return EquipmentAddResult.Duplicate;
                }
            }
        }

        CEquipmentData newEquipment = Instantiate(equipment);

        newEquipment.grade = grade;

        return CEquipmentManager.Instance.Inventory.Add(newEquipment);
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

     
    private int GetPieces(Grade grade)
    {
        //TODO
        //등급마다 다른 조각숫자?

        int Frag = 0;

        switch(grade)
        {
            case Grade.C:
                Frag = _reward.GradeC;
                break;
            case Grade.R:
                Frag = _reward.GradeR;
                break;
            case Grade.SR:
                Frag = _reward.GradeSR;
                break;
            case Grade.SSR:
                Frag = _reward.GradeSSR;
                break;
        }

        return Frag;
    }
    [Serializable]
    public class PieceReward
    {
        [SerializeField] private int _c = 1; 
        [SerializeField] private int _r = 2; 
        [SerializeField] private int _sr = 3;
        [SerializeField] private int _ssr = 4;

        public int GradeC => _c;
        public int GradeR => _r;
        public int GradeSR => _sr;
        public int GradeSSR => _ssr;
    }

}
