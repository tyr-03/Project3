using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 능력치 한 줄 (아이콘, 이름, 값). 전체 능력치 창, 레벨업 창, 능력치 비교 창이 같이 쓴다.
/// 사용 방법
///  - UIStatRow(값 하나), UIStatRowGrow(지금과 뒤), UIStatRowCompare(두 총기 비교) 프리팹에 있다.
///  - 창이 DrawValue / DrawGrowth / DrawCompare 중 하나로 채운다. 값 하나만 쓰는 줄은 _leftLabel을 비워 둔다.
/// </summary>
public class CStatRowView : MonoBehaviour
{
    #region 상수
    private const string NoValueText = "-";
    #endregion

    #region 인스펙터
    [SerializeField] private CUIArtData _art;
    [SerializeField] private Image _icon;
    [SerializeField] private TMP_Text _nameLabel;
    [SerializeField] private TMP_Text _leftLabel;
    [SerializeField] private TMP_Text _rightLabel;
    #endregion

    /// <summary>
    /// 값 하나만 보여 준다.
    /// </summary>
    public void DrawValue(EStatKind kind, float value)
    {
        DrawName(kind);
        _rightLabel.text = CStatText.Format(kind, value);
    }

    /// <summary>
    /// 지금 값과 강화한 뒤의 값을 보여 준다.
    /// </summary>
    public void DrawGrowth(EStatKind kind, float now, float after)
    {
        DrawValue(kind, after);
        _leftLabel.text = CStatText.Format(kind, now);
    }

    /// <summary>
    /// 두 총기의 값을 비교한다. 오른쪽 값이 높으면 초록, 낮으면 빨강, 화면 글자가 같으면 둘 다 회색이다.
    /// </summary>
    /// <param name="left">왼쪽 총기의 능력치. 총기가 없으면 null</param>
    /// <param name="right">오른쪽 총기의 능력치</param>
    public void DrawCompare(EStatKind kind, CStatValues left, CStatValues right)
    {
        DrawValue(kind, right.Get(kind));
        _leftLabel.text = left != null ? CStatText.Format(kind, left.Get(kind)) : NoValueText;

        bool isSame = _leftLabel.text == _rightLabel.text;
        EUIColor rightColor = EUIColor.Text;

        if (isSame)
        {
            rightColor = EUIColor.SubText;
        }
        else if (left != null)
        {
            rightColor = right.Get(kind) > left.Get(kind) ? EUIColor.Increase : EUIColor.Decrease;
        }

        _leftLabel.color = CUIColors.Get(isSame ? EUIColor.SubText : EUIColor.Text);
        _rightLabel.color = CUIColors.Get(rightColor);
    }

    private void DrawName(EStatKind kind)
    {
        _icon.sprite = _art.GetStatIcon(kind);
        _nameLabel.text = CStatText.GetName(kind);
    }
}
