using System;

namespace Village;

/// <summary>Where a version of the game shows the panels the game draws itself.</summary>
public interface IPanelStage
{
    /// <summary>It is open. Asked again when something on it changed: to be fitted and drawn anew.</summary>
    void Show(Panel panel);
    void Hide(Panel panel);
}

/// <summary>What is said of a part, for a test to read.</summary>
[Transpose.ObjectLiteral]
public sealed class PartState
{
    [Transpose.Name("key")] public string Key = "";
    [Transpose.Name("words")] public string Words = "";
    [Transpose.Name("on")] public bool On;
    [Transpose.Name("off")] public bool Off;
    [Transpose.Name("press")] public bool Press;
}

/// <summary>
/// A panel over the village, the same in a browser and on a console. Whoever
/// makes one says what is on it (Describe), and what closes it. Here it is laid
/// out for the room there is, drawn, and met: with a mouse or a finger (Hover,
/// Down, Up), or with a stick or keys (Move, Yes), when the part one is on has a
/// line around it.
///
/// Who shows it (IPanelStage) says how much room there is, gives a canvas to draw
/// on, and tells it what is pressed. All is in the units of that canvas, from the
/// corner of the panel.
/// </summary>
public abstract class Panel
{
    /// <summary>How wide it is in one column, where it does not take the whole width, and at most in two.</summary>
    private const double Narrow = 292, Wide = 500, LeastAside = 150;
    /// <summary>How far a finger goes before it moves what is seen, rather than presses.</summary>
    private const double Slack = 8;

    private readonly IPanelStage _stage;
    private readonly Skin _skin;
    private Sheet _sheet = new Sheet();
    private Rows<Part> _parts = new Rows<Part>();
    /// <summary>The keys of the parts the pointer is on, that is held down, and one is on with the stick.</summary>
    private string? _over, _down, _on;
    /// <summary>One came there with the stick or the keys: it is shown.</summary>
    private bool _byKeys;
    /// <summary>Where the part one is on was, for when it is no longer there. Or the one that led to it (Part.Next).</summary>
    private double _onX, _onY;
    private Spot? _from;
    private double _downY, _downScroll, _scroll, _high;
    private SheetSizes _sizes = SheetSizes.Roomy;
    private bool _drags, _isOpen;

    /// <summary>`name`: what the page calls it.</summary>
    protected Panel(string name, IPanelStage stage, Skin skin)
    {
        Name = name;
        _stage = stage;
        _skin = skin;
    }

    public string Name { get; }
    public double Width { get; private set; }
    public double Height { get; private set; }

    /// <summary>Says what is on it now.</summary>
    protected abstract void Describe(Sheet sheet);

    /// <summary>The player closes it.</summary>
    public abstract void Close();

    /// <summary>It is open, or something of what it is about changed.</summary>
    protected void Show()
    {
        _isOpen = true;
        _stage.Show(this);
    }

    /// <summary>Something of how it is met changed. What was pressed may have closed it.</summary>
    private void Redraw()
    {
        if (_isOpen)
        {
            _stage.Show(this);
        }
    }

    /// <summary>It closed: the next time, one begins again.</summary>
    protected void Hide()
    {
        _isOpen = _byKeys = _drags = false;
        _over = _down = _on = null;
        _from = null;
        _scroll = 0;
        _stage.Hide(this);
    }

    // --- its places ---

    /// <summary>
    /// Takes its size in that room. `fills`: all of that width is its own. In one
    /// column when that is not too high, then in two, then with all of it smaller.
    /// What is still too high is looked at a part at a time.
    /// </summary>
    public void Fit(Canvas pen, double width, double height, bool fills)
    {
        pen.Font = Skin.Font;
        _sheet = new Sheet();
        Describe(_sheet);
        _parts = _sheet.Parts();
        double narrow = fills ? width : Math.Min(width, Narrow), wide = fills ? width : Math.Min(width, Wide);
        if (!Try(pen, narrow, height, SheetSizes.Roomy, false) && !Try(pen, wide, height, SheetSizes.Roomy, true) && !Try(pen, wide, height, SheetSizes.Tight, true)
            && !HasTwo(wide, SheetSizes.Tight))
        {
            Try(pen, narrow, height, SheetSizes.Roomy, false);
        }

        Height = Math.Min(height, _high + _sizes.Top + _sizes.Bottom);
        FindOn();
        ScrollTo(_scroll);
    }

