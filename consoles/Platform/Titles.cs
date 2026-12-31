using System.Text;

namespace Village;

/// <summary>A title made into the letters of a sign.</summary>
internal static class Titles
{
    /// <summary>The title of a film as the letters of the canopy have it: capitals, without what is over them.</summary>
    public static string Capitals(object title)
    {
        StringBuilder text = new StringBuilder();
        foreach (char accented in Js.TextOf(title))
        {
            char letter = Bare.Letter(accented);
            if (letter is >= '\u0300' and <= '\u036f')
            {
                continue;
            }

            text.Append(letter is '\u2018' or '\u2019' ? '\'' : letter is '\u2013' or '\u2014' or '|' ? '-' : letter);
        }

        return text.ToString().ToUpperInvariant();
    }

    public static string Tidy(string text)
    {
        StringBuilder tidy = new StringBuilder();
        foreach (char letter in text)
        {
            if (letter != ' ' || tidy.Length == 0 || tidy[tidy.Length - 1] != ' ')
            {
                tidy.Append(letter);
            }
        }

        string all = tidy.ToString().Trim(' ', '-');
        return all.Length > 120 ? all.Substring(0, 120) : all;
    }
}
