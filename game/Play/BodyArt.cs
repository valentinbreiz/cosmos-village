using System;

namespace Village;

/// <summary>The hearts and the drumsticks that say how one is. Drawn for this village, a letter a pixel, as in drawings.py.</summary>
public static class BodyArt
{
    // How many pictures a row has, how wide each is, and how far one is from the next
    private const double Many = 5, Wide = 9, Step = 10;
    // What one no longer has, inside its outline
    private const string Outline = "k", None = ".", Empty = "#6b6478";

    private static readonly Phrases s_inks = new Phrases(Rows.Of(
        "k", "#3a3a50", "r", "#e2453c", "h", "#ff9a80", "d", "#a82c3c", "b", "#c9763d", "l", "#efb070", "m", "#8f4a2c", "w", "#ffffff"));

    private static readonly Rows<string> s_heart = Rows.Of(
        ".kkk.kkk.",
        "krrrkrrrk",
        "krhrrrrrk",
        "krrrrrrdk",
        ".krrrrdk.",
        "..krrdk..",
        "...kdk...",
        "....k....",
        ".........");
    private static readonly Rows<string> s_food = Rows.Of(
        "...kkkkk.",
        "..kbbbbbk",
        ".kblbbbbk",
        ".kbbbbbmk",
        ".kbbbbmmk",
        "..kbbmmk.",
        ".kwkkkk..",
        "kwwk.....",
        ".kk......");

    /// <summary>The row of the hearts, then that of the food.</summary>
    public static Rows<Surface> RowsOf(double food, double hearts)
    {
        BodyBook rules = Body.Rules;
        return Rows.Of(RowOf(s_heart, Body.RowOf(hearts, rules.Hearts)), RowOf(s_food, Body.RowOf(food, rules.Full)));
    }

    /// <summary>A row of five, of which so many are full.</summary>
    private static Surface RowOf(Rows<string> lines, double full)
    {
        Surface row = Surface.Make((Many * Step) - 1, lines.Count);
        Canvas ctx = row.Pen();
        for (int n = 0; n < Many; n++)
        {
            for (int y = 0; y < lines.Count; y++)
            {
                Rows<string> letters = Js.Letters(lines[y]);
                for (int x = 0; x < letters.Count; x++)
                {
                    string ink = letters[x];
                    if (ink == None)
                    {
                        continue;
                    }

                    ctx.FillStyle = ink == Outline || x < (full - n) * Wide ? s_inks.Of(ink) : Empty;
                    ctx.FillRect((n * Step) + x, y, 1, 1);
                }
            }
        }

        return row;
    }
}
