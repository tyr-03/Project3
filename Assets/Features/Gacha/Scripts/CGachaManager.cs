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
    [SerializeField] PieceReward _reward = new();

    #region 내부 변수 
    private CCurrencyManager _currency; 
    private List<CCompanionData>  _companionDatas = new();
    private List<CEquipmentData> _equipmentDatas = new();
    #endregion
     
    //가챠 실행 시 한번만 실행되는 것 
    public event Action OnWeaponGacha; 
    public event Action OnCompanionGacha;

    //개별 아이템 효과 - Result,Grade마다 다른 이펙트, 조각얻음 
    public event Action<EquipmentAddResult, Grade, float> OnWeaponResult;
    public event Action<CompanionAddResult,Grade,float> OnCompanionResult;
     
    private void Start()
    {
        if(CCurrencyManager.Instance == null || CGameDatabase.Instance == null)
        {
            Debug.Log("재화 매니저나 데이터베이스가 없다");
            return;
        }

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

    /// <summary>
    /// 무기 가챠할 때 쓴다
    /// 버튼쪽에서 수량과 횟수를 정한다
    /// OnWeaponGacha에서 저장된다
    /// </summary>
    /// <param name="core">사용되는 재화 숫자</param>
    /// <param name="num">가챠 횟수 / 기본 1</param> 
    /// <returns>가챠 실행 후 남은 재화</returns>
    public int WeaponGacha(int core, int num = 1)
    {
        if (_currency.SpendCore(core * num))
        {
            SummonEquipment(num);

            OnWeaponGacha?.Invoke();  
        }

        return _currency.GetCore();
    }
    /// <summary>
    /// 동료 가챠할 때 쓴다
    /// 버튼쪽에서 수량과 횟수를 정한다 
    /// OnCompanionGacha에서 저장된다
    /// </summary>
    /// <param name="core">사용되는 재화 숫자</param>
    /// <param name="num">가챠 횟수 / 기본 1</param>
    /// <returns>가챠 실행 후 남은 재화</returns>
    public int CompanionGacha(int core, int num = 1)
    { 
        if (_currency.SpendCore(core * num))
        { 
            SummonCompanion(num);

            OnCompanionGacha?.Invoke(); 
        }

        return _currency.GetCore();
    }
     /// <summary>
     /// 가챠를 실행하면 동료 매니저의 인벤토리로 들어간다 
     /// </summary>
     /// <param name="num">실행 횟수</param>
    private void SummonCompanion(int num)
    { 
        for(int i = 0; i < num; i++)
        {  
            int ranNum = UnityEngine.Random.Range(0, _companionDatas.Count); 
               
            Grade grade = _companionDatas[ranNum].grade; 

            CompanionAddResult Result = CPartyManager.Instance.Inventory.Add(_companionDatas[ranNum]);

            if (Result == CompanionAddResult.Duplicate)
            {
                _currency.TryAddCompanionPieces(grade, GetPieces(grade));
            }
            
            OnCompanionResult?.Invoke(Result, grade, GetPieces(grade)); 
        } 
    }

    /// <summary>
    /// 가챠를 실행하면 무기 매니저의 인벤토리로 들어간다
    /// </summary>
    /// <param name="num">실행 횟수</param>
    private void SummonEquipment(int num)
    {
        for (int i = 0; i < num; i++)
        {
            int ranNum = UnityEngine.Random.Range(0, _equipmentDatas.Count);

            Grade grade = _equipmentDatas[ranNum].grade;

            EquipmentAddResult Result = CEquipmentManager.Instance.Inventory.Add(_equipmentDatas[ranNum]);

            if(Result == EquipmentAddResult.Duplicate)
            {
                _currency.TryAddWeaponPieces(grade, GetPieces(grade));
            }
              
            OnWeaponResult?.Invoke(Result, grade, GetPieces(grade));
        }
    }

    /// <summary>
    /// 가챠 중복시 보상
    /// </summary>  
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
