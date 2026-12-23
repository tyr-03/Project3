using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 소환 화면 왼쪽 배너 목록의 한 줄. 분류 글자, 배너 이름, 오른쪽 그림, 선택 테두리를 그린다.
/// 사용 방법
///  - UIGacha 프리팹의 BannerList 아래에 있다. CGachaScreen이 모드에 맞는 배너 값으로 Draw를 부른다.
/// </summary>
public class CGachaBannerTab : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private Button _button;
    [SerializeField] private Image _background;
    [SerializeField] private Image _thumb;
    [SerializeField] private TMP_Text _captionLabel;
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private GameObject _selectedFrame;
    #endregion

    #region 프로퍼티
    public Button Button => _button;
    #endregion

    /// <summary>
    /// 배너 한 줄을 그린다.
    /// </summary>
    /// <param name="caption">위 작은 분류 글자 (상시, 직군 한정)</param>
    /// <param name="bannerName">배너 이름</param>
    /// <param name="captionColor">분류 글자 색</param>
    /// <param name="background">바탕색</param>
    /// <param name="thumb">오른쪽 그림 (없으면 숨김)</param>
    public void Draw(string caption, string bannerName, Color captionColor, Color background, Sprite thumb)
    {
        _captionLabel.text = caption;
        _captionLabel.color = captionColor;
        _nameLabel.text = bannerName;
        _background.color = background;
        _thumb.sprite = thumb;
        _thumb.enabled = thumb != null;
    }

    public void SetSelected(bool isSelected)
    {
        if (_selectedFrame != null)
        {
            _selectedFrame.SetActive(isSelected);
        }
    }
}