    private bool HasTwo(double width, SheetSizes sizes) => width - (2 * sizes.Side) - _sheet.FirstWide(sizes) - (2 * sizes.Gap) >= LeastAside;

    private bool Try(Canvas pen, double width, double height, SheetSizes sizes, bool two)
    {
        if (two && !HasTwo(width, sizes))
        {
            return false;
        }

        Width = width;
        _sizes = sizes;
        _high = _sheet.Lay(pen, width - (2 * sizes.Side), sizes, two);
        return _high + sizes.Top + sizes.Bottom <= height;
    }

    /// <summary>How much of what is on it is seen at once.</summary>
    private double Seen => Height - _sizes.Top - _sizes.Bottom;

    private void ScrollTo(double to) => _scroll = Math.Max(0, Math.Min(to, _high - Seen));

    private Part? PartOf(string? key) => key == null ? null : _parts.Find(part => part.Key == key) ?? null;

    private Part? PartAt(double x, double y)
    {
        double inX = x - _sizes.Side, inY = y - _sizes.Top + _scroll;
        return y < _sizes.Top || y >= Height - _sizes.Bottom ? null : _parts.Find(part => part.Press != null && part.Holds(inX, inY)) ?? null;
    }

    // --- what is seen ---

    /// <summary>Draws it from (0, 0), as it was fitted last.</summary>
    public void DrawOn(Canvas pen)
    {
        pen.Font = Skin.Font;
        pen.TextAlign = "left";
        pen.TextBaseline = "alphabetic";
        pen.ImageSmoothingEnabled = false;
        _skin.Frame(pen, "frame", 0, 0, Width, Height);
        bool scrolls = _high > Seen;
        pen.Save();
        if (scrolls)
        {
            pen.BeginPath();
            pen.Rect(0, _sizes.Top - 2, Width, Seen + 4);
            pen.Clip();
        }

        pen.Translate(_sizes.Side, _sizes.Top - _scroll);
        for (int i = 0; i < _parts.Count; i++)
        {
            Part part = _parts[i];
            part.Draw(pen, _skin, new Meet { Over = part.Key == _over, Down = part.Key == _down });
        }

        Part? on = _byKeys ? PartOf(_on) : null;
        if (on != null)
        {
            pen.StrokeStyle = Skin.Light;
            pen.LineWidth = 2;
            pen.StrokeRect(on.X - 1, on.Y - 1, on.Width + 2, on.Height + 2);
        }

        pen.Restore();
        if (scrolls)
        {
            // How much of it is seen, and where
            pen.FillStyle = Skin.Dim;
            pen.FillRect(Width - _sizes.Side + 3, _sizes.Top + (Seen * _scroll / _high), 3, Seen * Seen / _high);
        }
    }

    // --- a mouse, a finger ---

    public void Hover(double x, double y)
    {
        if (_down != null || _drags)
        {
            if (_high > Seen && (_drags || Math.Abs(y - _downY) > Slack))
            {
                _drags = true;
                _down = null;
                ScrollTo(_downScroll + _downY - y);
                Redraw();
            }

            return;
        }

        string? over = PartAt(x, y)?.Key;
        if (over != _over)
        {
            _over = over;
            Redraw();
        }
    }

    /// <summary>The pointer is no longer on it.</summary>
    public void Leave()
    {
        if (_over != null || _down != null)
        {
            _over = _down = null;
            Redraw();
        }

        _drags = false;
    }

    public void Down(double x, double y)
    {
        _byKeys = false;
        _downY = y;
        _downScroll = _scroll;
        // Anywhere on it, a finger moves what is seen
        _down = PartAt(x, y)?.Key ?? "";
        Redraw();
    }

    /// <summary>The pointer is lifted there: what was being moved is let go of, and what it went down on when it is elsewhere by now.</summary>
    public void Drop(double x, double y)
    {
        _drags = false;
        if (_down != null && PartAt(x, y)?.Key != _down)
        {
            _down = null;
            Redraw();
        }
    }

    /// <summary>The pointer goes up there: what it went down on is pressed.</summary>
    public void Up(double x, double y)
    {
        string? was = _down;
        _down = null;
        _drags = false;
        Part? part = PartAt(x, y);
        if (part != null && part.Key == was)
        {
            _on = part.Key;
            PressOn(part);
        }

        Redraw();
    }

