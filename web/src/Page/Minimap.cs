using System;
using Transpose;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>What the two maps are made with.</summary>
public sealed class MinimapOptions
{
    /// <summary>What draws a map, whole.</summary>
    public Engine Engine = null;
    /// <summary>The canvas of the village, where a finger steers.</summary>
    public Dom.HTMLCanvasElement Canvas = null;
    /// <summary>The map one stands on, as the scene has it, and what it is called.</summary>
    public Func<MinimapPlace> Where = null;
    /// <summary>Where the player is, and their picture.</summary>
    public Func<MinimapPerson> Player = null;
    /// <summary>Something a page shows changed.</summary>
    public Action? Change;
}

public sealed class MinimapPlace
{
    public readonly Map? Map;
    public readonly string Name;
    public MinimapPlace(Map? map, string name) { Map = map; Name = name; }
}

/// <summary>Somebody on the map, { x, y, avatarUrl }, or in one of its buildings, { map, avatarUrl }: what live.js tells of them, of which this reads a part.</summary>
[ObjectLiteral]
public sealed class MinimapPerson
{
    [Name("x")] public double X;
    [Name("y")] public double Y;
    [Name("avatarUrl")] public string? AvatarUrl;
    /// <summary>Of whoever is indoors: the map of that inside.</summary>
    [Name("map")] public string? Map;
    /// <summary>The player.</summary>
    [Name("me")] public bool? Me;

    [Template("({ x: {x}, y: {y}, avatarUrl: {avatarUrl} })")] public static extern MinimapPerson Of(double x, double y, string? avatarUrl);
    [Template("Object.assign({}, {person}, { me: true })")] internal static extern MinimapPerson Player(MinimapPerson person);
}

/// <summary>Where somebody is drawn, in pixels: `Person`, or the `Many` others of a building.</summary>
public sealed class MinimapSpot
{
    public readonly MinimapPerson? Person;
    /// <summary>0 for one person.</summary>
    public readonly double Many;
    public readonly double X, Y;
    public MinimapSpot(MinimapPerson? person, double many, double x, double y) { Person = person; Many = many; X = x; Y = y; }
}

/// <summary>What is shown, for a test to read: a plain object.</summary>
[ObjectLiteral]
public sealed class MinimapState
{
    [Name("open")] public bool Open;
    [Name("map")] public string? Map;
    [Name("scale")] public double? Scale;
    [Name("others")] public double Others;
    [Name("indoors")] public double Indoors;
    /// <summary>{ map, scale } of the large one, or null.</summary>
    [Name("large")] public object? Large;
}

/// <summary>
/// The small map in the corner: the whole of the map one stands on, and
/// where everybody on it is (minimap.js).
///
/// The map is the engine's own drawing of it (DrawWhole), made small: what
/// members furnished, built and painted is on it as it is on the large one.
/// It is drawn once, and again when any of that changes. The members go over
/// it as they are drawn in the village: round, their picture inside, the
/// player ringed in white and above the others.
///
/// Those in a building are on another map, the one of its inside. From
/// outdoors they are drawn on the building itself: the live server says who is
/// in each (live.py, `indoors`), and not where in it.
///
/// A click on it opens the same before the whole page, as large as fits.
/// Close, Escape or a click beside it, and one walks again. A finger opens it
/// by a tap, and still steers from it by a drag.
///
/// Whether the small one is shown is the member's choice, kept in this browser.
/// </summary>
public sealed partial class Minimap
{
    /// <summary>Where the choice is kept: "off", or nothing.</summary>
    public const string ChoiceKey = "village.minimap";
    /// <summary>On the large map there is room to see who it is, and in a room, whose tiles are large there, they are at least as wide as in the village: so much of a tile.</summary>
    private const double LargeRadius = 12, OfATile = 0.36;
    /// <summary>How long what changed waits to be drawn: one who furnishes changes a lot.</summary>
    private const double LaterMs = 1500;
    /// <summary>The pictures of the village are not there yet: how long until the next try, and how many.</summary>
    private const double AgainMs = 400, Tries = 50;
    /// <summary>How far a finger goes, in pixels of the page, before it steers: as in the engine.</summary>
    private const double Steers = 18;

    private readonly MinimapOptions _options;
    private readonly Dom.HTMLElement _box, _way, _wider;
    private readonly Dom.HTMLDialogElement _sheet;
    private readonly Dom.HTMLElement _room, _head, _name, _frame;
    private readonly View _small, _large;
    /// <summary>The address of a picture -> its image, or null while it is not there.</summary>
    private readonly Table<string, Photo?> _faces = new Table<string, Photo?>();
    private readonly Func<string?, Picture?> _faceOf;
    private readonly Action _draw;
    private bool _open;
    private Rows<MinimapPerson> _others = new Rows<MinimapPerson>(), _indoors = new Rows<MinimapPerson>();
    /// <summary>The map the others were said to be on.</summary>
    private string? _shown;
    private int? _stale;
    private double _tries, _asked;
    private Dom.PointerEvent? _finger;
    private bool _steered;
    private object? _pressed;

