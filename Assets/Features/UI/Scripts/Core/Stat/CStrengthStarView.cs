using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 배수 하나를 별 다섯 개로 보여 준다. 다 차면 다음 색으로 덮어 간다.
/// 사용 방법
///  - _backs와 _fills에 별 그림을 왼쪽부터 연결한다. _fills는 Image Type을 Filled(가로, 왼쪽부터)로 둔다.
///  - _layerColors에 덮어 가는 색을 순서대로 넣고 Draw(배수)를 부른다.
/// </summary>
public class CStrengthStarView : MonoBehaviour
{
    #region 상수
    private const float StarsPerMultiplier = 0.5f;
    private const int QuarterCount = 4;
    private const float QuarterFill = 0.36f;
    #endregion

    #region 인스펙터
    [SerializeField] private Image[] _backs;
    [SerializeField] private Image[] _fills;
    [SerializeField] private Color[] _layerColors;
    #endregion

    public void Draw(float multiplier)
    {
        int quarters = Mathf.FloorToInt(multiplier * StarsPerMultiplier * QuarterCount + 0.5f);

        for (int i = 0; i < _backs.Length; i++)
        {
            _backs[i].color = CUIColors.Get(EUIColor.IconCell);
            _fills[i].fillAmount = 0.0f;

            for (int layer = 0; layer < _layerColors.Length; layer++)
            {
                int left = quarters - (layer * _backs.Length + i) * QuarterCount;

                if (left >= QuarterCount)
                {
                    _backs[i].color = _layerColors[layer];
                }
                else if (left > 0)
                {
                    _fills[i].color = _layerColors[layer];
                    _fills[i].fillAmount = GetFill(left);
                }
            }
        }
    }

    private float GetFill(int quarters)
    {
        switch (quarters)
        {
            case 1:
                return QuarterFill;

            case 2:
                return 0.5f;

            default:
                return 1.0f - QuarterFill;
        }
    }
}