    public void Scroll(double by)
    {
        ScrollTo(_scroll + by);
        Redraw();
    }

    private static void PressOn(Part part)
    {
        if (!part.IsOff)
        {
            part.Press?.Invoke();
        }
    }

    // --- a stick, keys ---

    /// <summary>What the part one is on says, or "".</summary>
    public string WordsOn => _byKeys ? PartOf(_on)?.Words ?? "" : "";

    /// <summary>The part one is on may be gone: the nearest to it takes its place.</summary>
    private void FindOn()
    {
        Part? on = PartOf(_on);
        if (on == null && _on != null)
        {
            // Back to where one came from: a thing that was used up leaves its place to the next
            Spot was = _from ?? Spot.Of(_onX, _onY);
            _from = null;
            on = Nearest(part => Js.Hypot(part.X + (part.Width / 2) - was.X, part.Y + (part.Height / 2) - was.Y));
        }

        Know(on);
    }

    private void Know(Part? on)
    {
        _on = on?.Key;
        if (on != null)
        {
            _onX = on.X + (on.Width / 2);
            _onY = on.Y + (on.Height / 2);
        }
    }

    /// <summary>Of those one may press, the one that is the least far, or null: `far` says how far each is, and under 0 that it is not one of them.</summary>
    private Part? Nearest(Func<Part, double> far)
    {
        Part? nearest = null;
        double least = double.PositiveInfinity;
        for (int i = 0; i < _parts.Count; i++)
        {
            double away = _parts[i].Press == null ? -1 : far(_parts[i]);
            if (away >= 0 && away < least)
            {
                nearest = _parts[i];
                least = away;
            }
        }

        return nearest;
    }

    /// <summary>One begins with the stick or the keys: on the first part, before anything is moved.</summary>
    public void Begin()
    {
        if (PartOf(_on) == null)
        {
            Go(PartOf(_sheet.Start) ?? Nearest(_ => 0));
        }
        else
        {
            _byKeys = true;
            Redraw();
        }
    }

    /// <summary>To the next part that way: -1, 0 or 1 across, and down.</summary>
    public void Move(int across, int down)
    {
        if (!_byKeys || PartOf(_on) == null)
        {
            Begin();
            return;
        }

        if (across == 0 && down == 0)
        {
            return;
        }

        // Straight ahead first: what is beside the way counts for more
        Go(Nearest(part =>
        {
            double x = part.X + (part.Width / 2) - _onX, y = part.Y + (part.Height / 2) - _onY;
            double ahead = (x * across) + (y * down), beside = Math.Abs((x * down) + (y * across));
            return part.Key == _on || ahead < 4 ? -1 : ahead + (3 * beside);
        }));
    }

    /// <summary>One is on that part now, or stays where one was with null.</summary>
    private void Go(Part? part)
    {
        _byKeys = true;
        if (part != null)
        {
            Know(part);
            if (part.Next != null)
            {
                _from = null;
            }

            if (part.Y < _scroll)
            {
                ScrollTo(part.Y);
            }
            else if (part.Y + part.Height > _scroll + Seen)
            {
                ScrollTo(part.Y + part.Height - Seen);
            }

            part.Reached?.Invoke();
        }

        Redraw();
    }

    /// <summary>Presses the part one is on, or goes where it leads when it is the one chosen.</summary>
    public void Yes()
    {
        Part? part = PartOf(_on);
        if (!_byKeys || part == null)
        {
            Begin();
            return;
        }

        Part? next = part.IsOn ? PartOf(part.Next) : null;
        if (next != null)
        {
            Spot from = Spot.Of(_onX, _onY);
            Go(next);
            _from = from;
        }
        else
        {
            PressOn(part);
        }
    }

    /// <summary>What is on it, for a test to read.</summary>
    public Rows<PartState> State => _parts.Map(part => new PartState { Key = part.Key, Words = part.Words, On = part.IsOn, Off = part.IsOff, Press = part.Press != null });

    /// <summary>Where a part is, from the corner of the panel, or null: for a test to press it.</summary>
    public Rows<double>? PlaceOf(string key)
    {
        Part? part = PartOf(key);
        return part == null ? null : Rows.Of(_sizes.Side + part.X + (part.Width / 2), _sizes.Top + part.Y - _scroll + (part.Height / 2));
    }
}
