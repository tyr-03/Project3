using UnityEngine;
using UnityEngine.UI;
using TMPro;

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

    [Header("저채도 등급 배지 (없어도 됨)")]
    [Tooltip("채우면 배지는 이 색, 등급 글자만 등급별 색 (C, R, SR, SSR 순서)")]
    [SerializeField] private Color[] _gradeTexts;
    [SerializeField] private Color _badgeColor = new Color(0.12f, 0.2f, 0.27f, 1f);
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

        int index = (int)grade;
        if (_gradeTexts != null && index < _gradeTexts.Length)
        {
            _gradeBadge.color = _badgeColor;
            _gradeLabel.color = _gradeTexts[index];
        }
        _nameLabel.text = displayName;
        _kindLabel.text = kindName;
        _rateLabel.text = string.Format(RateFormat, rate);
    }
}
