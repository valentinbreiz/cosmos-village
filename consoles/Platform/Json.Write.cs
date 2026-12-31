using System.Globalization;
using System.Text;

namespace Village;

public static partial class Json
{
    /// <summary>JSON.stringify. A field of a type that is null is left out: it is what JavaScript calls undefined.</summary>
    public static string Text(object? item)
    {
        StringBuilder made = new StringBuilder();
        Write(made, item);
        return made.ToString();
    }

    private static void Write(StringBuilder to, object? item)
    {
        switch (item)
        {
            case null: to.Append("null"); return;
            case string text: Quote(to, text); return;
            case bool yes: to.Append(yes ? "true" : "false"); return;
            case double number: to.Append(double.IsFinite(number) ? Js.Text(number) : "null"); return;
            case int number: to.Append(Js.Text(number)); return;
            case IRows rows:
                to.Append('[');
                for (int i = 0; i < rows.Count; i++)
                {
                    if (i > 0)
                    {
                        to.Append(',');
                    }

                    Write(to, rows.ItemAt(i));
                }

                to.Append(']');
                return;
        }

        PlainObject plain = Plains.Opened(item);
        Rows<string> keys = Js.Keys(plain);
        to.Append('{');
        for (int i = 0; i < keys.Count; i++)
        {
            if (i > 0)
            {
                to.Append(',');
            }

            Quote(to, keys[i]);
            to.Append(':');
            Write(to, plain[keys[i]]);
        }

        to.Append('}');
    }

    private static void Quote(StringBuilder to, string text)
    {
        to.Append('"');
        for (int i = 0; i < text.Length; i++)
        {
            char letter = text[i];
            bool isPair = char.IsHighSurrogate(letter) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]);
            if (isPair)
            {
                to.Append(letter).Append(text[++i]);
                continue;
            }

            switch (letter)
            {
                case '"': to.Append("\\\""); break;
                case '\\': to.Append("\\\\"); break;
                case '\n': to.Append("\\n"); break;
                case '\r': to.Append("\\r"); break;
                case '\t': to.Append("\\t"); break;
                case '\b': to.Append("\\b"); break;
                case '\f': to.Append("\\f"); break;
                default:
                    // Half a letter alone is spelled out: it has no bytes of its own
                    if (letter < ' ' || char.IsSurrogate(letter))
                    {
                        to.Append("\\u").Append(((int)letter).ToString("x4", CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        to.Append(letter);
                    }

                    break;
            }
        }

        to.Append('"');
    }
}
