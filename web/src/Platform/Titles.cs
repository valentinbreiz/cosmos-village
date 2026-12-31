using Transpose;

namespace Village;

/// <summary>A title made into the letters of a sign.</summary>
internal static class Titles
{
    /// <summary>In capitals, without what is over them.</summary>
    [Template("String({title}).normalize(\"NFKD\").replace(/[\\u0300-\\u036f]/g, \"\").replace(/[\\u2018\\u2019]/g, \"'\").replace(/[\\u2013\\u2014|]/g, \"-\").toUpperCase()")]
    public static extern string Capitals(object title);
    /// <summary>One space for each run of them, none at its ends, and not too long.</summary>
    [Template("{text}.replace(/ +/g, \" \").replace(/^[ -]+|[ -]+$/g, \"\").slice(0, 120)")]
    public static extern string Tidy(string text);
}
