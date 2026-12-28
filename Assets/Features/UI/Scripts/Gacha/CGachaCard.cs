using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 소환 결과 창의 카드 한 장. 등급 바탕과 그림, 이름과 등급, 신규 표시 또는 받은 조각 수를 그린다.
/// 사용 방법
///  - UIGachaCard 프리팹에 있다. CGachaResultPanel이 만들어 Draw(결과)를 부른다.
/// </summary>
public class CGachaCard : MonoBehaviour
{
    #region 상수
    private const string PieceFormat = "+{0}";
    #endregion

    #region 인스펙터
    [SerializeField] private CUIArtData _art;
    [SerializeField] private Image _background;
    [SerializeField] private TMP_Text _markLabel;       // 그림 뒤 큰 등급 글자
    [SerializeField] private Image _companionPicture;
    [SerializeField] private Image _gunPicture;
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _gradeLabel;
    [SerializeField] private GameObject _newMark;
    [SerializeField] private GameObject _pieceRoot;     // 조각 아이콘 + 받은 수
    [SerializeField] private TMP_Text _pieceLabel;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_art == null || _background == null || _markLabel == null || _companionPicture == null || _gunPicture == null
            || _nameLabel == null || _gradeLabel == null || _newMark == null || _pieceRoot == null || _pieceLabel == null)
        {
            Debug.LogError("[GachaCard] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion
    }
    #endregion

    /// <summary>
    /// 결과 한 장을 그린다.
    /// </summary>
    public void Draw(CGachaResult result)
    {
        Image picture = result.isGun ? _gunPicture : _companionPicture;
        _companionPicture.gameObject.SetActive(!result.isGun);
        _gunPicture.gameObject.SetActive(result.isGun);
        picture.sprite = result.portrait;
        picture.enabled = result.portrait != null;

        string gradeText = result.grade.ToString();
        _background.sprite = _art.GetGradeBackground(result.grade);
        _markLabel.text = gradeText;
        _nameLabel.text = result.displayName;
        _gradeLabel.text = gradeText;
        _gradeLabel.color = CGradeColors.Get(result.grade);

        _newMark.SetActive(result.isNew);
        _pieceRoot.SetActive(!result.isNew);
        _pieceLabel.text = string.Format(PieceFormat, result.pieces);
    }
}
