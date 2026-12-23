using System;  
using UnityEngine;
 
/// <summary>
/// 마을에서만 사용하는 가챠 클래스 OnGacha로 가챠를 뽑는 판정에 성공했을 때 구독발행을 통해 이벤트 발생 
/// </summary>
public class CGachaManager : MonoBehaviour
{
    #region 인스펙터  
    [Header("중복시 보상")]
    [SerializeField] private PieceReward _dupliReward = new();
     
    [Header("확률")]
    [SerializeField] private Probability _cProbability = new();
    [SerializeField] private Probability _eqProbability = new();
     
    [Header("비용과 횟수")]
    [SerializeField] private GachaCost _companionCost = new();
    [SerializeField] private GachaCost _weaponCost = new(); 
    #endregion

    #region 내부 변수 
    private CCurrencyManager _currency;  

    //Multi 뽑을 때 확정 SR
    private int _weaponPity;
    private int _companionPity;
    #endregion

    // 확률 표시를 위한 프로퍼티
    #region 프로퍼티  
    public Probability CProb => _cProbability;
    
    public Probability EqProb => _eqProbability;
    #endregion

    #region 이벤트 
    //가챠 실행 시 한번만 실행되는 것 
    public event Action OnWeaponGacha; 
    public event Action OnCompanionGacha;

    //개별 아이템 효과 - Result,Grade마다 다른 이펙트, 조각얻음 
    public event Action<CEquipmentData, EquipmentAddResult, Grade, float> OnWeaponResult;
    public event Action<CCompanionData, CompanionAddResult, Grade, float> OnCompanionResult;
    #endregion

    #region 이벤트 함수  
    private void Start()
    {
        if(CCurrencyManager.Instance == null)
        {
            Debug.Log("재화 매니저가 없다");
            return;
        }
        
        _currency = CCurrencyManager.Instance;
         
        _cProbability.CreateProbability();
        _eqProbability.CreateProbability();

        _weaponPity = _weaponCost.MultiNum;
        _companionPity = _companionCost.MultiNum;
    }

    private void OnValidate()
    { 
        _cProbability.ViewProbability();
        _eqProbability.ViewProbability();
        
        _cProbability.CreateProbability();
        _eqProbability.CreateProbability();

        _weaponPity = _weaponCost.MultiNum;
        _companionPity = _companionCost.MultiNum;
    }
    #endregion

    #region 퍼블릭 함수 
    public void WeaponGachaSingle()
    {
        int cost = _weaponCost.Cost; 
        WeaponGacha(cost);
    }

    public void WeaponGachaMultiPull()
    {
        int cost = _weaponCost.Cost;
        int num = _weaponCost.MultiNum;
        WeaponGacha(cost, num);
    }
    public void CompanionGachaSingle()
    {
        int cost = _companionCost.Cost;
        CompanionGacha(cost);
    }

    public void CompanionGachaMultiPull()
    {
        int cost = _companionCost.Cost;
        int num = _companionCost.MultiNum;
        CompanionGacha(cost, num);
    }

    public int GetCompanionCost(int num)
    {
        return _companionCost.Cost * num;
    }
    public int GetWeaponCost(int num)
    {
        return _weaponCost.Cost * num;
    }
    public int GetCompanionMultiNum()
    {
        return _companionCost.MultiNum;
    }
    public int GetWeaponMultiNum()
    {
        return _weaponCost.MultiNum;
    }
    /// <summary>
    /// 무기 가챠할 때 쓴다
    /// / 버튼쪽에서 수량과 횟수를 정한다
    /// / OnWeaponGacha에서 저장된다
    /// </summary>
    /// <param name="core">사용되는 재화 숫자</param>
    /// <param name="num">가챠 횟수 / 기본 1</param> 
    /// <param name="prob">한정 배너의 확률 데이터 (CreateWeaponProb) / 기본 null이면 상시 확률</param>
    /// <returns>가챠 실행 후 남은 재화</returns>
    public int WeaponGacha(int core, int num = 1, Probability prob = null)
    {
        if (_currency.SpendCore(core * num))
        {
            SummonEquipment(num, prob != null ? prob : _eqProbability);

            OnWeaponGacha?.Invoke();  
        }

        return _currency.GetCore();
    }
    /// <summary>
    /// 동료 가챠할 때 쓴다
    /// / 버튼쪽에서 수량과 횟수를 정한다 
    /// / OnCompanionGacha에서 저장된다
    /// </summary>
    /// <param name="core">사용되는 재화 숫자</param>
    /// <param name="num">가챠 횟수 / 기본 1</param>
    /// <param name="prob">한정 배너의 확률 데이터 (CreateCompanionProb) / 기본 null이면 상시 확률</param>
    /// <returns>가챠 실행 후 남은 재화</returns>
    public int CompanionGacha(int core, int num = 1, Probability prob = null)
    { 
        if (_currency.SpendCore(core * num))
        { 
            SummonCompanion(num, prob != null ? prob : _cProbability);

            OnCompanionGacha?.Invoke(); 
        }

        return _currency.GetCore();
    }
    #endregion

