using System.Collections.Generic;
using UnityEngine;
using TMPro;

/// <summary>
/// 확률 정보 창의 등급 묶음 하나. 위에 등급과 합계, 아래에 그 등급의 이름과 개별 확률을 늘어놓는다.
/// 사용 방법
///  - UIGacha 프리팹의 확률 정보 창에 등급마다 하나씩 있다. 어느 등급인지는 인스펙터의 _grade로 정한다.
///  - CGachaRatePopup이 Clear로 비우고, AddRow로 줄을 넣고, DrawTotal로 합계를 쓴다.
/// </summary>
public class CGachaRateGroup : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private Grade _grade;
    [SerializeField] private TMP_Text _gradeLabel;
    [SerializeField] private TMP_Text _totalLabel;
    [SerializeField] private Transform _rowParent;
    [SerializeField] private CGachaRateRow _rowPrefab;
    #endregion

    #region 내부 변수
    private readonly List<CGachaRateRow> _rows = new List<CGachaRateRow>();
    private int _rowCount;      // 지금 쓰는 줄 수 (뒤의 줄은 꺼 둠)
    #endregion

    #region 프로퍼티
    public Grade Grade => _grade;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_gradeLabel == null || _totalLabel == null || _rowParent == null || _rowPrefab == null)
        {
            Debug.LogError("[GachaRateGroup] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion
    }
    #endregion

    public void Clear()
    {
        _rowCount = 0;

        for (int i = 0; i < _rows.Count; i++)
        {
            _rows[i].gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// 묶음 아래에 한 줄을 넣는다.
    /// </summary>
    /// <param name="displayName">동료나 총기 이름</param>
    /// <param name="rate">확률 (퍼센트)</param>
    public void AddRow(string displayName, float rate)
    {
        if (_rowCount >= _rows.Count)
        {
            _rows.Add(Instantiate(_rowPrefab, _rowParent));
        }

        _rows[_rowCount].gameObject.SetActive(true);
        _rows[_rowCount].Draw(displayName, rate, false);
        _rowCount++;
    }

    /// <summary>
    /// 등급 글자와 등급 합계를 쓴다.
    /// </summary>
    /// <param name="rate">이 등급이 나올 확률 (퍼센트)</param>
    public void DrawTotal(float rate)
    {
        _gradeLabel.text = _grade.ToString();
        _gradeLabel.color = CGradeColors.Get(_grade);
        _totalLabel.text = string.Format(CGachaRateRow.RateFormat, rate);
    }
}
