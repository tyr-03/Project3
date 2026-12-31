using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 프리팹을 Camp씬에 넣고 CGachaResultPanel에서 참조하여 사용한다
/// </summary>
public class CSoundcontrollerGacha : CSoundController
{
    public static CSoundcontrollerGacha Instance { get; private set; }

    [Header("등급, 재생 위치, 재생 딜레이")]
    [SerializeField] private List<Offset> _offsetList = new();

    private Dictionary<Grade, Offset> _offsetDi = new();
     
    #region 이벤트 함수 
    protected override void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        base.Awake();

        SetOffsetDi();
    }

    protected override void OnDestroy()
    {
        if (Instance != null && Instance == this)
        {
            Instance = null;
        }

        base.OnDestroy();
    }

    private void OnValidate()
    {
        SetOffsetDi();
    }
    #endregion

    #region 퍼블릭 함수
    public void PlayGachaSound(Grade grade)
    {
        //C등급은 소리 안나오게
        if (grade == Grade.C)
        {
            return;
        }

        StopSound();

        Offset offset = _offsetDi[grade];

        PlayGradeSound(offset);
    }
    #endregion

    #region 내부 함수 
    private void PlayGradeSound(Offset offset)
    {
        AudioClip clip = _soundClip.Clips[offset.Grade];

        _source.clip = clip;
        _source.time = Mathf.Clamp(offset.TimeOffset, 0f, clip.length - 0.01f);
        _source.PlayDelayed(Mathf.Max(0f, offset.DelayOffset));
    }

    private void SetOffsetDi()
    {
        Grade[] grades = Enum.GetValues(typeof(Grade)) as Grade[];
         
        if (_offsetList.Count > grades.Length)
        {
            _offsetList.RemoveRange(grades.Length, _offsetList.Count - grades.Length);
        }

        while (_offsetList.Count < grades.Length)
        {
            _offsetList.Add(new Offset());
        }

        _offsetDi.Clear();

        for (int i = 0; i < grades.Length; i++)
        {
            _offsetList[i].SetGrade(grades[i].ToString());
            _offsetDi.Add(grades[i], _offsetList[i]);
        } 
    } 
    #endregion

}
[Serializable]
public class Offset
{
    [Tooltip("등급")]
    [SerializeField] private string _grade;
    [Tooltip("재생 위치")]
    [SerializeField] private float _timeOffset;
    [Tooltip("재생 딜레이")]
    [SerializeField] private float _delayOffset;
 
    public string Grade => _grade;
    public float TimeOffset => _timeOffset;
    public float DelayOffset => _delayOffset;

    public void SetGrade(string grade)
    {
        _grade = grade;
    } 
}

