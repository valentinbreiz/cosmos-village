using System;
using Transpose;
using Transpose.Core;

namespace Village;

/// <summary>An address in a text: `At` and `End` counted as `slice` counts. A plain { at, end, href }.</summary>
[ObjectLiteral]
public sealed class TextLink
{
    [Name("at")] public int At;
    [Name("end")] public int End;
    [Name("href")] public string Href = "";
}

/// <summary>A part of a line to show: words, or a link when `Href` is there. A plain { text } or { text, href }.</summary>
[ObjectLiteral]
public sealed class LinePiece
{
    [Name("text")] public string Text = "";
    [Name("href")] public string? Href;
}

/// <summary>
/// The addresses in what someone wrote (links.js), so that the page can make
/// links of them.
///
/// Only http and https, written in full: a line is whatever its writer typed,
/// and no other kind of address is ever made into something to click. One that
/// carries a name before its host reads as another place than the one it goes
/// to, and stays plain words.
///
/// The words are left as they are. Markdown is not read: of [this](address) the
/// address alone is a link. Nothing here touches the page.
/// </summary>
public static class Links
{
    /// <summary>The longest address written out in the log, in characters.</summary>
    public const int LabelLength = 60;

    /// <summary>[https://a.example](https://a.example): the first one ends at the "]".</summary>
    private static readonly es5.RegExp s_address = new es5.RegExp(@"(?<![\p{L}\p{N}])https?:\/\/(?:(?!\]\()[^\s<>""`])+", "giu");
    /// <summary>What ends a sentence or closes an emphasis, and not an address.</summary>
    private const string After = ".,;:!?'*~|…";
    private static readonly Rows<string> s_brackets = Rows.Of("(", ")", "[", "]", "{", "}");
    private static readonly Table<string, string> s_pairs = Pairs();

    private static Table<string, string> Pairs()
    {
        Table<string, string> pairs = new Table<string, string>();
        pairs.Set(")", "(");
        pairs.Set("]", "[");
        pairs.Set("}", "{");
        return pairs;
    }

    /// <summary>
    /// An address as it was written, without what follows it in the sentence. A
    /// message may be made of thousands of brackets: they are counted once.
    /// </summary>
    private static string Trimmed(string address)
    {
        Table<string, int> seen = new Table<string, int>();
        for (int i = 0; i < s_brackets.Count; i++)
        {
            seen.Set(s_brackets[i], Js.Split(address, s_brackets[i]).Count - 1);
        }

        int end = address.Length;
        for (; end > 0; end--)
        {
            string last = NetPage.LetterAt(address, end - 1);
            string? opens = s_pairs.Get(last);
            if (opens != null)
            {
                // A bracket is the address's own when it was opened in it
                int closed = seen.Get(last);
                if (closed <= seen.Get(opens))
                {
                    break;
                }

                seen.Set(last, closed - 1);
            }
            else if (!NetPage.Holds(After, last))
            {
                break;
            }
        }

        return NetPage.Slice(address, 0, end);
    }

    /// <summary>Where an address leads, in full, or null for one that is not to be clicked.</summary>
    public static string? Target(string address)
    {
        WebAddress url;
        try
        {
            url = new WebAddress(address);
        }
        catch
        {
            return null;
        }

        if (url.Protocol != "https:" && url.Protocol != "http:")
        {
            return null;
        }

        return url.Hostname == "" || url.Username != "" || url.Password != "" ? null : url.Href;
    }

    /// <summary>The addresses of a text, in order. JavaScript's `links`.</summary>
    public static Rows<TextLink> In(string text)
    {
        Rows<TextLink> list = new Rows<TextLink>();
        s_address.lastIndex = 0;
        for (Found? found = NetPage.Find(s_address, text); found != null; found = NetPage.Find(s_address, text))
        {
            string address = Trimmed(Js.As<string>(found.Group(0)));
            string? href = Target(address);
            int end = found.Index + address.Length;
            if (href != null)
            {
                list.Add(new TextLink { At = found.Index, End = end, Href = href });
            }

            // Another may start in what was left out of this one
            s_address.lastIndex = Math.Max(end, found.Index + 1);
        }

        return list;
    }

    /// <summary>
    /// A line in pieces to show, in order. `found` are the links of the whole of
    /// what was written, of which `text` may be the start only: an address cut
    /// with the line still leads where it was meant to.
    /// </summary>
    public static Rows<LinePiece> Pieces(string text, Rows<TextLink> found)
    {
        Rows<LinePiece> list = new Rows<LinePiece>();
        int from = 0;
        for (int i = 0; i < found.Count; i++)
        {
            TextLink link = found[i];
            // The last letter of a line that was cut is its "…"
            if (link.At >= text.Length - (link.End > text.Length ? 1 : 0))
            {
                break;
            }

            if (link.At > from)
            {
                list.Add(new LinePiece { Text = NetPage.Slice(text, from, link.At) });
            }

            from = Math.Min(link.End, text.Length);
            Rows<string> letters = Js.Letters(NetPage.Slice(text, link.At, from));
            string label = letters.Count <= LabelLength ? letters.Join("") : letters.Slice(0, LabelLength - 1).Join("") + "…";
            list.Add(new LinePiece { Text = label, Href = link.Href });
        }

        if (from < text.Length)
        {
            list.Add(new LinePiece { Text = NetPage.From(text, from) });
        }

        return list;
    }
}
