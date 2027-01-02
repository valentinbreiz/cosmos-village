using System;

namespace Village;

/// <summary>The hearts and the drumsticks that say how one is. Drawn for this village, a letter a pixel, as in drawings.py.</summary>
public static class BodyArt
{
    // How many pictures a row has, how wide each is, and how far one is from the next
    private const double Many = 5, Wide = 9, Step = 10;
    /// <summary>How large a row is, a pixel for one of the drawing.</summary>
    public const double Across = (Many * Step) - 1, High = 9;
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

    /// <summary>The same two, from there on that canvas.</summary>
    public static void DrawHearts(Canvas pen, double hearts, double left, double top) => DrawRow(pen, s_heart, Many, Body.RowOf(hearts, Body.Rules.Hearts), left, top);
    public static void DrawFood(Canvas pen, double food, double left, double top) => DrawRow(pen, s_food, Many, Body.RowOf(food, Body.Rules.Full), left, top);

    /// <summary>A heart alone, full.</summary>
    public static void DrawHeart(Canvas pen, double left, double top) => DrawRow(pen, s_heart, 1, 1, left, top);

    /// <summary>A row of five, of which so many are full.</summary>
    private static Surface RowOf(Rows<string> lines, double full)
    {
        Surface row = Surface.Make(Across, lines.Count);
        DrawRow(row.Pen(), lines, Many, full, 0, 0);
        return row;
    }

    private static void DrawRow(Canvas ctx, Rows<string> lines, double many, double full, double left, double top)
    {
        for (int n = 0; n < many; n++)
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
                    ctx.FillRect(left + (n * Step) + x, top + y, 1, 1);
                }
            }
        }
    }
}