    /// <summary>One of the two maps, with the picture of the map as it was drawn for it.</summary>
    private sealed class View
    {
        public readonly Dom.HTMLElement Element;
        public readonly Surface Canvas;
        public Base? Base;
        public View(Dom.HTMLElement element) { Element = element; Canvas = Js.As<Surface>(element); }
    }

    private sealed class Base
    {
        public readonly string Id;
        public readonly double Scale, Dense;
        public readonly Surface Canvas;
        public Base(string id, double scale, double dense, Surface canvas) { Id = id; Scale = scale; Dense = dense; Canvas = canvas; }
    }

    [Template("localStorage.getItem({key})")] private static extern string? Read(string key);
    [Template("localStorage.setItem({key}, {value})")] private static extern void Write(string key, string value);
    [Template("localStorage.removeItem({key})")] private static extern void Erase(string key);
    [Template("Math.max(1, devicePixelRatio || 1)")] private static extern double Density();
    [Template("innerWidth")] private static extern double Wide();
    [Template("requestAnimationFrame({then})")] private static extern double NextFrame(Action then);
    [Template("cancelAnimationFrame({asked})")] private static extern void Forget(double asked);
    [Template("{image}.decode().then({then}, () => {})")] private static extern void Once(Photo image, Action then);
    [Template("{to}.dispatchEvent(new PointerEvent({type}, { pointerId: {of}.pointerId, pointerType: {of}.pointerType, isPrimary: {of}.isPrimary, clientX: {of}.clientX, clientY: {of}.clientY, bubbles: true, cancelable: true }))")]
    private static extern void Pass(object to, string type, Dom.PointerEvent of);

    public Minimap(MinimapOptions options)
    {
        _options = options;
        _faceOf = FaceOf;
        _draw = Draw;
        _box = PanelDom.ById<Dom.HTMLElement>("village-minimap");
        _way = PanelDom.ById<Dom.HTMLElement>("village-minimap-open");
        _wider = PanelDom.ById<Dom.HTMLElement>("village-minimap-wider");
        _sheet = PanelDom.ById<Dom.HTMLDialogElement>("village-atlas");
        _room = PanelDom.ById<Dom.HTMLElement>("village-atlas-room");
        _head = PanelDom.ById<Dom.HTMLElement>("village-atlas-head");
        _name = PanelDom.ById<Dom.HTMLElement>("village-atlas-name");
        _frame = PanelDom.ById<Dom.HTMLElement>("village-atlas-frame");
        _small = new View(PanelDom.ById<Dom.HTMLElement>("village-minimap-picture"));
        _large = new View(PanelDom.ById<Dom.HTMLElement>("village-atlas-picture"));
        _open = Kept() != "off";
        Listen();
        Draw();
    }

    private void Listen()
    {
        PanelDom.Listen(_way, "click", _ => Turn(true));
        PanelDom.Listen(PanelDom.ById<Dom.HTMLElement>("village-minimap-close"), "click", _ => Turn(false));

        // The large one. A finger that goes on from the small one steers, as from
        // anywhere on the map: the village gets the touch where it began, and
        // takes hold of it (the engine's own pointer capture)
        PanelDom.Listen(_wider, "pointerdown", e =>
        {
            Dom.PointerEvent pointer = Js.As<Dom.PointerEvent>(e);
            _steered = false;
            _finger = pointer.pointerType == "mouse" ? null : pointer;
        });
        PanelDom.Listen(_wider, "pointermove", e => Steer(Js.As<Dom.PointerEvent>(e)));
        PanelDom.Listen(_wider, "click", e =>
        {
            // Not at the end of that. A key that presses it has no detail
            if (_steered && Js.Truthy(Js.As<Dom.UIEvent>(e).detail))
            {
                return;
            }

            _sheet.showModal();
            Draw();
        });
        PanelDom.Listen(PanelDom.ById<Dom.HTMLElement>("village-atlas-close"), "click", _ => _sheet.close());
        // Beside it, where the press began there too
        PanelDom.Listen(_sheet, "mousedown", e =>
        {
            _pressed = e.target;
        });
        PanelDom.Listen(_sheet, "click", e =>
        {
            if (IsBeside(e.target) && IsBeside(_pressed))
            {
                _sheet.close();
            }
        });
        PanelDom.Listen(_sheet, "close", _ => Closed());
        // Nobody walks meanwhile: the engine listens to the window. It still
        // hears a key let go, or the player would walk on
        PanelDom.ListenAll(
            "keydown",
            e =>
            {
                if (_sheet.open)
                {
                    e.stopPropagation();
                }
            },
            true);
        PanelDom.ListenAll("resize", _ => Moved(), false);
    }

