using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 소환 결과 창의 카드 한 장. 그림, 이름, 등급 테두리, 신규 표시 또는 받은 조각 수를 그린다.
/// 사용 방법
///  - UIGachaCard 프리팹에 있다. CGachaResultPanel이 만들어 Setup(결과)을 부른다.
/// </summary>
public class CGachaCard : MonoBehaviour
{
    #region 상수
    private const string NewText = "NEW";
    private const string PieceFormat = "중복 · 조각 +{0}";
    #endregion

    #region 인스펙터
    [SerializeField] private Image _frame;          // 등급 색 테두리
    [SerializeField] private Image _portrait;
    [SerializeField] private TMP_Text _gradeLabel;
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _newLabel;
    [SerializeField] private TMP_Text _pieceLabel;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_frame == null || _portrait == null || _gradeLabel == null || _nameLabel == null
            || _newLabel == null || _pieceLabel == null)
        {
            Debug.LogError("[GachaCard] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion

        _newLabel.text = NewText;
    }
    #endregion

    /// <summary>
    /// 결과 한 장을 그린다.
    /// </summary>
    public void Setup(GachaResultData result)
    {
        _frame.color = CGradeColors.Get(result.grade);
        _gradeLabel.text = result.grade.ToString();
        _nameLabel.text = result.displayName;

        _portrait.sprite = result.portrait;
        _portrait.enabled = result.portrait != null;

        _newLabel.gameObject.SetActive(result.isNew);
        _pieceLabel.gameObject.SetActive(!result.isNew);
        _pieceLabel.text = string.Format(PieceFormat, result.pieces);
    }
}
