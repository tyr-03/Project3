using System;
using System.Collections;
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
 


