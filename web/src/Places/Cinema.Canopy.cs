using System;
using Transpose;

namespace Village;

/// <summary>The canopy outside: what plays, in letters of five by seven.</summary>
public static partial class Cinema
{
    private const double BoardX = 40, BoardY = 121, BoardWidth = 112, BoardHeight = 12, ScrollMs = 90;
    private const int Gap = 40;

    /// <summary>What the canopy says, or nothing, and whether it is a live one.</summary>
    private static string s_words = "";
    private static bool s_live;

    private static readonly Table<string, string> s_letters = LettersThere();

    /// <summary>Each the rows of a letter, one after the other.</summary>
    private static Table<string, string> LettersThere()
    {
        Table<string, string> letters = new Table<string, string>();
        letters.Set("A", "01110100011000111111100011000110001");
        letters.Set("B", "11110100011000111110100011000111110");
        letters.Set("C", "01111100001000010000100001000001111");
        letters.Set("D", "11110100011000110001100011000111110");
        letters.Set("E", "11111100001000011110100001000011111");
        letters.Set("F", "11111100001000011110100001000010000");
        letters.Set("G", "01111100001000010111100011000101111");
        letters.Set("H", "10001100011000111111100011000110001");
        letters.Set("I", "11111001000010000100001000010011111");
        letters.Set("J", "00111000100001000010000101001001100");
        letters.Set("K", "10001100101010011000101001001010001");
        letters.Set("L", "10000100001000010000100001000011111");
        letters.Set("M", "10001110111010110101100011000110001");
        letters.Set("N", "10001110011010110011100011000110001");
        letters.Set("O", "01110100011000110001100011000101110");
        letters.Set("P", "11110100011000111110100001000010000");
        letters.Set("Q", "01110100011000110001101011001001101");
        letters.Set("R", "11110100011000111110101001001010001");
        letters.Set("S", "01111100001000001110000010000111110");
        letters.Set("T", "11111001000010000100001000010000100");
        letters.Set("U", "10001100011000110001100011000101110");
        letters.Set("V", "10001100011000110001100010101000100");
        letters.Set("W", "10001100011000110101101011101110001");
        letters.Set("X", "10001100010101000100010101000110001");
        letters.Set("Y", "10001100010101000100001000010000100");
        letters.Set("Z", "11111000010001000100010001000011111");
        letters.Set("0", "01110100011001110101110011000101110");
        letters.Set("1", "00100011000010000100001000010001110");
        letters.Set("2", "01110100010000100110010001000011111");
        letters.Set("3", "11110000010000101110000010000111110");
        letters.Set("4", "10010100101001011111000100001000010");
        letters.Set("5", "11111100001111000001000010000111110");
        letters.Set("6", "01110100001000011110100011000101110");
        letters.Set("7", "11111000010001000100010000100001000");
        letters.Set("8", "01110100011000101110100011000101110");
        letters.Set("9", "01110100011000101111000010000101110");
        letters.Set(":", "00000001000000000000001000000000000");
        letters.Set("-", "00000000000000011111000000000000000");
        letters.Set("'", "00100001000000000000000000000000000");
        letters.Set(".", "00000000000000000000000000000000100");
        letters.Set(",", "00000000000000000000000000010001000");
        letters.Set("!", "00100001000010000100001000000000100");
        letters.Set("?", "01110100010000100110001000000000100");
        letters.Set("&", "01100100101010001000101011001001101");
        letters.Set("+", "00000001000010011111001000010000000");
        letters.Set("/", "00001000010001000100010001000010000");
        letters.Set("(", "00010001000100001000010000010000010");
        letters.Set(")", "01000001000001000010000100010001000");
        return letters;
    }

    /// <summary>What the canopy says: a title, and whether it is a live one. Null when nothing plays.</summary>
    public static void Announce(object? title, bool isLive)
    {
        string said = title == null ? "" : Letters(title);
        s_words = title != null && said == "" ? "NOW SHOWING" : said;
        s_live = title != null && isLive;
    }

    [Template("String({title}).normalize(\"NFKD\").replace(/[\\u0300-\\u036f]/g, \"\").replace(/[\\u2018\\u2019]/g, \"'\").replace(/[\\u2013\\u2014|]/g, \"-\").toUpperCase()")]
    private static extern string Capitals(object title);

    [Template("{text}.replace(/ +/g, \" \").replace(/^[ -]+|[ -]+$/g, \"\").slice(0, 120)")]
    private static extern string Tidy(string text);

    /// <summary>A title in the letters the canopy has. What it has no letter for is a space.</summary>
    public static string Letters(object title)
    {
        return Tidy(Js.Letters(Capitals(title)).Map(letter => s_letters.Has(letter) ? letter : " ").Join(""));
    }

    /// <summary>Once the engine drew a building: what plays, on the canopy of the cinema, whose picture is at x and y.</summary>
    public static void DrawCanopy(Canvas ctx, string key, double x, double y, double px, double now)
    {
        if (key != Front)
        {
            return;
        }

        string text = s_words != "" ? (s_live ? "LIVE " + s_words : s_words) : "COME IN";
        double wide = (text.Length * 6) - 1;
        bool moves = wide > BoardWidth - 4;
        Sheet board = SheetOf("canopy", BoardWidth, BoardHeight, null);
        double left = moves ? (s_still ? 4 : 4 - (Math.Floor(now / ScrollMs) % (wide + Gap))) : Js.Round((BoardWidth - wide) / 2);
        string said = text + Js.Text(left);
        if (board.Said != said)
        {
            board.Said = said;
            Canvas paint = board.Ctx;
            paint.ClearRect(0, 0, BoardWidth, BoardHeight);
            Write(paint, text, left);
            if (moves)
            {
                Write(paint, text, left + wide + Gap);
            }
        }

        double unit = px / Grid;
        ctx.Save();
        ctx.ImageSmoothingEnabled = false;
        ctx.DrawTo(board.Canvas, x + (BoardX * unit), y + (BoardY * unit), BoardWidth * unit, BoardHeight * unit);
        ctx.Restore();
    }

    private static void Write(Canvas paint, string text, double start)
    {
        Rows<string> letters = Js.Letters(text);
        for (int n = 0; n < letters.Count; n++)
        {
            double from = start + (n * 6);
            if (from < -5 || from > BoardWidth)
            {
                continue;
            }

            paint.FillStyle = s_live && n < 4 ? "#c23b44" : "#3a3a50";
            Rows<string> dots = Js.Letters(s_letters.Get(letters[n]) ?? "");
            for (int i = 0; i < dots.Count; i++)
            {
                if (dots[i] == "1")
                {
                    paint.FillRect(from + (i % 5), 3 + Math.Floor(i / 5.0), 1, 1);
                }
            }
        }
    }
}
