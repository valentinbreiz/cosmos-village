using System.Globalization;
using System.Text;

namespace Village;

// What web/src/Platform/Net/AccountRules.cs says with regular expressions: with the same results.

/// <summary>The rules of a name, a token and an address.</summary>
internal static class AccountRules
{
    /// <summary>What begins as an address of the web in a text, from there on, or null. [https://a.example](https://a.example): the first one ends at the "]".</summary>
    public static AddressSpan? NextAddress(string text, int from)
    {
        const string Mark = "://";
        for (int mark = text.IndexOf(Mark, System.Math.Min(from, text.Length), System.StringComparison.Ordinal); mark >= 0; mark = text.IndexOf(Mark, mark + 1, System.StringComparison.Ordinal))
        {
            int at = Ends(text, mark, "https") ? mark - 5 : Ends(text, mark, "http") ? mark - 4 : -1, end = mark + Mark.Length;
            if (at < from || FollowsWord(text, at))
            {
                continue;
            }

            while (end < text.Length && !Js.IsSpace(text[end]) && text[end] is not ('<' or '>' or '"' or '`') && !(text[end] == ']' && end + 1 < text.Length && text[end + 1] == '('))
            {
                end++;
            }

            if (end > mark + Mark.Length)
            {
                return new AddressSpan(at, end);
            }
        }

        return null;
    }

    private static bool Ends(string text, int end, string word) => end >= word.Length && string.Compare(text, end - word.Length, word, 0, word.Length, System.StringComparison.OrdinalIgnoreCase) == 0;

    /// <summary>Whether what is before that place is a letter or a number of any writing.</summary>
    private static bool FollowsWord(string text, int at)
    {
        if (at == 0)
        {
            return false;
        }

        int before = at > 1 && char.IsLowSurrogate(text[at - 1]) && char.IsHighSurrogate(text[at - 2]) ? at - 2 : at - 1;
        return char.GetUnicodeCategory(text, before) is <= UnicodeCategory.OtherLetter or UnicodeCategory.DecimalDigitNumber or UnicodeCategory.LetterNumber or UnicodeCategory.OtherNumber;
    }

    /// <summary>@name:server.</summary>
    public static bool IsUserId(string text)
    {
        int colon = text.IndexOf(':');
        return colon > 1 && text[0] == '@' && colon < text.Length - 1 && !HasSpace(text);
    }

    private static bool HasSpace(string text)
    {
        foreach (char letter in text)
        {
            if (Js.IsSpace(letter))
            {
                return true;
            }
        }

        return false;
    }

    public static bool IsToken(string text)
    {
        foreach (char letter in text)
        {
            if (letter is < '!' or > '~')
            {
                return false;
            }
        }

        return text != "";
    }

    /// <summary>Whether all of it is letters, digits and those: and that there is any.</summary>
    private static bool IsOf(string text, string others)
    {
        foreach (char letter in text)
        {
            if (!char.IsAsciiLetterOrDigit(letter) && !others.Contains(letter))
            {
                return false;
            }
        }

        return text != "";
    }

    public static bool IsOpenId(string text) => text.Length <= 512 && IsOf(text, "._~+/=-");

    public static string WithoutLastSlashes(string path) => path.TrimEnd('/');

    /// <summary>The server and the id of an mxc://server/id, or null.</summary>
    public static Rows<string>? PartsOf(string mxc)
    {
        const string Start = "mxc://";
        int slash = mxc.StartsWith(Start, System.StringComparison.Ordinal) ? mxc.IndexOf('/', Start.Length) : -1;
        if (slash < 0)
        {
            return null;
        }

        string server = mxc.Substring(Start.Length, slash - Start.Length), id = mxc.Substring(slash + 1), name = server;
        int colon = server.LastIndexOf(':');
        if (colon > server.LastIndexOf(']'))
        {
            string port = server.Substring(colon + 1);
            name = server.Substring(0, colon);
            if (port.Length is < 1 or > 5 || !int.TryParse(port, NumberStyles.None, CultureInfo.InvariantCulture, out _))
            {
                return null;
            }
        }

        bool isNumbers = name.Length > 2 && name[0] == '[' && name[^1] == ']';
        return IsOf(id, "_-") && (isNumbers ? IsHex(name.Substring(1, name.Length - 2)) : IsOf(name, ".-")) ? Rows.Of(server, id) : null;
    }

    private static bool IsHex(string text)
    {
        foreach (char letter in text)
        {
            if (!char.IsAsciiHexDigit(letter) && letter is not (':' or '.'))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>The name and the server of `ada` or `@ada:server`: the second is null for the first. Null for neither.</summary>
    public static Rows<string?>? Named(string typed)
    {
        string text = typed.StartsWith('@') ? typed.Substring(1) : typed;
        int colon = text.IndexOf(':');
        string name = colon < 0 ? text : text.Substring(0, colon);
        string? server = colon < 0 ? null : text.Substring(colon + 1);
        return name == "" || name.Contains('@') || server == "" || HasSpace(text) ? null : Rows.Of(name, server);
    }

    /// <summary>One space for each run of any, and nothing that is not seen.</summary>
    public static string Plain(string text)
    {
        StringBuilder made = new StringBuilder();
        foreach (char letter in text)
        {
            if (Js.IsSpace(letter))
            {
                if (made.Length == 0 || made[^1] != ' ')
                {
                    made.Append(' ');
                }
            }
            else if (letter is not (< ' ' or (>= '\u007f' and <= '\u009f') or '\u200b' or '\u200e' or '\u200f' or (>= '\u2028' and <= '\u202e') or (>= '\u2060' and <= '\u2069')))
            {
                made.Append(letter);
            }
        }

        return made.ToString();
    }
}
