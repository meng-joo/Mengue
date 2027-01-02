/// <summary>
/// 한국어 조사 고르기. 앞 낱말의 마지막 글자에 받침이 있는지에 따라 "을/를", "이/가", "은/는"을 고른다.
/// 예) Josa.Attach("흐헹헹", "을", "를") → "흐헹헹을",  Josa.Attach("뽀스", "을", "를") → "뽀스를"
/// </summary>
public static class Josa
{
    /// <param name="withFinal">받침이 있을 때 붙는 조사 (을, 이, 은)</param>
    /// <param name="withoutFinal">받침이 없을 때 붙는 조사 (를, 가, 는)</param>
    public static string Attach(string word, string withFinal, string withoutFinal)
    {
        if (string.IsNullOrEmpty(word)) return word;
        return word + (HasFinalConsonant(word[word.Length - 1]) ? withFinal : withoutFinal);
    }

    private static bool HasFinalConsonant(char last)
    {
        // 숫자는 읽는 소리대로: 영 일 삼 육 칠 팔은 받침이 있다 (+1을, +2를)
        if (last >= '0' && last <= '9') return "013678".IndexOf(last) >= 0;

        // 한글 음절(가~힣)은 (글자 - '가') % 28 이 0이면 받침이 없다
        if (last < '가' || last > '힣') return false;
        return (last - '가') % 28 != 0;
    }
}
