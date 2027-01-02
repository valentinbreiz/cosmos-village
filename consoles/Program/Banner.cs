using System;
using System.Collections.Generic;

namespace Village;

/// <summary>What is written over the village: a few words for a moment, and at the beginning what the buttons do.</summary>
internal sealed class Banner
{
    /// <summary>How long a few words stay, and each letter of what is longer.</summary>
    private const double SaidMs = 3500, LetterMs = 50;
    private const double FadeMs = 500, HintsMs = 9000;
    private const int LettersAtOnce = 2;
    private const string HintFont = "18px sans-serif";

    private string[]? _hintRows, _saidRows;
    private string _said = "", _hints = "";
    private double _saidUntil, _hintsUntil;
    /// <summary>How many of its letters are there yet: a new one takes a 3DS a few milliseconds.</summary>
    private int _saidLetters;

    /// <summary>In how many frames all of its letters are there.</summary>
    public int FramesLeft => ((_said.Length - _saidLetters) / LettersAtOnce) + 2;

    public void Say(string text)
    {
        _said = text;
        _saidRows = null;
        _saidLetters = 0;
        _saidUntil = Stage.Now() + Math.Max(SaidMs, text.Length * LetterMs);
    }

    /// <summary>What the buttons do, for a while.</summary>
    public void ShowHints(string hints)
    {
        _hints = hints;
        _hintRows = null;
        _hintsUntil = Stage.Now() + HintsMs;
    }

    /// <summary>`foot`: what of the foot of the screen is for something else, in units of the canvas.</summary>
    public void Draw(Canvas pen, double now, double foot)
    {
        if (now >= _saidUntil && now >= _hintsUntil)
        {
            return;
        }

        // Of the size they have on a Vita, or as small as can be read
        double size = Math.Clamp(Stage.Box.Height / 544, 0.6, 1);
        pen.Save();
        pen.TextAlign = "center";
        pen.TextBaseline = "middle";
        pen.LineJoin = "round";
        if (now < _saidUntil)
        {
            _saidLetters = Math.Min(_said.Length, _saidLetters + LettersAtOnce);
            string font = "600 " + Js.Text(Math.Round(30 * size)) + "px sans-serif";
            _saidRows ??= RowsOf(pen, font, _said, " ");
            int before = 0;
            for (int i = 0; i < _saidRows.Length && before < _saidLetters; i++)
            {
                string row = _saidRows[i];
                Write(pen, row, Math.Min(row.Length, _saidLetters - before), font, (64 + (i * 38)) * size, (_saidUntil - now) / FadeMs);
                before += row.Length + 1;
            }
        }

        if (now < _hintsUntil)
        {
            _hintRows ??= RowsOf(pen, HintFont, _hints, "    ");
            for (int i = 0; i < _hintRows.Length; i++)
            {
                Write(pen, _hintRows[i], _hintRows[i].Length, HintFont, Stage.Box.Height - 34 - foot - ((_hintRows.Length - 1 - i) * 24), (_hintsUntil - now) / FadeMs);
            }
        }

        pen.Restore();
    }

    /// <summary>Those words on as many rows as the width of this screen asks for. `between`: what is between two that may be on two rows.</summary>
    private static string[] RowsOf(Canvas pen, string font, string words, string between)
    {
        const double Edge = 24;
        pen.Font = font;
        List<string> rows = new List<string>();
        foreach (string word in words.Split(between))
        {
            string longer = rows.Count == 0 ? word : rows[^1] + between + word;
            if (rows.Count == 0 || pen.MeasureText(longer).Width > Stage.Box.Width - (2 * Edge))
            {
                rows.Add(word);
            }
            else
            {
                rows[^1] = longer;
            }
        }

        return rows.ToArray();
    }

    /// <summary>The first letters of a text, where they are once all are there.</summary>
    private static void Write(Canvas pen, string text, int letters, string font, double y, double alpha)
    {
        pen.GlobalAlpha = Math.Min(1, alpha);
        pen.Font = font;
        pen.LineWidth = 5;
        pen.StrokeStyle = "rgba(20, 22, 34, 0.85)";
        double x = Stage.Box.Width / 2;
        if (letters < text.Length)
        {
            x -= pen.MeasureText(text).Width / 2;
            pen.TextAlign = "left";
            text = text.Substring(0, letters);
        }

        pen.StrokeText(text, x, y);
        pen.FillStyle = "#ffffff";
        pen.FillText(text, x, y);
        pen.TextAlign = "center";
    }
}
