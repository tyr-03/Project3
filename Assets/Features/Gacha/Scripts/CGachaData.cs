using System; 
using System.Collections.Generic;
using UnityEngine;

public class CGachaData
{ 
}
 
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

[Serializable]
public class ProDatas
{
    [SerializeField] private CUpgradableData _data;

    [Header("캐릭터 ID")]
    [SerializeField] private string _id;
    [SerializeField] private Grade _grade;

    [Header("확률 조정 가중치")]
    [SerializeField][Range(0, 100)] private int _weight;

    [Header("실제 확률")] 
    [SerializeField] public float Probability;

    #region 프로퍼티  
    public int Weight => _weight; 
    public CUpgradableData Data => _data;
    #endregion

    public void InputData()
    {
        if(_data == null)
        {
            return;
        }

        _id = _data.Id;
        _grade = _data.grade;
    }
}
[Serializable]
public class ProbGrade
{
    private List<int> _gradePool = new();

    public List<int> GradePool => _gradePool;
     
    /// <summary>
    /// 등급별 확률
    /// </summary>
    public float GradeProb;
     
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
    /// <summary>
    /// 총 확률이 들어갈 리스트
    /// </summary>
    private List<int> _gachaPool = new();
     
    [Header("등급 확률")]
    [SerializeField] private ProbGrade _gradeC = new();
    [SerializeField] private ProbGrade _gradeR = new();
    [SerializeField] private ProbGrade _gradeSR = new();
    [SerializeField] private ProbGrade _gradeSSR = new();

    [Header("개별 확률")]
    [SerializeField] private List<ProDatas> _proDatas = new();

    #region 프로퍼티 
    public List<int> GachaPool => _gachaPool;
    public ProbGrade GradeC => _gradeC;
    public ProbGrade GradeR => _gradeR;
    public ProbGrade GradeSR => _gradeSR;
    public ProbGrade GradeSSR => _gradeSSR;

    /// <summary>
    /// 개별확률이 들어갈 리스트
    /// </summary>
    public List<ProDatas> ProDatas => _proDatas;
    #endregion
      
    public void ViewProbability()
    {
        int weight = 0;

        for(int i = 0; i < _proDatas.Count; i++)
        { 
            weight += _proDatas[i].Weight;
        }
           
        for(int i = 0; i < _proDatas.Count; i++)
        {
            if (weight == 0)
            {
                _proDatas[i].Probability = 0f;
                continue;
            }
            _proDatas[i].Probability = (float)_proDatas[i].Weight / weight;
        }

        
    } 

    public void CreateProbability()
    {
        _gachaPool.Clear(); 
        _gradeC.GradePool.Clear();
        _gradeR.GradePool.Clear();
        _gradeSR.GradePool.Clear();
        _gradeSSR.GradePool.Clear();

        InputData();


        for (int i = 0; i < _proDatas.Count; i++) 
        {
            if(_proDatas[i].Data == null)
            { 
                continue;
            }

            switch (_proDatas[i].Data.grade)
            {
                case Grade.C:
                    _gradeC.AddProbability(i, _proDatas[i].Weight);
                    break;
                case Grade.R:
                    _gradeR.AddProbability(i, _proDatas[i].Weight);
                    break;
                case Grade.SR:
                    _gradeSR.AddProbability(i, _proDatas[i].Weight);
                    break;
                case Grade.SSR:
                    _gradeSSR.AddProbability(i, _proDatas[i].Weight);
                    break;
                default:
                    break;
            }
        }
         
        MergeProbability(_gradeC);
        MergeProbability(_gradeR);
        MergeProbability(_gradeSR);
        MergeProbability(_gradeSSR);

        SetGradeProb(_gradeC);
        SetGradeProb(_gradeR);
        SetGradeProb(_gradeSR);
        SetGradeProb(_gradeSSR);
    }

    private void SetGradeProb(ProbGrade grade)
    {
        grade.GradeProb = (float)grade.GradePool.Count / GachaPool.Count; 
    }

    public void InputData()
    {
        for (int i = 0; i < _proDatas.Count; i++)
        {
            _proDatas[i].InputData();
        }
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
 


