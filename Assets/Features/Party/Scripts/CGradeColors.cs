using UnityEngine;

/// <summary>
/// 등급 표시 색상 (C 흰색, R 초록색, SR 파란색, SSR 보라색)
/// </summary>
public static class CGradeColors
{
    public static Color Get(Grade grade)
    {
        switch (grade)
        {
            case Grade.R: 
                return new Color(0.30f, 0.80f, 0.30f);

            case Grade.SR: 
                return new Color(0.30f, 0.55f, 1.00f);

            case Grade.SSR:
                return new Color(0.70f, 0.35f, 0.95f);

            default:
                return Color.white;
        }
    }

}
