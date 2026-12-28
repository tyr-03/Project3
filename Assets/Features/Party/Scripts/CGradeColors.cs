using UnityEngine;

/// <summary>
/// 등급 표시 색상 (C 회색, R 초록색, SR 파란색, SSR 보라색)
/// </summary>
public static class CGradeColors
{
    public static Color Get(Grade grade)
    {
        switch (grade)
        {
            case Grade.R: 
                return new Color32(0x62, 0xDB, 0xAF, 0xFF);

            case Grade.SR: 
                return new Color32(0x72, 0xAC, 0xFF, 0xFF);

            case Grade.SSR:
                return new Color32(0xD2, 0x9C, 0xFF, 0xFF);

            default:
                return new Color32(0xA0, 0xA0, 0xA0, 0xFF);
        }
    }

}
