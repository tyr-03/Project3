using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 소환 결과 창의 카드 한 장. 그림, 이름, 등급 테두리, 신규 표시 또는 받은 조각 수를 그린다.
/// 10회 결과 카드: 등급색 그림 칸 + 뒤 큰 등급 글자 + 왼쪽 위 등급 꼬리표 + 아래 등급색 줄.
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
    [SerializeField] private Image _frame;          // 등급 색 테두리 (아래 등급색 줄)
    [SerializeField] private Image _portrait;
    [SerializeField] private TMP_Text _gradeLabel;
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _newLabel;
    [SerializeField] private TMP_Text _pieceLabel;

    [Header("등급별 꾸밈 (없어도 됨, 순서: C, R, SR, SSR)")]
    [SerializeField] private Image _portraitBack;       // 그림 칸 바탕
    [SerializeField] private TMP_Text _markLabel;       // 그림 뒤 큰 등급 글자
    [SerializeField] private Color[] _gradeBacks;
    [SerializeField] private Color[] _gunBacks;         // 총기는 어두운 모델이 보이게 밝은 바탕
    [SerializeField] private Color[] _gradeTexts;
    [SerializeField] private Color _markColor = new Color(1f, 1f, 1f, 0.13f);
    [SerializeField] private Color _gunMarkColor = new Color(0.13f, 0.2f, 0.38f, 0.22f);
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
    public void Setup(CGachaResult result)
    {
        _frame.color = CGradeColors.Get(result.grade);
        _gradeLabel.text = result.grade.ToString();
        _nameLabel.text = result.displayName;

        _portrait.sprite = result.portrait;
        _portrait.enabled = result.portrait != null;

        _newLabel.gameObject.SetActive(result.isNew);
        _pieceLabel.gameObject.SetActive(!result.isNew);
        _pieceLabel.text = string.Format(PieceFormat, result.pieces);

        int index = (int)result.grade;
        Color[] backs = result.isGun && _gunBacks != null && _gunBacks.Length > 0 ? _gunBacks : _gradeBacks;
        if (_portraitBack != null && backs != null && index < backs.Length)
        {
            _portraitBack.color = backs[index];
        }

        if (_gradeTexts != null && index < _gradeTexts.Length)
        {
            _gradeLabel.color = _gradeTexts[index];
        }

        if (_markLabel != null)
        {
            _markLabel.text = result.grade.ToString();
            _markLabel.color = result.isGun ? _gunMarkColor : _markColor;
        }
    }
}
