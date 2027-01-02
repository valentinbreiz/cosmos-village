using System;
using System.Collections.Generic;

namespace Village;

/// <summary>What is written over the village: a few words for a moment, and at the beginning what the buttons do.</summary>
internal sealed class Banner
{
    private const double SaidMs = 3500, FadeMs = 500, HintsMs = 9000;
    private const int LettersAtOnce = 2;
    private const string HintFont = "18px sans-serif";

    private readonly string _hints;
    private string[]? _hintRows;
    private string _said = "";
    private double _saidUntil, _hintsUntil;
    /// <summary>How many of its letters are there yet: a new one takes a 3DS a few milliseconds.</summary>
    private int _saidLetters;

    public Banner(string hints) { _hints = hints; }

    /// <summary>In how many frames all of its letters are there.</summary>
    public int FramesLeft => ((_said.Length - _saidLetters) / LettersAtOnce) + 2;

    public void Say(string text)
    {
        _said = text;
        _saidLetters = 0;
        _saidUntil = Stage.Now() + SaidMs;
    }

    public void ShowHints() => _hintsUntil = Stage.Now() + HintsMs;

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
            Write(pen, _said, _saidLetters, "600 " + Js.Text(Math.Round(30 * size)) + "px sans-serif", 64 * size, (_saidUntil - now) / FadeMs);
        }

        if (now < _hintsUntil)
        {
            _hintRows ??= HintRows(pen);
            for (int i = 0; i < _hintRows.Length; i++)
            {
                Write(pen, _hintRows[i], _hintRows[i].Length, HintFont, Stage.Box.Height - 34 - foot - ((_hintRows.Length - 1 - i) * 24), (_hintsUntil - now) / FadeMs);
            }
        }

        pen.Restore();
    }

    /// <summary>What the buttons do, on as many rows as the width of this screen asks for.</summary>
    private string[] HintRows(Canvas pen)
    {
        const string Between = "    ";
        const double Edge = 24;
        pen.Font = HintFont;
        List<string> rows = new List<string>();
        foreach (string hint in _hints.Split(Between))
        {
            string longer = rows.Count == 0 ? hint : rows[^1] + Between + hint;
            if (rows.Count == 0 || pen.MeasureText(longer).Width > Stage.Box.Width - (2 * Edge))
            {
                rows.Add(hint);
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