    #region 한정 배너
    /// <summary>
    /// 동료 한정 배너의 확률 데이터. 상시 목록에서 그 직군만 골라 만든다.
    /// CompanionGacha의 prob로 넘기면 그 직군만 나온다.
    /// </summary>
    public Probability CreateCompanionProb(CompanionType type)
    {
        Probability prob = new Probability();

        for (int i = 0; i < _cProbability.ProDatas.Count; i++)
        {
            CCompanionData data = _cProbability.ProDatas[i].Data as CCompanionData;

            if (data != null && data.type == type)
            {
                prob.ProDatas.Add(_cProbability.ProDatas[i]);
            }
        }

        prob.CreateProbability();
        return prob;
    }

    /// <summary>
    /// 총기 한정 배너의 확률 데이터. 상시 목록에서 그 총종만 골라 만든다.
    /// WeaponGacha의 prob로 넘기면 그 총종만 나온다.
    /// </summary>
    public Probability CreateWeaponProb(GunType type)
    {
        Probability prob = new Probability();

        for (int i = 0; i < _eqProbability.ProDatas.Count; i++)
        {
            CEquipmentData data = _eqProbability.ProDatas[i].Data as CEquipmentData;

            if (data != null && data.gunType == type)
            {
                prob.ProDatas.Add(_eqProbability.ProDatas[i]);
            }
        }

        prob.CreateProbability();
        return prob;
    }
    #endregion

    #region 내부 함수
    /// <summary>
    /// 가챠를 실행하면 동료 매니저의 인벤토리로 들어간다 
    /// Multi 가챠를 하면 랜덤순서로 SR이 한번 나온다 
    /// </summary>
    /// <param name="num">실행 횟수</param>
    /// <param name="prob">뽑을 확률 데이터 (상시 또는 한정)</param>
    private void SummonCompanion(int num, Probability prob)
    {
        if (prob.GachaPool.Count == 0)
        {
            Debug.Log("모든 확률이 0");
            return;
        }
         
        int pityNum = 0;
        bool isPity = false;

        if (num == _companionPity)
        {
            if (prob.GradeSR.GradePool.Count == 0)
            {
                Debug.Log("천장 확률이 0");
                return;
            }
             
            pityNum = UnityEngine.Random.Range(0, num);
            isPity = true;
        }

        for (int i = 0; i < num; i++)
        {
            int ranIndex = 0;
            int ranNum = 0;
              
            if (isPity && pityNum == i)
            {
                ranIndex = UnityEngine.Random.Range(0, prob.GradeSR.GradePool.Count);
                ranNum = prob.GradeSR.GradePool[ranIndex]; 
            }
            else
            {
                ranIndex = UnityEngine.Random.Range(0, prob.GachaPool.Count);
                ranNum = prob.GachaPool[ranIndex];
            }

            CCompanionData data = prob.ProDatas[ranNum].Data as CCompanionData;

            if (data == null)
            {
                Debug.Log("잘못된 데이터가 있다");
                return;
            }

            Grade grade = data.grade;

            CompanionAddResult Result = CPartyManager.Instance.Inventory.Add(data);

            if (Result == CompanionAddResult.Duplicate)
            {
                _currency.TryAddCompanionPieces(grade, GetPieces(grade));
            }
            
            OnCompanionResult?.Invoke(data, Result, grade, GetPieces(grade)); 
        } 
    }

    /// <summary>
    /// 가챠를 실행하면 무기 매니저의 인벤토리로 들어간다
    /// Multi 가챠를 하면 랜덤순서로 SR이 한번 나온다 
    /// </summary>
    /// <param name="num">실행 횟수</param>
    /// <param name="prob">뽑을 확률 데이터 (상시 또는 한정)</param>
    private void SummonEquipment(int num, Probability prob)
    {
        if (prob.GachaPool.Count == 0)
        {
            Debug.Log("모든 확률이 0");
            return;
        }

        int pityNum = 0;
        bool isPity = false;

        if (num == _weaponPity)
        {
            if(prob.GradeSR.GradePool.Count == 0)
            {
                Debug.Log("천장 확률이 0");
                return;
            }

            pityNum = UnityEngine.Random.Range(0, num);
            isPity = true;
        } 

        for (int i = 0; i < num; i++)
        {
            int ranIndex = 0;
            int ranNum = 0;

            if (isPity && pityNum == i)
            {
                ranIndex = UnityEngine.Random.Range(0, prob.GradeSR.GradePool.Count);
                ranNum = prob.GradeSR.GradePool[ranIndex]; 
            }
            else
            {
                ranIndex = UnityEngine.Random.Range(0, prob.GachaPool.Count);
                ranNum = prob.GachaPool[ranIndex];
            }

            CEquipmentData data = prob.ProDatas[ranNum].Data as CEquipmentData;
             
            if (data == null)
            {
                Debug.Log("잘못된 데이터가 있다");
                return;
            }

            Grade grade = data.grade;

            EquipmentAddResult Result = CEquipmentManager.Instance.Inventory.Add(data);

            if(Result == EquipmentAddResult.Duplicate)
            {
                _currency.TryAddWeaponPieces(grade, GetPieces(grade));
            }
              
            OnWeaponResult?.Invoke(data, Result, grade, GetPieces(grade));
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
                Frag = _dupliReward.GradeC;
                break;
            case Grade.R:
                Frag = _dupliReward.GradeR;
                break;
            case Grade.SR:
                Frag = _dupliReward.GradeSR;
                break;
            case Grade.SSR:
                Frag = _dupliReward.GradeSSR;
                break;
        }

        return Frag;
    } 
    #endregion 
}
