using System;

namespace Village;

/// <summary>Where a version of the game shows the panels the game draws itself.</summary>
public interface IPanelStage
{
    /// <summary>
    /// What the panels are met with where there is no pointer, or null. With a
    /// stick, a panel hides the map: it gives way to it when one has to point there.
    /// Without, whoever shows them puts something to write with in each FieldPart.
    /// </summary>
    Stick? Stick { get; }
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
    private readonly Tabs? _tabs;
    private Sheet _sheet = new Sheet();
    /// <summary>The keys of the parts the pointer is on, that is held down, and one is on with the stick.</summary>
    private string? _over, _down, _on;
    /// <summary>One came there with the stick or the keys: it is shown.</summary>
    private bool _byKeys;
    /// <summary>Where the part one is on was, for when it is no longer there. Or the one that led to it (Part.Next).</summary>
    private double _onX, _onY;
    private Spot? _from;
    private double _downY, _downScroll, _scroll;
    /// <summary>How much is under what is seen.</summary>
    private double _under;
    private SheetSizes _sizes = SheetSizes.Roomy;
    private bool _drags, _isOpen;
    /// <summary>Something it is about changed since it was laid out, in the room it had then. One is to be on another part of it, which may be new.</summary>
    private bool _isOld = true, _leads;
    private double _roomWide, _roomHigh;

    /// <summary>`name`: what the page calls it. `tabs`: the panels one goes to from it, with a stick.</summary>
    protected Panel(string name, IPanelStage stage, Skin skin, Tabs? tabs = null)
    {
        Name = name;
        _stage = stage;
        _skin = skin;
        _tabs = tabs;
    }

    public string Name { get; }
    public double Width { get; private set; }
    public double Height { get; private set; }

    protected Stick? Stick => _stage.Stick;

    /// <summary>Says what is on it now.</summary>
    protected abstract void Describe(Sheet sheet);

    /// <summary>Its first row: what it is called, or the panels one goes between, and what closes it.</summary>
    protected void Head(Sheet sheet, string title, string done)
    {
        Rows<Part> first = _tabs != null && Stick != null ? _tabs.PartsOf(Name) : Rows.Of<Part>(new TextPart("title", title, Skin.Ink));
        sheet.Add(new EndsBlock(first, new ButtonPart("close", done, Close)));
    }

    /// <summary>The player closes it.</summary>
    public abstract void Close();

    /// <summary>A finger is put down beside it: one is done with it, unless it says otherwise.</summary>
    public virtual void Beside() => Close();

    /// <summary>To the panel after it, or to the one before with -1.</summary>
    public void Turn(int way) => _tabs?.Turn(Name, way);

