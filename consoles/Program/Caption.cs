using System;

namespace Village;

/// <summary>Some words at the foot of the screen, over the village. They are put on lines when they change, not at each frame.</summary>
internal sealed class Caption
{
    private const string Ground = "rgba(45, 43, 60, 0.8)", WrongGround = "rgba(122, 26, 31, 0.9)";
    /// <summary>From the words to the end of what is behind them, and to the end of the screen.</summary>
    private const double Beside = 8, Over = 4, Away = 8;
    /// <summary>And to something that is under it.</summary>
    private const double Above = 2;
    /// <summary>What one line of it takes of the foot of the screen, with what is around it, in its own units.</summary>
    public const double Room = Skin.Line + (2 * Over) + Away + 4;

    /// <summary>How large it is written on this screen.</summary>
    public static double Scale => Math.Max(1, Math.Floor(Stage.Box.Height / 270));

    private string _words = "";
    private Rows<string> _lines = new Rows<string>();
    private double _wide;

    /// <summary>`foot`: what of the foot of the screen is for something else, in its own units. Wider than `between`, it goes `higher` by that.</summary>
    public void Draw(Canvas pen, string words, bool isWrong, double foot = 0, double between = double.PositiveInfinity, double higher = 0)
    {
        if (words == "")
        {
            return;
        }

        double scale = Scale, room = Stage.Box.Width / scale;
        pen.Save();
        pen.Scale(scale, scale);
        pen.Font = Skin.Font;
        pen.TextAlign = "left";
        pen.TextBaseline = "alphabetic";
        if (words != _words)
        {
            Lay(pen, words, room);
        }

        foot += _wide > between ? higher : 0;
        double high = (_lines.Count * Skin.Line) + (2 * Over), left = Math.Floor((room - _wide) / 2), top = Math.Floor(Stage.Box.Height / scale) - (foot == 0 ? Away : foot + Above) - high;
        pen.FillStyle = isWrong ? WrongGround : Ground;
        pen.FillRect(left, top, _wide, high);
        for (int i = 0; i < _lines.Count; i++)
        {
            Skin.Write(pen, _lines[i], left + Beside, top + Over + (i * Skin.Line), Skin.Light);
        }

        pen.Restore();
    }

    private void Lay(Canvas pen, string words, double room)
    {
        _words = words;
        _lines = Skin.Wrap(pen, words, room - (2 * (Beside + Away)));
        _wide = 0;
        foreach (string line in _lines.Span)
        {
            _wide = Math.Max(_wide, Math.Ceiling(pen.MeasureText(line).Width) + (2 * Beside));
        }
    }
}
