using UnityEngine;

#region 상세 설명
/*
[UI에서만 쓰는 색을 모아 둔 곳]
- 색을 바꿀 때는 여기 값만 고친다. 새 색은 EUIColor에 이름을 추가하고 Get에 값을 적는다.
- 색이 늘 같은 그래픽은 CUIColorSetter를 붙이고, 상태에 따라 바뀌는 색은 코드에서 Get으로 가져온다.
- 등급 글자와 선의 색은 여기에 없다. CGradeColors에서 가져온다.
- 카드 배경은 그 위의 그림이 잘 보이도록 등급 글자보다 어둡고 흐린 색을 쓴다. 동료와 총기가 같은 색을 쓴다.
*/
#endregion
/// <summary>
/// UI 전용 색 (바탕, 글자, 선택 상태, 전투 표시, 등급별 카드 배경)
/// 사용 방법
///  - CUIColors.Get(EUIColor.Focused), CUIColors.GetCardBackground(등급)처럼 부른다. static이라 따로 붙이거나 만들 필요가 없다.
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
    /// 동료와 총기 카드에서 그림 뒤에 깔리는 등급별 배경색
    /// </summary>
    public static Color32 GetCardBackground(Grade grade)
    {
        switch (grade)
        {
            case Grade.R:
                return new Color32(0x70, 0x90, 0x7E, 0xFF);

            case Grade.SR:
                return new Color32(0x75, 0x8F, 0xB2, 0xFF);

            case Grade.SSR:
                return new Color32(0x8E, 0x7F, 0xA8, 0xFF);

            default:
                return new Color32(0x84, 0x86, 0x85, 0xFF);
        }
    }
}