    private void Steer(Dom.PointerEvent e)
    {
        Dom.PointerEvent? from = _finger;
        if (from == null || e.pointerId != from.pointerId || Js.Hypot(e.clientX - from.clientX, e.clientY - from.clientY) < Steers)
        {
            return;
        }

        _finger = null;
        _steered = true;
        Pass(_options.Canvas, "pointerdown", from);
        Pass(_options.Canvas, "pointermove", e);
    }

    private bool IsBeside(object? target) => target == _sheet || target == _room;

    private void Closed()
    {
        // As many pixels as the screen has, given back
        if (_large.Base != null)
        {
            _large.Base.Canvas.Width = _large.Base.Canvas.Height = 0;
        }

        _large.Canvas.Width = _large.Canvas.Height = 0;
        _large.Base = null;
        PanelDom.Focus(_options.Canvas);
        _options.Change?.Invoke();
    }

    private static string? Kept()
    {
        try
        {
            return Read(ChoiceKey);
        }
        catch (Exception)
        {
            return null; // a browser that keeps nothing
        }
    }

    private static void Keep(bool open)
    {
        try
        {
            if (open)
            {
                Erase(ChoiceKey);
            }
            else
            {
                Write(ChoiceKey, "off");
            }
        }
        catch (Exception)
        {
            // The choice lasts as long as the page
        }
    }

    /// <summary>
    /// The map made small by halves: each pixel is then made of all those it
    /// stands for. Where it is to be larger than the artwork, its pixels are
    /// repeated first, so many times that it is made small as well.
    /// </summary>
    private Surface Shrink(Map map, double dense, double scale)
    {
        double wanted = dense * scale, size = Tile;
        Surface from = Next(map, null, Tile, false);
        bool drawn = _options.Engine.DrawWhole(from.Pen(), map.Id, Tile);
        if (wanted > Tile)
        {
            size = Math.Ceiling(wanted / Tile) * Tile;
            from = Next(map, from, size, false);
        }

        while (size > wanted)
        {
            size = Math.Max(size / 2, wanted);
            from = Next(map, from, size, true);
        }

        if (drawn)
        {
            _tries = 0;
        }
        else if (++_tries < Tries)
        {
            Redraw(AgainMs);
        }

        return from;
    }

    /// <summary>The same picture with that many pixels to a tile, or an empty one to draw on.</summary>
    private static Surface Next(Map map, Surface? from, double to, bool smooth)
    {
        Surface made = PanelDom.Make<Surface>("canvas");
        Canvas ctx = made.Pen();
        made.Width = Js.Round(map.Width * to);
        made.Height = Js.Round(map.Height * to);
        ctx.ImageSmoothingEnabled = smooth;
        if (from != null)
        {
            ctx.DrawTo(from, 0, 0, made.Width, made.Height);
            // Millions of pixels, given back now and not when the browser thinks of it
            from.Width = from.Height = 0;
        }

        return made;
    }

    /// <summary>Draws the map again, now or a moment later.</summary>
    private void Redraw(double ms = 0)
    {
        if (_stale != null)
        {
            if (ms != 0)
            {
                return;
            }

            Js.Forget(_stale.Value);
        }

        _stale = Js.Later(
            () =>
            {
                _stale = null;
                _small.Base = _large.Base = null;
                Draw();
            },
            ms);
    }

    private Picture? FaceOf(string? address)
    {
        if (address == null || address == "")
        {
            return null;
        }

        if (!_faces.Has(address))
        {
            Photo image = new Photo();
            _faces.Set(address, null);
            PanelDom.Load(image, address);
            Once(image, () =>
            {
                _faces.Set(address, image);
                Draw();
            });
        }

        return _faces.Get(address);
    }

