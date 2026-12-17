using System; 
using System.Collections.Generic;
using Unity.VisualScripting;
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

    [Header("비용과 횟수")]
    [SerializeField] private int _pity;
    #endregion

    #region 내부 변수 
    private CCurrencyManager _currency; 
    private List<CCompanionData>  _companionDatas = new();
    private List<CEquipmentData> _equipmentDatas = new();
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
        if(CCurrencyManager.Instance == null || CGameDatabase.Instance == null)
        {
            Debug.Log("재화 매니저나 데이터베이스가 없다");
            return;
        }

        _currency = CCurrencyManager.Instance;

        _equipmentDatas = CGameDatabase.Instance.GetGachaEquipments();
        
        foreach (var data in CGameDatabase.Instance.AllCompanions)
        {
            _companionDatas.Add(data);
        }

        _cProbability.CreateProbability(_companionDatas);
        _eqProbability.CreateProbability(_equipmentDatas);
    }

    private void OnValidate()
    { 
        ViewPerPro(_cProbability);
        ViewPerPro(_eqProbability);

        _cProbability.CreateProbability(_companionDatas);
        _eqProbability.CreateProbability(_equipmentDatas);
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
    /// / 버튼쪽에서 수량과 횟수를 정한다 
    /// / OnCompanionGacha에서 저장된다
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
    #endregion

    #region 내부 함수
    /// <summary>
    /// 가챠를 실행하면 동료 매니저의 인벤토리로 들어간다 
    /// </summary>
    /// <param name="num">실행 횟수</param>
    private void SummonCompanion(int num)
    {
        if (_cProbability.GachaPool.Count == 0)
        {
            Debug.Log("모든 확률이 0");
            return;
        }
         
        int pityNum = 0;
        bool isPity = false;

        if (num > _pity)
        {
            if (_cProbability.GradeSR.GradePool.Count == 0)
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

            if (isPity && pityNum == num)
            {
                ranIndex = UnityEngine.Random.Range(0, _cProbability.GradeSR.GradePool.Count);
                ranNum = _cProbability.GradeSR.GradePool[ranIndex];
            }
            else
            {
                ranIndex = UnityEngine.Random.Range(0, _cProbability.GachaPool.Count);
                ranNum = _cProbability.GachaPool[ranIndex];
            }
             
            Grade grade = _companionDatas[ranNum].grade;

            CompanionAddResult Result = CPartyManager.Instance.Inventory.Add(_companionDatas[ranNum]);

            if (Result == CompanionAddResult.Duplicate)
            {
                _currency.TryAddCompanionPieces(grade, GetPieces(grade));
            }
            
            OnCompanionResult?.Invoke(_companionDatas[ranNum], Result, grade, GetPieces(grade)); 
        } 
    }
     
    /// <summary>
    /// 가챠를 실행하면 무기 매니저의 인벤토리로 들어간다
    /// </summary>
    /// <param name="num">실행 횟수</param>
    private void SummonEquipment(int num)
    {
        if (_eqProbability.GachaPool.Count == 0)
        {
            Debug.Log("모든 확률이 0");
            return;
        }

        int pityNum = 0;
        bool isPity = false;

        if (num > _pity)
        {
            if(_eqProbability.GradeSR.GradePool.Count == 0)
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

            if (isPity && pityNum == num)
            {
                ranIndex = UnityEngine.Random.Range(0, _eqProbability.GradeSR.GradePool.Count);
                ranNum = _eqProbability.GradeSR.GradePool[ranIndex];
            }
            else
            {
                ranIndex = UnityEngine.Random.Range(0, _eqProbability.GachaPool.Count);
                ranNum = _eqProbability.GachaPool[ranIndex];
            }
             
            Grade grade = _equipmentDatas[ranNum].grade;

            EquipmentAddResult Result = CEquipmentManager.Instance.Inventory.Add(_equipmentDatas[ranNum]);

            if(Result == EquipmentAddResult.Duplicate)
            {
                _currency.TryAddWeaponPieces(grade, GetPieces(grade));
            }
              
            OnWeaponResult?.Invoke(_equipmentDatas[ranNum], Result, grade, GetPieces(grade));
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
     
    private void ViewPerPro(Probability pro)
    {
        pro._probabilityC = pro.ViewProbability(_cProbability._pC);
        pro._probabilityR = pro.ViewProbability(_cProbability._pR);
        pro._probabilitySR = pro.ViewProbability(_cProbability._pSR);
        pro._probabilitySSR = pro.ViewProbability(_cProbability._pSSR); 
    }
    #endregion

    #region 데이터 클래스 
    [Serializable]
    public class PieceReward
    {
        [Header("중복시 얻는 조각")]
        [SerializeField] private int _c = 1; 
        [SerializeField] private int _r = 2; 
        [SerializeField] private int _sr = 3;
        [SerializeField] private int _ssr = 4;

        public int GradeC => _c;
        public int GradeR => _r;
        public int GradeSR => _sr;
        public int GradeSSR => _ssr;
    }

    public class ProbGrade
    {
        private List<int> _gradePool = new();

        public List<int> GradePool => _gradePool;
        public void AddProbability(int index, int amount)
        {

            if (amount < 0)
            {
                return;
            }

            for (int j = 0; j < amount; j++)
            {
                _gradePool.Add(index);
            }

        }
    }
    [Serializable]
    public class Probability
    {
        private List<int> _gachaPool = new();

        private ProbGrade _gradeC = new(); 
        private ProbGrade _gradeR = new(); 
        private ProbGrade _gradeSR = new(); 
        private ProbGrade _gradeSSR = new(); 
         

        [Header("확률조정")]
        [Range(0, 100)] public int _pC = 1;
        [Range(0, 100)] public int _pR = 1;
        [Range(0, 100)] public int _pSR = 1;
        [Range(0, 100)] public int _pSSR = 1;

        public List<int> GachaPool => _gachaPool;
        public ProbGrade GradeC => _gradeC;
        public ProbGrade GradeR => _gradeR;
        public ProbGrade GradeSR => _gradeSR;
        public ProbGrade GradeSSR => _gradeSSR;

        [Header("실제 확률")]
        public float _probabilityC;
        public float _probabilityR;
        public float _probabilitySR;
        public float _probabilitySSR;

        public float ViewProbability(int pgrade)
        {
            float pro = (float)pgrade / (_pC + _pR + _pSR + _pSSR);
            
            return pro;
        }
        public void CreateProbability(List<CCompanionData> data)
        {
            _gachaPool.Clear();

            for (int i = 0; i < data.Count; i++)
            {
                switch (data[i].grade)
                {
                    case Grade.C:
                        _gradeC.AddProbability(i,_pC); 
                        break;
                    case Grade.R:
                        _gradeR.AddProbability(i, _pC); 
                        break;
                    case Grade.SR:
                        _gradeSR.AddProbability(i, _pC); 
                        break;
                    case Grade.SSR:
                        _gradeSSR.AddProbability(i, _pC); 
                        break;
                    default:
                        break;
                }

            }

            MergeProbability(_gradeC); 
            MergeProbability(_gradeR); 
            MergeProbability(_gradeSR); 
            MergeProbability(_gradeSSR);  
        }
        public void CreateProbability(List<CEquipmentData> data)
        {
            _gachaPool.Clear();

            for (int i = 0; i < data.Count; i++)
            {
                switch (data[i].grade)
                {
                    case Grade.C:
                        _gradeC.AddProbability(i, _pC);
                        break;
                    case Grade.R:
                        _gradeR.AddProbability(i, _pC);
                        break;
                    case Grade.SR:
                        _gradeSR.AddProbability(i, _pC);
                        break;
                    case Grade.SSR:
                        _gradeSSR.AddProbability(i, _pC);
                        break;
                    default:
                        break;
                }

            }

            MergeProbability(_gradeC);
            MergeProbability(_gradeR);
            MergeProbability(_gradeSR);
            MergeProbability(_gradeSSR);
        }
          
        void MergeProbability(ProbGrade pool)
        { 
            for (int i = 0; i < pool.GradePool.Count; i++)
            {
                _gachaPool.Add(pool.GradePool[i]);
            }
             
        }
        
    }

    [Serializable]
    public class GachaCost
    {
        [SerializeField] private int _cost = 100;
        [Tooltip("단차는 기본적으로 1이 들어간다")]
        [SerializeField] private int _multiNum = 10;

        public int Cost => _cost; 
        public int MultiNum => _multiNum;
    }
    #endregion

}
