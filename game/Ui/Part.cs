using System;

namespace Village;

/// <summary>How a part is met now.</summary>
public sealed class Meet
{
    /// <summary>The pointer is on it; it is pressed.</summary>
    public bool Over, Down;
}

/// <summary>
/// Something on a panel: words, a button, a slot. A panel describes itself anew
/// each time something on it changed, and its parts are made again: what a part
/// is met with is kept by the panel, under its key.
/// </summary>
public abstract class Part
{
    public double X, Y, Width, Height;
    /// <summary>The same from one description to the next.</summary>
    public readonly string Key;
    /// <summary>What it says, for whoever hears it rather than sees it.</summary>
    public readonly string Words;
    /// <summary>What it does, or null for what is only looked at.</summary>
    public Action? Press;
    /// <summary>One comes to it with the stick or the keys.</summary>
    public Action? Reached;
    /// <summary>Where pressing it leads, once it is the one chosen: the key of another part.</summary>
    public string? Next;
    /// <summary>It does nothing now; it is the one chosen.</summary>
    public bool IsOff, IsOn;

    protected Part(string key, string words)
    {
        Key = key;
        Words = words;
    }

    /// <summary>Takes the size it has where there is that much room across.</summary>
    public abstract void Size(Canvas pen, double room, SheetSizes sizes);

    public abstract void Draw(Canvas pen, Skin skin, Meet meet);

    public bool Holds(double x, double y) => x >= X && x < X + Width && y >= Y && y < Y + Height;
}

/// <summary>Words, over as many lines as they take.</summary>
public sealed class TextPart : Part
{
    private readonly string _colour;
    private readonly int _least;
    private Rows<string> _lines = new Rows<string>();

    /// <summary>`least`: how many lines are kept for it in any case.</summary>
    public TextPart(string key, string words, string colour, int least = 1) : base(key, words)
    {
        _colour = colour;
        _least = least;
    }

    public override void Size(Canvas pen, double room, SheetSizes sizes)
    {
        _lines = new Rows<string>();
        Rows<string> words = Js.Split(Words, " ");
        string line = "";
        for (int i = 0; i < words.Count; i++)
        {
            string longer = line == "" ? words[i] : line + " " + words[i];
            if (line != "" && pen.MeasureText(longer).Width > room)
            {
                _lines.Add(line);
                line = words[i];
            }
            else
            {
                line = longer;
            }
        }

        if (line != "")
        {
            _lines.Add(line);
        }

        // The whole of a row: nothing stands beside it
        Width = room;
        Height = Math.Max(_least, _lines.Count) * Skin.Line;
    }

    public override void Draw(Canvas pen, Skin skin, Meet meet)
    {
        for (int i = 0; i < _lines.Count; i++)
        {
            Skin.Write(pen, _lines[i], X, Y + (i * Skin.Line), _colour);
        }
    }
}

/// <summary>A button of the pack: up at rest, half down under the pointer, down when pressed, and its words with it.</summary>
public sealed class ButtonPart : Part
{
    private readonly bool _isMain;
    private double _wide;

    /// <summary>`isMain`: what one most likely came for.</summary>
    public ButtonPart(string key, string words, Action press, bool isMain = false) : base(key, words)
    {
        Press = press;
        _isMain = isMain;
    }

    public override void Size(Canvas pen, double room, SheetSizes sizes)
    {
        _wide = pen.MeasureText(Words).Width;
        Width = Math.Ceiling(_wide) + (2 * (sizes.Side - 6));
        Height = sizes.Button;
    }

    public override void Draw(Canvas pen, Skin skin, Meet meet)
    {
        bool down = IsOn || (meet.Down && !IsOff), over = meet.Over && !IsOff && !down;
        if (IsOff)
        {
            pen.GlobalAlpha = 0.55;
        }

        skin.Frame(pen, (_isMain || IsOn ? "main" : "button") + (down ? "-down" : over ? "-over" : ""), X, Y, Width, Height);
        // Between the edges, of which the one under it is higher
        double top = Y + Math.Floor((Height - Skin.Line) / 2) - 3 + (down ? 4 : over ? 2 : 0);
        Skin.Write(pen, Words, X + Math.Round((Width - _wide) / 2), top, Skin.Ink);
        pen.GlobalAlpha = 1;
    }
}

/// <summary>A place for one thing: its picture, and how many there are of it. Or nothing, and what the place is for.</summary>
public sealed class SlotPart : Part
{
    /// <summary>A picture in it, in pixels: two for one of the artwork.</summary>
    public const double Picture = 32;
    private readonly double _many;
    private readonly Action<Canvas, double, double>? _draw;

    /// <summary>`draw`: (pen, left, top) draws what is in it, or null for an empty one, which shows `words`.</summary>
    public SlotPart(string key, string words, Action<Canvas, double, double>? draw = null, double many = 1) : base(key, words)
    {
        _draw = draw;
        _many = many;
    }

    public override void Size(Canvas pen, double room, SheetSizes sizes) => Width = Height = sizes.Slot;

    public override void Draw(Canvas pen, Skin skin, Meet meet)
    {
        skin.Frame(pen, Press != null && (IsOn || meet.Over || meet.Down) ? "card" : "slot", X, Y, Width, Height);
        if (_draw == null)
        {
            Skin.Write(pen, Words, X + Math.Round((Width - pen.MeasureText(Words).Width) / 2), Y + ((Height - Skin.Line) / 2), Skin.Dim);
            return;
        }

        if (IsOn)
        {
            pen.FillStyle = Skin.Chosen;
            pen.FillRect(X + 4, Y + 4, Width - 8, Height - 8);
        }

        double inside = (Width - Picture) / 2;
        _draw(pen, X + inside, Y + inside);
        if (_many <= 1)
        {
            return;
        }

        // How many, on the corner of the picture
        string many = Js.Text(_many);
        double wide = Math.Ceiling(pen.MeasureText(many).Width) + 4;
        pen.FillStyle = Skin.Ink;
        pen.FillRect(X + Width - 2 - wide, Y + Height - 16, wide, 14);
        Skin.Write(pen, many, X + Width - wide, Y + Height - 17, Skin.Light);
    }
}
