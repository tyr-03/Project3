#region 상세 설명
/*
[화면에 넣을 이름을 다듬는 곳]
- 총기 이름에는 등급이 붙어 있다("산탄총 SSR"). 등급을 따로 그리는 화면은 RemoveGrade로 종류 이름만 쓴다.
- "총기가", "동료와"처럼 이름 뒤 조사는 마지막 글자의 받침에 따라 달라진다. Josa가 둘 중 하나를 고른다.
  한글 음절은 받침 28가지(없음 포함)마다 반복되므로, 첫 글자 '가'부터의 거리를 28로 나눈 나머지가 0이면 받침이 없다.
*/
#endregion
/// <summary>
/// 이름 글자 다듬기 (등급 빼기, 이/가·와/과 고르기)
/// 사용 방법
///  - CNameText.Josa(이름, "이", "가")처럼 부른다. static이라 따로 붙이거나 만들 필요가 없다.
/// </summary>
public static class CNameText
{
    #region 상수
    // 한글 음절 범위와 받침 수
    private const char HangulStart = '\uAC00';
    private const char HangulEnd = '\uD7A3';
    private const int HangulFinalCount = 28;
    #endregion

    /// <summary>
    /// 이름 뒤에 붙은 등급을 뺀다. "산탄총 SSR" → "산탄총". 등급이 붙어 있지 않으면 그대로
    /// </summary>
    public static string RemoveGrade(string displayName, Grade grade)
    {
        if (string.IsNullOrEmpty(displayName))
        {
            return string.Empty;
        }

        string suffix = " " + grade;
        return displayName.EndsWith(suffix, System.StringComparison.Ordinal)
            ? displayName.Substring(0, displayName.Length - suffix.Length)
            : displayName;
    }

    /// <summary>
    /// 마지막 글자에 받침이 있으면 withFinal, 없으면 withoutFinal (이/가, 과/와)
    /// </summary>
    public static string Josa(string word, string withFinal, string withoutFinal)
    {
        return HasFinalConsonant(word) ? withFinal : withoutFinal;
    }

    // 마지막 글자에 받침이 있으면 true. 한글이 아니거나 빈 글이면 false
    private static bool HasFinalConsonant(string word)
    {
        if (string.IsNullOrEmpty(word))
        {
            return false;
        }

        char last = word[word.Length - 1];

        if (last < HangulStart || last > HangulEnd)
        {
            return false;
        }

        return (last - HangulStart) % HangulFinalCount != 0;
    }
}