    /// <summary>One of the two, on its canvas: the map, drawn again only when it has to be, and everyone over it.</summary>
    private void Show(View one, Map map, string name, double scale, double radius)
    {
        Surface canvas = one.Canvas;
        double dense = Density();
        if (one.Base == null || one.Base.Id != map.Id || one.Base.Scale != scale || one.Base.Dense != dense)
        {
            Surface picture = Shrink(map, dense, scale);
            one.Base = new Base(map.Id, scale, dense, picture);
            canvas.Width = picture.Width;
            canvas.Height = picture.Height;
            one.Element.style.width = Js.Text(map.Width * scale) + "px";
            one.Element.style.height = Js.Text(map.Height * scale) + "px";
        }

        Canvas ctx = canvas.Pen();
        ctx.SetTransform(1, 0, 0, 1, 0, 0);
        ctx.DrawAt(one.Base.Canvas, 0, 0);
        ctx.SetTransform(dense, 0, 0, dense, 0, 0);
        bool said = _shown == map.Id;
        double there = said ? _others.Count : 0, within = said ? _indoors.Count : 0;
        // Those indoors, then the others from the back to the front, then the player
        Rows<MinimapSpot> spots = said ? OnBuildings(_indoors, map, scale, radius) : new Rows<MinimapSpot>();
        if (said)
        {
            Rows<MinimapPerson> others = _others.Copy().Sort((a, b) => a.Y - b.Y);
            for (int i = 0; i < others.Count; i++)
            {
                spots.Add(StandingAt(others[i], map, scale, radius));
            }
        }

        spots.Add(StandingAt(MinimapPerson.Player(_options.Player()), map, scale, radius));
        DrawPeople(ctx, spots, _faceOf, radius);
        string words = name + ", from above: you" + (there == 0 ? "" : there == 1 ? " and 1 other" : " and " + Js.Text(there) + " others")
            + (within == 0 ? "" : ", " + Js.Text(within) + " in the buildings");
        if (one.Element.getAttribute("aria-label") != words)
        {
            one.Element.setAttribute("aria-label", words);
        }
    }

    private static MinimapSpot StandingAt(MinimapPerson person, Map map, double scale, double radius)
    {
        Spot at = SpotOf(person.X, person.Y, map, scale, radius);
        return new MinimapSpot(person, 0, at.X, at.Y);
    }

    private void Draw()
    {
        Forget(_asked);
        _asked = 0;
        MinimapPlace at = _options.Where();
        Map? map = at.Map;
        _box.hidden = !_open || map == null;
        _way.hidden = _open || map == null;
        if (map == null)
        {
            if (_sheet.open)
            {
                _sheet.close();
            }
        }
        else
        {
            if (_open)
            {
                Show(_small, map, at.Name, ScaleFor(map, Wide()), Radius);
            }

            if (_sheet.open)
            {
                ShowLarge(map, at.Name);
            }
        }

        _options.Change?.Invoke();
    }

    private void ShowLarge(Map map, string name)
    {
        _name.textContent = name;
        // What its frame and its head leave of the window
        double across = _room.clientWidth - _frame.offsetWidth + _frame.clientWidth;
        double down = _room.clientHeight - _frame.offsetHeight + _frame.clientHeight - _head.offsetHeight;
        double scale = LargeScaleFor(map, across, down, Density());
        Show(_large, map, name, scale, Math.Max(LargeRadius, scale * OfATile));
    }

    private void Turn(bool wanted)
    {
        _open = wanted;
        Keep(_open);
        Draw();
    }

    /// <summary>The player made a step, or went through a door. Drawn once a picture of the screen at most, however many moved.</summary>
    [Name("moved")]
    public void Moved()
    {
        if (_asked == 0)
        {
            _asked = NextFrame(_draw);
        }
    }

    /// <summary>Who else is on the map one stands on, and in its buildings: { userId, avatarUrl, map }.</summary>
    [Name("people")]
    public void People(Rows<MinimapPerson> list, Rows<MinimapPerson>? inBuildings = null)
    {
        _others = list;
        _indoors = inBuildings ?? new Rows<MinimapPerson>();
        _shown = _options.Where().Map?.Id;
        // The pictures of those who left are let go
        Group<string?> worn = new Group<string?>();
        worn.Add(_options.Player().AvatarUrl);
        for (int i = 0; i < _others.Count; i++)
        {
            worn.Add(_others[i].AvatarUrl);
        }

        for (int i = 0; i < _indoors.Count; i++)
        {
            worn.Add(_indoors[i].AvatarUrl);
        }

        Rows<string> addresses = _faces.Keys();
        for (int i = 0; i < addresses.Count; i++)
        {
            if (!worn.Has(addresses[i]))
            {
                _faces.Drop(addresses[i]);
            }
        }

        Moved();
    }

    /// <summary>Something on that map is no longer as it was.</summary>
    [Name("changed")]
    public void Changed(string mapId)
    {
        Map? map = _options.Where().Map;
        if (map != null && mapId == map.Id)
        {
            Redraw(LaterMs);
        }
    }

    [Template("({ map: {map}, scale: {scale} })")] private static extern object LargeOf(string map, double scale);
    [Template("({ open: {open}, map: {map}, scale: {scale}, others: {others}, indoors: {indoors}, large: {large} })")]
    private static extern MinimapState StateOf(bool open, string? map, double? scale, double others, double indoors, object? large);

    [Name("state")]
    public MinimapState State
    {
        get
        {
            Base? small = _small.Base, large = _large.Base;
            string? id = small == null ? null : small.Id;
            double? scale = small == null ? null : small.Scale;
            bool said = _shown == id;
            return StateOf(_open, id, scale, said ? _others.Count : 0, said ? _indoors.Count : 0, large == null ? null : LargeOf(large.Id, large.Scale));
        }
    }
}
