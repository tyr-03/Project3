using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI 전용 색 (바탕, 글자, 선택 상태, 전투 표시)
/// 사용 방법
///  - CUIColors.Get(EUIColor.Focused)처럼 부른다. 투명도만 바꿀 때는 CUIColors.SetAlpha(그래픽, 투명도). static이라 따로 붙이거나 만들 필요가 없다.
/// </summary>
public static class CUIColors
{
    /// <summary>
    /// 색 이름에 맞는 색
    /// </summary>
    public static Color32 Get(EUIColor color)
    {
        switch (color)
        {
            case EUIColor.Body:
                return new Color32(0x0B, 0x0C, 0x0B, 0xFF);

            case EUIColor.IconCell:
                return new Color32(0x42, 0x46, 0x46, 0xFF);

            case EUIColor.Button:
                return new Color32(0x26, 0x2A, 0x28, 0xFF);

            case EUIColor.ButtonOutline:
                return new Color32(0x6B, 0x6F, 0x6F, 0xFF);

            case EUIColor.Text:
                return new Color32(0xED, 0xEC, 0xEB, 0xFF);

            case EUIColor.SubText:
                return new Color32(0xA6, 0xA8, 0xA8, 0xFF);

            case EUIColor.Focused:
                return new Color32(0xCE, 0x66, 0x1A, 0xFF);

            case EUIColor.Selected:
                return new Color32(0x7B, 0x3F, 0x0F, 0xFF);

            case EUIColor.AccentLine:
                return new Color32(0xE4, 0x76, 0x0B, 0xFF);

            case EUIColor.Hp:
                return new Color32(0xE4, 0x43, 0x3A, 0xFF);

            case EUIColor.Shield:
                return new Color32(0x9B, 0xC2, 0xE8, 0xFF);

            case EUIColor.Progress:
                return new Color32(0xB3, 0xA9, 0x8D, 0xFF);

            case EUIColor.Increase:
                return new Color32(0x58, 0xB2, 0x26, 0xFF);

            case EUIColor.Decrease:
                return new Color32(0xFF, 0x6A, 0x5E, 0xFF);

            case EUIColor.Highlight:
                return new Color32(0xF0, 0xC0, 0x6C, 0xFF);

            case EUIColor.TitleBand:
                return new Color32(0x42, 0x25, 0x0F, 0xFF);

            default:
                return Color.white;
        }
    }

    /// <summary>
    /// 색은 그대로 두고 투명도만 바꾼다.
    /// </summary>
    public static void SetAlpha(Graphic graphic, float alpha)
    {
        Color color = graphic.color;
        color.a = alpha;
        graphic.color = color;
    }
}
