using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 성급을 별 다섯 개로 보여 준다. 돌파하면 채워질 별은 테두리만 그린다.
/// 사용 방법
///  - _stars에 별 그림을 왼쪽부터 연결하고 Draw(지금 성급, 돌파 뒤 성급)를 부른다. 돌파를 보여 주지 않으면 두 값을 같게 넣는다.
/// </summary>
public class CStarView : MonoBehaviour
{
    #region 인스펙터
    [SerializeField] private Image[] _stars;
    [SerializeField] private Sprite _fillSprite;
    [SerializeField] private Sprite _outlineSprite;
    #endregion

    public void Draw(int star, int nextStar)
    {
        for (int i = 0; i < _stars.Length; i++)
        {
            bool isNext = i >= star && i < nextStar;
            _stars[i].sprite = isNext ? _outlineSprite : _fillSprite;
            _stars[i].color = CUIColors.Get(i < nextStar ? EUIColor.Highlight : EUIColor.IconCell);
        }
    }
}
