using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 확률 정보 창의 한 줄 (등급, 이름, 계열, 개별 확률).
/// 사용 방법
///  - UIGachaRateRow 프리팹에 있다. CGachaRatePopup이 만들어 Setup을 부른다.
/// </summary>
public class CGachaRateRow : MonoBehaviour
{
    #region 상수
    private const string RateFormat = "{0:0.000}%";
    #endregion

    #region 인스펙터
    [SerializeField] private Image _gradeBadge;
    [SerializeField] private TMP_Text _gradeLabel;
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _kindLabel;
    [SerializeField] private TMP_Text _rateLabel;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_gradeBadge == null || _gradeLabel == null || _nameLabel == null || _kindLabel == null || _rateLabel == null)
        {
            Debug.LogError("[GachaRateRow] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion
    }
    #endregion

    /// <summary>
    /// 한 줄을 그린다.
    /// </summary>
    /// <param name="rate">확률 (퍼센트, 예: 2.5)</param>
    public void Setup(Grade grade, string displayName, string kindName, float rate)
    {
        _gradeBadge.color = CGradeColors.Get(grade);
        _gradeLabel.text = grade.ToString();
        _nameLabel.text = displayName;
        _kindLabel.text = kindName;
        _rateLabel.text = string.Format(RateFormat, rate);
    }
}