    /// <summary>It is open, or something of what it is about changed.</summary>
    protected void Show()
    {
        _isOpen = _isOld = true;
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

    /// <summary>It gives way to the map: one finds it as one left it.</summary>
    protected void StepAside()
    {
        _isOpen = _drags = false;
        _over = _down = null;
        _stage.Hide(this);
    }

    /// <summary>It closed: the next time, one begins again.</summary>
    protected void Hide()
    {
        _byKeys = _leads = false;
        _on = null;
        _from = null;
        _scroll = _under = 0;
        StepAside();
    }

    /// <summary>What it lists is not the same: from the top of it.</summary>
    protected void ToTop() => _scroll = 0;

    /// <summary>With a stick, one is on that part when it is shown next: null for the first one.</summary>
    protected void Lead(string? key)
    {
        _on = key;
        _leads = true;
    }

    // --- its places ---

    /// <summary>
    /// Takes its size in that room. `fills`: all of that width is its own. In one
    /// column when that is not too high, then in two, which may be broader, then with all of it smaller.
    /// What is still too high is looked at a part at a time.
    /// </summary>
    public void Fit(Canvas pen, double width, double height, bool fills)
    {
        if (!_isOld && width == _roomWide && height == _roomHigh)
        {
            return;
        }

        _isOld = false;
        _roomWide = width;
        _roomHigh = height;
        pen.Font = Skin.Font;
        _sheet = new Sheet();
        Describe(_sheet);
        double narrow = fills ? width : Math.Min(width, _sheet.Narrow > 0 ? _sheet.Narrow : Narrow), wide = fills ? width : Math.Min(width, Wide);
        bool fits = (!_sheet.IsTight && (Try(pen, narrow, height, SheetSizes.Roomy, false) || Try(pen, wide, height, SheetSizes.Roomy, true) || TryBroad(pen, wide, height)))
            || Try(pen, wide, height, SheetSizes.Tight, true);
        if (!fits)
        {
            bool two = HasTwo(wide, SheetSizes.Tight);
            Lay(pen, two ? wide : narrow, two ? SheetSizes.Tight : SheetSizes.Roomy, two, false);
        }

        Height = _sheet.Fills ? height : Math.Min(height, _sheet.High + _sizes.Top + _sizes.Bottom);
        _sheet.Stand(Height - _sizes.Top - _sizes.Bottom);
        ScrollTo(_sheet.IsFromEnd && _under < 1 ? double.PositiveInfinity : _scroll);
        FindOn();
    }

    private bool HasTwo(double width, SheetSizes sizes) => width - (2 * sizes.Side) - _sheet.FirstWide(sizes) - (2 * sizes.Gap) >= LeastAside;

    private bool Try(Canvas pen, double width, double height, SheetSizes sizes, bool two)
    {
        if (two && !HasTwo(width, sizes))
        {
            return false;
        }

        Lay(pen, width, sizes, two, true);
        return _sheet.Least + sizes.Top + sizes.Bottom <= height;
    }

    /// <summary>In two columns, the first as broad as the panel lets it be: lower, where there is the room.</summary>
    private bool TryBroad(Canvas pen, double width, double height)
    {
        int across = _sheet.Across;
        if (_sheet.Broad <= across)
        {
            return false;
        }

        _sheet.Across = _sheet.Broad;
        if (Try(pen, width, height, SheetSizes.Roomy, true))
        {
            return true;
        }

        _sheet.Across = across;
        return false;
    }

    private void Lay(Canvas pen, double width, SheetSizes sizes, bool two, bool stays)
    {
        Width = width;
        _sizes = sizes;
        _sheet.Lay(pen, width - (2 * sizes.Side), _roomHigh - sizes.Top - sizes.Bottom, sizes, two, stays);
    }

    /// <summary>How much of what rolls is seen at once, and whether that is not all of it.</summary>
    private double Seen => Height - _sizes.Top - _sizes.Bottom - _sheet.RollTop - _sheet.FootHigh;
    private bool IsRolling => _sheet.RollHigh > Seen;

    private void ScrollTo(double to)
    {
        double most = Math.Max(0, _sheet.RollHigh - Seen);
        _scroll = Math.Max(0, Math.Min(to, most));
        _under = most - _scroll;
    }

    /// <summary>How far down a part is seen, from the top of what the frame holds.</summary>
    private double SeenAt(Part part) => part.Rolls ? part.Y - _scroll : part.Y;

    private Part? PartOf(string? key) => key == null ? null : _sheet.Parts.Find(part => part.Key == key) ?? null;

    /// <summary>The one a pointer there would press.</summary>
    private Part? PartAt(double x, double y)
    {
        double inX = x - _sizes.Side, inY = y - _sizes.Top;
        if (inY < 0 || y >= Height - _sizes.Bottom)
        {
            return null;
        }

        return _sheet.Parts.Find(part => part.Press != null && (part.Rolls ? inY >= _sheet.RollTop && inY < _sheet.RollTop + Seen && part.Holds(inX, inY + _scroll) : part.Holds(inX, inY))) ?? null;
    }

    /// <summary>Those one writes in, for whoever shows the panel to put something there to write with.</summary>
    public Rows<FieldPart> Fields => _sheet.Parts.Where(part => part is FieldPart).Map(part => Js.As<FieldPart>(part));

    /// <summary>That is written in that one now.</summary>
    public void Write(string key, string words)
    {
        FieldPart? field = Fields.Find(one => one.Key == key) ?? null;
        if (field != null)
        {
            field.Typed(words);
        }
    }

    /// <summary>Where a part is, from the corner of the panel. Of one that rolls, it may be out of sight.</summary>
    public Spot CornerOf(Part part) => Spot.Of(_sizes.Side + part.X, _sizes.Top + SeenAt(part));

    // --- what is seen ---

    /// <summary>Draws it from (0, 0), as it was fitted last.</summary>
    public void DrawOn(Canvas pen)
    {
        pen.Font = Skin.Font;
        pen.TextAlign = "left";
        pen.TextBaseline = "alphabetic";
        pen.ImageSmoothingEnabled = false;
        _skin.Frame(pen, "frame", 0, 0, Width, Height);
        double rollTop = _sizes.Top + _sheet.RollTop;
        pen.Save();
        pen.Translate(_sizes.Side, _sizes.Top);
        DrawParts(pen, false);
        pen.Restore();
        pen.Save();
        if (IsRolling)
        {
            pen.BeginPath();
            pen.Rect(0, rollTop - 2, Width, Seen + 4);
            pen.Clip();
        }

        pen.Translate(_sizes.Side, _sizes.Top - _scroll);
        DrawParts(pen, true);
        pen.Restore();
        if (IsRolling)
        {
            // How much of it is seen, and where
            pen.FillStyle = Skin.Dim;
            pen.FillRect(Width - _sizes.Side + 3, rollTop + (Seen * _scroll / _sheet.RollHigh), 3, Seen * Seen / _sheet.RollHigh);
        }
    }

    /// <summary>Those that roll and are in sight, or those that stay. With a line around the one that one is on.</summary>
    private void DrawParts(Canvas pen, bool rolls)
    {
        double from = _sheet.RollTop + _scroll;
        for (int i = 0; i < _sheet.Parts.Count; i++)
        {
            Part part = _sheet.Parts[i];
            if (part.Rolls == rolls && (!rolls || (part.Y < from + Seen && part.Y + part.Height > from)))
            {
                part.Draw(pen, _skin, new Meet { Over = part.Key == _over, Down = part.Key == _down });
            }
        }

        Part? on = PartOn;
        if (on != null && on.Rolls == rolls)
        {
            pen.StrokeStyle = Skin.Light;
            pen.LineWidth = 2;
            pen.StrokeRect(on.X - 1, on.Y - 1, on.Width + 2, on.Height + 2);
        }
    }

    // --- a mouse, a finger ---

    public void Hover(double x, double y)
    {
        if (_down != null || _drags)
        {
            if (IsRolling && (_drags || Math.Abs(y - _downY) > Slack))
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

    /// <summary>The one that one is on with the stick or the keys, or null.</summary>
    protected Part? PartOn => _byKeys ? PartOf(_on) : null;

    /// <summary>What the part one is on says, or "".</summary>
    public string WordsOn => PartOn?.Words ?? "";

    /// <summary>The part one is on may be gone: the nearest to it takes its place.</summary>
    private void FindOn()
    {
        Part? on = PartOf(_on);
        if (_leads)
        {
            _leads = false;
            Know(null);
            if (_byKeys)
            {
                Reach(on ?? First());
            }

            return;
        }

        if (on == null && _on != null)
        {
            // Back to where one came from: a thing that was used up leaves its place to the next
            Spot was = _from ?? Spot.Of(_onX, _onY);
            _from = null;
            on = Nearest(part => Js.Hypot(part.X + (part.Width / 2) - was.X, SeenAt(part) + (part.Height / 2) - was.Y));
        }

        Know(on);
    }

    private void Know(Part? on)
    {
        _on = on?.Key;
        if (on != null)
        {
            _onX = on.X + (on.Width / 2);
            _onY = SeenAt(on) + (on.Height / 2);
        }
    }

    /// <summary>Of those one may press, the one that is the least far, or null: `far` says how far each is, and under 0 that it is not one of them.</summary>
    private Part? Nearest(Func<Part, double> far)
    {
        Part? nearest = null;
        double least = double.PositiveInfinity;
        Rows<Part> parts = _sheet.Parts;
        for (int i = 0; i < parts.Count; i++)
        {
            double away = parts[i].Press == null ? -1 : far(parts[i]);
            if (away >= 0 && away < least)
            {
                nearest = parts[i];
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
            Go(First());
        }
        else
        {
            _byKeys = true;
            Redraw();
        }
    }

    private Part? First() => PartOf(_sheet.Start) ?? Nearest(_ => 0);

    /// <summary>To the next part that way: -1, 0 or 1 across, and down.</summary>
    public void Move(int across, int down)
    {
        Part? on = PartOn;
        if (on == null)
        {
            Begin();
            return;
        }

        if (across == 0 && down == 0)
        {
            return;
        }

        // What rolled since, under a mouse, took it elsewhere
        Know(on);
        // Among what rolls first: what stays over it and under it hides more of it. And from over it to under it only past it
        Go(Ahead(across, down, part => part.Rolls || (!on.Rolls && part.IsFoot == on.IsFoot)) ?? Ahead(across, down, _ => true));
    }

    /// <summary>The next one that way. Straight ahead first: what is beside the way counts for more.</summary>
    private Part? Ahead(int across, int down, Func<Part, bool> isOne)
    {
        return Nearest(part =>
        {
            double x = part.X + (part.Width / 2) - _onX, y = SeenAt(part) + (part.Height / 2) - _onY;
            double ahead = (x * across) + (y * down), beside = Math.Abs((x * down) + (y * across));
            return part.Key == _on || ahead < 4 || !isOne(part) ? -1 : ahead + (3 * beside);
        });
    }

    /// <summary>One is on that part now, or stays where one was with null.</summary>
    private void Go(Part? part)
    {
        _byKeys = true;
        Reach(part);
        part?.Reached?.Invoke();
        Redraw();
    }

    /// <summary>It is the one that one is on, and in sight.</summary>
    private void Reach(Part? part)
    {
        if (part == null)
        {
            return;
        }

        if (part.Next != null)
        {
            _from = null;
        }

        if (part.Rolls)
        {
            double top = part.Y - _sheet.RollTop;
            ScrollTo(Math.Min(top, Math.Max(_scroll, top + part.Height - Seen)));
        }

        Know(part);
    }

    /// <summary>Presses the part one is on, or goes where it leads when it is the one chosen.</summary>
    public void Yes()
    {
        Part? part = PartOn;
        if (part == null)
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
    public Rows<PartState> State => _sheet.Parts.Map(part => new PartState { Key = part.Key, Words = part.Words, On = part.IsOn, Off = part.IsOff, Press = part.Press != null });

    /// <summary>Where a part is, from the corner of the panel, or null: for a test to press it.</summary>
    public Rows<double>? PlaceOf(string key)
    {
        Part? part = PartOf(key);
        return part == null ? null : Rows.Of(_sizes.Side + part.X + (part.Width / 2), _sizes.Top + SeenAt(part) + (part.Height / 2));
    }
}
