using System.Text;

namespace Village;

// Each small class of web/src/Platform/Own/Net.*.cs, in C#: under the same names, with the same results.

public static partial class Account
{
    private static class Own
    {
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
                if (NetPage.IsSpace(letter))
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
                if (port.Length is < 1 or > 5 || !int.TryParse(port, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out _))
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
                if (NetPage.IsSpace(letter))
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
}

public sealed partial class LivePlace
{
    public static LivePlace Of(string? map, double x, double y, double f) => new LivePlace { Map = map, X = x, Y = y, F = f };
}

internal sealed partial class LiveStep
{
    public static LiveStep Of(double x, double y, double f) => new LiveStep { X = x, Y = y, F = f };
}

public sealed partial class LivePerson
{
    public static LivePerson Of(string userId, string name, string avatarUrl, double x, double y, double facing, Rows<object>? seat, Outfit worn, double small, bool ghost) =>
        new LivePerson { UserId = userId, Name = name, AvatarUrl = avatarUrl, X = x, Y = y, Facing = facing, Seat = seat, Worn = worn, Small = small, Ghost = ghost };
}

internal sealed partial class LiveSent
{
    /// <summary>A step.</summary>
    public static object Move(double x, double y, double f) => new LiveSent { T = "move", X = x, Y = y, F = f };

    /// <summary>That kind of question, about whatever `more` has.</summary>
    public static object About(string t, object? more)
    {
        PlainObject about = new PlainObject();
        about["t"] = t;
        return Plains.Both(about, more);
    }

    /// <summary>And its number, which its answer carries.</summary>
    public static object Numbered(object asked, int n)
    {
        PlainObject numbered = Plains.Both(asked, null);
        numbered["n"] = (double)n;
        return numbered;
    }
}

internal sealed partial class ToldDeed
{
    public static ToldDeed Throw(string id, string? key, Rows<double>? to) => new ToldDeed { Id = id, Do = "throw", Key = key, To = Rows.Of(to!) };
    public static ToldDeed Read(string id) => new ToldDeed { Id = id, Do = "read", Key = "book" };
}
