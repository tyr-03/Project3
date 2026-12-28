using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 소환 화면 왼쪽 배너 목록의 한 줄. 분류 글자, 배너 이름, 오른쪽 그림을 그린다.
/// 사용 방법
///  - UIGacha 프리팹의 BannerList 아래에 있다. CGachaScreen이 Draw로 채우고 SetSelected로 고른 줄을 알려 준다.
///  - 누르거나 방향 입력으로 커서가 오면 OnChosen으로 알린다.
/// </summary>
public class CGachaBannerTab : MonoBehaviour, ISelectHandler
{
    #region 인스펙터
    [SerializeField] private Button _button;
    [SerializeField] private CUICellView _cellView;
    [SerializeField] private Image _thumb;
    [SerializeField] private TMP_Text _captionLabel;
    [SerializeField] private TMP_Text _nameLabel;
    #endregion

    #region 내부 변수
    private Color _captionColor = Color.white;
    private bool _isHighlighted;
    #endregion

    #region 프로퍼티
    public Button Button => _button;
    #endregion

    #region 이벤트
    // 이 줄에 커서가 왔을 때
    public event Action<CGachaBannerTab> OnChosen;
    #endregion

    #region 이벤트 함수
    private void Awake()
    {
        #region NullCheck
        if (_button == null || _cellView == null || _thumb == null || _captionLabel == null || _nameLabel == null)
        {
            Debug.LogError("[GachaBannerTab] 인스펙터에 연결되지 않은 참조가 있습니다.", this);
            enabled = false;
            return;
        }
        #endregion
    }

    private void OnEnable()
    {
        _cellView.OnHighlighted += HandleHighlighted;
        HandleHighlighted(_cellView.IsHighlighted);
    }

    private void OnDisable()
    {
        _cellView.OnHighlighted -= HandleHighlighted;
    }
    #endregion

    /// <summary>
    /// 배너 한 줄을 그린다.
    /// </summary>
    /// <param name="caption">이름 위의 분류 글자 (상시, 직군 한정)</param>
    /// <param name="bannerName">배너 이름</param>
    /// <param name="captionColor">고르지 않았을 때 분류 글자 색</param>
    /// <param name="thumb">오른쪽 그림</param>
    public void Draw(string caption, string bannerName, Color captionColor, Sprite thumb)
    {
        _captionLabel.text = caption;
        _nameLabel.text = bannerName;
        _thumb.sprite = thumb;
        _captionColor = captionColor;
        DrawCaption();
    }

    /// <summary>
    /// 지금 보고 있는 배너로 표시할지 정한다.
    /// </summary>
    public void SetSelected(bool isSelected)
    {
        _cellView.SetSelected(isSelected);
    }

    public void OnSelect(BaseEventData eventData)
    {
        OnChosen?.Invoke(this);
    }

    private void HandleHighlighted(bool isHighlighted)
    {
        _isHighlighted = isHighlighted;
        DrawCaption();
    }

    private void DrawCaption()
    {
        _captionLabel.color = _isHighlighted ? (Color)CUIColors.Get(EUIColor.Text) : _captionColor;
    }
}
