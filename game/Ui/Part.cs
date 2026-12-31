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
    /// <summary>It moves with what is looked at a part at a time (Sheet.Roll).</summary>
    internal bool Rolls;
    /// <summary>Whether it stays under what rolls.</summary>
    internal bool IsFoot;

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
        _lines = Skin.Wrap(pen, Words, room);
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

/// <summary>Words that are others as one goes about the panel, on lines that are kept for them.</summary>
public sealed class NowPart : Part
{
    private readonly Func<string> _now;
    private readonly int _most;

    public NowPart(string key, Func<string> now, int most) : base(key, "")
    {
        _now = now;
        _most = most;
    }

    public override void Size(Canvas pen, double room, SheetSizes sizes)
    {
        Width = room;
        Height = _most * Skin.Line;
    }

    public override void Draw(Canvas pen, Skin skin, Meet meet)
    {
        Rows<string> lines = Skin.Wrap(pen, _now(), Width, _most);
        for (int i = 0; i < lines.Count; i++)
        {
            Skin.Write(pen, lines[i], X, Y + (i * Skin.Line), Skin.Ink);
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

/// <summary>What one chose among others, in a hollow frame with an arrow. Pressing it shows them.</summary>
public sealed class ChoicePart : Part
{
    private const double Arrow = 32, Inside = 10;

    public ChoicePart(string key, string words, Action press) : base(key, words) { Press = press; }

    public override void Size(Canvas pen, double room, SheetSizes sizes)
    {
        Width = room;
        Height = sizes.Button;
    }

    public override void Draw(Canvas pen, Skin skin, Meet meet)
    {
        skin.Frame(pen, "field", X, Y, Width, Height);
        Rows<string> line = Skin.Wrap(pen, Words, Width - Arrow - Inside, 1);
        if (line.Count > 0)
        {
            Skin.Write(pen, line[0], X + Inside, Y + Math.Floor((Height - Skin.Line) / 2), Skin.Ink);
        }

        skin.Frame(pen, "arrow", X + Width - Arrow, Y + Math.Floor((Height - Arrow) / 2), Arrow, Arrow);
    }
}

/// <summary>
/// What one writes in. The frame is drawn here: whoever shows the panel puts in it something to write with (IPanelStage). With
/// a stick there is nothing over it: what is written is drawn too, and pressing it (Press) has the player write (IWriting).
/// </summary>
public sealed class FieldPart : Part
{
    private const double Inside = 10;
    /// <summary>What is written in it.</summary>
    public readonly string Value;
    /// <summary>What it says while nothing is.</summary>
    public readonly string Hint;
    /// <summary>Told of what is written, at each letter.</summary>
    public readonly Action<string> Typed;

    public FieldPart(string key, string words, string value, string hint, Action<string> typed) : base(key, words)
    {
        Value = value;
        Hint = hint;
        Typed = typed;
    }

    public override void Size(Canvas pen, double room, SheetSizes sizes)
    {
        Width = room;
        Height = sizes.Button;
    }

    public override void Draw(Canvas pen, Skin skin, Meet meet)
    {
        skin.Frame(pen, "field", X, Y, Width, Height);
        Rows<string> line = Press == null ? new Rows<string>() : Skin.Wrap(pen, Value != "" ? Value : Hint, Width - (2 * Inside), 1);
        if (line.Count > 0)
        {
            Skin.Write(pen, line[0], X + Inside, Y + Math.Floor((Height - Skin.Line) / 2), Value != "" ? Skin.Ink : Skin.Dim);
        }
    }
}

/// <summary>
/// Something to choose by its picture, with its name under it. Where all is small
/// (SheetSizes.Tight) the picture alone: the panel says elsewhere what it is.
/// </summary>
public abstract class CardPart : Part
{
    /// <summary>The largest the picture is, for one that is not large by itself.</summary>
    public const double Picture = 56;
    private const double Edge = 6, LeastHigh = 104, NameLine = 14, NameHigh = 2 * NameLine;
    private bool _isNamed;
    private double _box;

    protected CardPart(string key, string name) : base(key, name) { }

    /// <summary>Its picture is larger than those of the others: not made smaller where there is room.</summary>
    public virtual bool IsLarge => false;

    /// <summary>How large the picture is, in a square of that size.</summary>
    protected abstract Spot PictureSize(double box);

    /// <summary>Draws the picture from there, as large as PictureSize said.</summary>
    protected abstract void DrawPicture(Canvas pen, double x, double y, double box);

    public override void Size(Canvas pen, double room, SheetSizes sizes)
    {
        _isNamed = sizes.HasNames;
        _box = !IsLarge ? Math.Min(Picture, room - 2) : _isNamed ? double.PositiveInfinity : room - 2;
        Width = room;
        Height = _isNamed ? Math.Max(LeastHigh, PictureSize(_box).Y + NameHigh + (3 * Edge)) : room;
    }

    public override void Draw(Canvas pen, Skin skin, Meet meet)
    {
        skin.Frame(pen, IsOn || meet.Over || meet.Down ? "card" : "slot", X, Y, Width, Height);
        if (IsOn)
        {
            pen.FillStyle = Skin.Chosen;
            pen.FillRect(X + 4, Y + 4, Width - 8, Height - 8);
        }

        // In the middle of what the name leaves
        Spot size = PictureSize(_box);
        double name = Y + Height - Edge - NameHigh, room = _isNamed ? name - Y - Edge : Height, top = _isNamed ? Y + Edge : Y;
        DrawPicture(pen, X + Math.Floor((Width - size.X) / 2), top + Math.Floor((room - size.Y) / 2), _box);
        if (!_isNamed)
        {
            return;
        }

        Rows<string> lines = Skin.Wrap(pen, Words, Width - (2 * Edge), 2);
        for (int i = 0; i < lines.Count; i++)
        {
            Skin.Write(pen, lines[i], X + Math.Floor((Width - pen.MeasureText(lines[i]).Width) / 2), name + (i * NameLine) - 1, Skin.Ink);
        }
    }
}
