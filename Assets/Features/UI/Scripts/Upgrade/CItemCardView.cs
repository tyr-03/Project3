using UnityEngine;
using UnityEngine.UI;
using TMPro;

#region 상세 설명
/*
동료나 총기 하나를 카드로 그린다. 오른쪽 목록의 카드와 편성 슬롯이 같이 쓴다.
- 그림 칸: 등급 배경 위에 동료 그림이나 총기 그림
- 왼쪽 위 칸: 편성 번호, 총을 든 동료 얼굴(또는 "알파"), 레벨, 성급. 값이 없는 칸은 꺼지고 나머지가 왼쪽으로 붙는다. (LayoutGroup)
- 이름 칸: 역할이나 총기 종류 아이콘, 이름, 등급, 등급 색 선

칸의 색(고름, 커서)은 CUICellView가 바꾼다. 등급 글자는 등급마다 색이 달라서 강조 중일 때만 흰색으로 여기서 바꾼다.
*/
#endregion
/// <summary>
/// 동료, 총기 카드의 그림과 글자를 채운다.
/// 사용 방법
///  - UIItemCard, UIFormationSlot 프리팹에 있다. 카드를 쓰는 쪽이 Draw(값)를 부른다.
///  - 고름, 커서, 어두움 표시는 같은 오브젝트의 CUICellView가 맡는다. (Cell)
/// </summary>
[RequireComponent(typeof(CUICellView))]
public class CItemCardView : MonoBehaviour
{
    #region 상수
    private const string LevelFormat = "Lv.{0}";
    #endregion

    #region 인스펙터
    [SerializeField] private CUIArtData _art;

    [Header("그림 칸")]
    [SerializeField] private Image _background;
    [SerializeField] private Image _companionPicture;
    [SerializeField] private Image _gunPicture;
    [Tooltip("켜면 동료를 전신 그림으로, 끄면 카드 그림으로 보여 준다")]
    [SerializeField] private bool _useFullPicture;

    [Header("왼쪽 위 칸")]
    [SerializeField] private GameObject _numberCell;
    [SerializeField] private TMP_Text _numberLabel;
    [SerializeField] private Image _ownerFace;
    [SerializeField] private GameObject _alphaCell;
    [SerializeField] private TMP_Text _levelLabel;
    [SerializeField] private GameObject _starCell;
    [SerializeField] private TMP_Text _starLabel;

    [Header("이름 칸")]
    [SerializeField] private Image _kindIcon;
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _gradeLabel;
    [SerializeField] private Image _gradeLine;
    #endregion

    #region 내부 변수
    private CUICellView _cell;
    private bool _isHighlighted;
    // 끄는 동안 쓰는 사본에도 색이 복사되도록 직렬화한다
    [SerializeField, HideInInspector] private Color _gradeColor = Color.white;
    #endregion

    #region 프로퍼티
    // 고름, 커서, 어두움 표시
    public CUICellView Cell
    {
        get
        {
            // 카드를 만든 바로 그 프레임에 값을 채울 수 있어 처음 쓸 때 찾음
            if (_cell == null)
            {
                _cell = GetComponent<CUICellView>();
            }

            return _cell;
        }
    }
    #endregion

    #region 이벤트 함수
    private void OnEnable()
    {
        Cell.OnHighlighted += HandleHighlighted;
        HandleHighlighted(Cell.IsHighlighted);
    }

    private void OnDisable()
    {
        Cell.OnHighlighted -= HandleHighlighted;
    }
    #endregion

    /// <summary>
    /// 카드를 채운다.
    /// </summary>
    /// <param name="entry">그릴 동료나 총기</param>
    /// <param name="showStar">성급 칸을 보일지 (편성과 알파 장비 화면)</param>
    public void Draw(CUpgradeEntry entry, bool showStar)
    {
        bool isGun = entry.gunType.HasValue;
        _background.sprite = _art.GetGradeBackground(entry.grade);
        _companionPicture.gameObject.SetActive(!isGun);
        _gunPicture.gameObject.SetActive(isGun);

        if (isGun)
        {
            _gunPicture.sprite = _art.GetGunPicture(entry.gunType.Value, entry.grade, entry.isTutorialGun);
            _kindIcon.sprite = _art.GetGunIcon(entry.icon, entry.gunType.Value, entry.isTutorialGun);
        }
        else
        {
            _companionPicture.sprite = _useFullPicture ? entry.portrait : entry.icon;
            _kindIcon.sprite = _art.GetRoleIcon(entry.companionType);
        }

        _numberCell.SetActive(entry.partyNumber > 0);
        _numberLabel.text = entry.partyNumber.ToString();
        _ownerFace.gameObject.SetActive(entry.ownerFace != null);
        _ownerFace.sprite = entry.ownerFace;
        _alphaCell.SetActive(entry.isAlphaGun);
        _levelLabel.text = string.Format(LevelFormat, entry.level);
        _starCell.SetActive(showStar);
        _starLabel.text = entry.star.ToString();

        _nameLabel.text = entry.displayName;
        _gradeLabel.text = entry.grade.ToString();
        _gradeColor = CGradeColors.Get(entry.grade);
        DrawGrade();
    }

    // 카드를 고르거나 커서가 왔을 때
    private void HandleHighlighted(bool isHighlighted)
    {
        _isHighlighted = isHighlighted;
        DrawGrade();
    }

    private void DrawGrade()
    {
        _gradeLabel.color = _isHighlighted ? Color.white : _gradeColor;
        _gradeLine.color = _gradeColor;
        _gradeLine.enabled = !_isHighlighted;
    }
}
