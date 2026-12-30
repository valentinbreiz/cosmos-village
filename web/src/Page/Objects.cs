using System;
using System.Threading.Tasks;
using Transpose;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>What the box of a piece is made with.</summary>
public sealed class ObjectsOptions
{
    public Engine Engine = null;
    public Scene Scene = null;
    /// <summary>The canvas of the village, which gets the keys back.</summary>
    public Dom.HTMLCanvasElement Canvas = null;
    /// <summary>(map, id): that piece as it is shown now, or null. Another object once it was moved (furniture.js).</summary>
    public Func<string, string, Piece?> Piece = null;
    /// <summary>Whether the page is steered with a finger.</summary>
    public bool Finger;
    /// <summary>The id the player is drawn under.</summary>
    public Func<string> Who = null;
    /// <summary>Where they stand.</summary>
    public Func<ObjectsPlace> Where = null;
    /// <summary>(map, piece): why it is not the player's to move (Palette.NotDone), or null.</summary>
    public Func<string, Piece, string?> Kept = null;
    /// <summary>The connection to the live server, or null when it keeps nothing of what this player does: a guest, or no answer.</summary>
    public Func<ObjectsServer?> Server = null;
    /// <summary>What they do there with what they carry, before what one does with such a piece, or null.</summary>
    public Func<Piece, ObjectsDeed?>? Deed;
    /// <summary>The player does something with that piece.</summary>
    public Action<Piece, PieceAct?>? Act;
    /// <summary>What is shown changed.</summary>
    public Action? Change;
}

/// <summary>Where the player stands.</summary>
public sealed class ObjectsPlace
{
    public readonly string Map;
    public readonly double X, Y;
    public ObjectsPlace(string map, double x, double y) { Map = map; X = x; Y = y; }
}

/// <summary>A click: where on the canvas (Left, Top), and on the map in tiles (X, Y) of Size pixels each.</summary>
public sealed class ObjectsClick
{
    public readonly double Left, Top, X, Y, Size;
    public ObjectsClick(double left, double top, double x, double y, double size) { Left = left; Top = top; X = x; Y = y; Size = size; }
}

/// <summary>What one does at a piece with what one carries.</summary>
public sealed class ObjectsDeed
{
    public readonly string Label;
    public readonly Action<Piece> Run;
    public ObjectsDeed(string label, Action<Piece> run) { Label = label; Run = run; }
}

/// <summary>Somebody on the map, for the seat they have: a plain { seat: [piece, place] }, or null for none.</summary>
[ObjectLiteral]
public sealed class ObjectsPerson
{
    [Name("seat")] public Rows<object>? Seat;
}

/// <summary>What is asked of the live server here (live.js).</summary>
public sealed class ObjectsServer
{
    /// <summary>Who else is on the map.</summary>
    public Func<Rows<ObjectsPerson>> People = null;
    /// <summary>(map, piece, place): sits the player there, or on no seat with null twice.</summary>
    public Func<string, string?, double?, Task<PanelAnswer>> Sit = null;
    /// <summary>(map, piece): the player does something with it, the others are told.</summary>
    public Action<string, string> Use = null;
    public Func<FurnishQuestion, Task<PanelAnswer>> Furnish = null;
}

/// <summary>What is shown and done, for a test to read: a plain object.</summary>
[ObjectLiteral]
public sealed class ObjectsState
{
    [Name("piece")] public object? Piece;
    [Name("hand")] public string? Hand;
    [Name("going")] public bool Going;
    [Name("seat")] public object? Seat;
    [Name("said")] public string Said = "";
}

/// <summary>
/// A click on a piece of furniture: what one can do with it (objects.js).
///
/// A small box opens where one clicked: sit on it, or do what one does with
/// such a thing, move it, delete it. The first two walk the member up to it.
/// The live server decides of all of them (live.py) and tells the others.
/// Build mode (Palette) is for furnishing at length; a click there keeps
/// its own meaning, and this box stays away.
///
/// A guest, whom the server does not know, may only sit, on their own page.
/// </summary>
public sealed partial class Objects
{
    /// <summary>How far from a piece one uses it, in tiles: the server's own limits. A cup may stand in the middle of a table.</summary>
    private const double Beside = 1, AtHand = 3;
    /// <summary>How long a word of what went wrong stays.</summary>
    private const double SaidMs = 4500;
    /// <summary>Between the box and the piece, and between it and the window's edge.</summary>
    private const double Gap = 8, Edge = 8;
    /// <summary>How far above the click the box may go to clear the piece, in tiles: a tree is higher than that.</summary>
    private const double Clear = 2.2;

    private readonly ObjectsOptions _options;
    private readonly Engine _engine;
    private readonly Table<string, Furnishing> _catalog = new Table<string, Furnishing>();
    private readonly Dom.HTMLElement _box, _name, _note, _bar, _barNote, _cancel;
    private readonly Dom.HTMLButtonElement _use, _move, _remove;
    /// <summary>The piece the box is of.</summary>
    private Shown? _shown;
    /// <summary>The piece one carries.</summary>
    private Hand? _hand;
    /// <summary>The seat the player has.</summary>
    private Mine? _mine;
    /// <summary>Counted, to know whether one stayed where they asked from.</summary>
    private double _moves;
    private int? _timer;

    private sealed class Shown
    {
        public readonly string Map, Id;
        public readonly Piece Piece;
        public readonly Furnishing Kind;
        public readonly ObjectsDeed? Does;
        /// <summary>The place one would sit on, or null to stand up.</summary>
        public double? Place;
        public Shown(string map, string id, Piece piece, Furnishing kind, ObjectsDeed? does) { Map = map; Id = id; Piece = piece; Kind = kind; Does = does; }
    }

    private sealed class Hand
    {
        public readonly string Map, Id;
        public readonly Piece Piece;
        /// <summary>The server has not answered yet.</summary>
        public bool Asking;
        public Hand(string map, string id, Piece piece) { Map = map; Id = id; Piece = piece; }
    }

    private sealed class Mine
    {
        public readonly string Map, Id;
        public readonly double Place;
        public Mine(string map, string id, double place) { Map = map; Id = id; Place = place; }
    }

    public Objects(ObjectsOptions options)
    {
        _options = options;
        _engine = options.Engine;
        Rows<Furnishing> catalog = options.Scene.BuildCatalog ?? new Rows<Furnishing>();
        for (int i = 0; i < catalog.Count; i++)
        {
            _catalog.Set(catalog[i].Key, catalog[i]);
        }

        _box = PanelDom.ById<Dom.HTMLElement>("village-object");
        _name = PanelDom.ById<Dom.HTMLElement>("village-object-name");
        _use = PanelDom.ById<Dom.HTMLButtonElement>("village-object-use");
        _move = PanelDom.ById<Dom.HTMLButtonElement>("village-object-move");
        _remove = PanelDom.ById<Dom.HTMLButtonElement>("village-object-delete");
        _note = PanelDom.ById<Dom.HTMLElement>("village-object-note");
        _bar = PanelDom.ById<Dom.HTMLElement>("village-hand");
        _barNote = PanelDom.ById<Dom.HTMLElement>("village-hand-note");
        _cancel = PanelDom.ById<Dom.HTMLElement>("village-hand-cancel");

        PanelDom.Listen(_use, "click", _ => Used());
        PanelDom.Listen(_move, "click", _ => Lift());
        PanelDom.Listen(_remove, "click", _ => Remove());
        PanelDom.Listen(_cancel, "click", _ => Drop());
        PanelDom.ListenAll("keydown", e => Pressed(Js.As<Dom.KeyboardEvent>(e)), false);
        PanelDom.Listen(options.Canvas, "pointerdown", _ => Head(null));
        PanelDom.ListenAll("resize", _ => Close(), false);
    }

    private void Pressed(Dom.KeyboardEvent e)
    {
        // A key is the player's own way: they no longer go where they clicked
        if (PanelDom.IsIn(e.target, "form, dialog, input, select"))
        {
            return;
        }

        Head(null);
        if (e.key != "Escape" || (_hand == null && _shown == null))
        {
            return;
        }

        Drop();
        Close();
        PanelDom.Focus(_options.Canvas);
    }

    // --- what is said ---

    private void Draw()
    {
        _bar.hidden = _hand == null && _timer == null;
        _cancel.hidden = _hand == null;
        _options.Change?.Invoke();
    }

    private void StopTimer()
    {
        if (_timer != null)
        {
            Js.Forget(_timer.Value);
        }

        _timer = null;
    }

    /// <summary>For a moment, or for as long as a piece is in hand.</summary>
    public void Say(string words, bool wrong = true)
    {
        StopTimer();
        _barNote.textContent = words;
        PanelDom.Toggle(_barNote, "data-wrong", wrong);
        if (_hand == null)
        {
            _timer = Js.Later(
                () =>
                {
                    _timer = null;
                    Draw();
                },
                SaidMs);
        }

        Draw();
    }

    private void Hush()
    {
        StopTimer();
        Draw();
    }

    // --- the box ---

    public void Close()
    {
        if (_shown == null)
        {
            return;
        }

        _shown = null;
        _box.hidden = true;
        _options.Change?.Invoke();
    }

    private void Note(string words)
    {
        _note.textContent = words;
        _note.hidden = false;
    }

    /// <summary>Where the places of a seat are, across its picture. The contract has a list for each; the scene has a number.</summary>
    private static Rows<double> PlacesOf(SeatPlan seat) => seat.Places;

    /// <summary>The places of a seat nobody is on, the player's own left out too.</summary>
    private Rows<int> Free(string map, string id, SeatPlan seat)
    {
        Group<double> taken = new Group<double>();
        ObjectsServer? server = _options.Server();
        Rows<ObjectsPerson> people = server == null ? new Rows<ObjectsPerson>() : server.People();
        for (int i = 0; i < people.Count; i++)
        {
            Rows<object>? on = people[i].Seat;
            if (on != null && Js.As<string>(on[0]) == id)
            {
                taken.Add(Js.As<double>(on[1]));
            }
        }

        if (_mine != null && IsMine(map, id))
        {
            taken.Add(_mine.Place);
        }

        Rows<int> free = new Rows<int>();
        int many = PlacesOf(seat).Count;
        for (int place = 0; place < many; place++)
        {
            if (!taken.Has(place))
            {
                free.Add(place);
            }
        }

        return free;
    }

    private bool IsMine(string map, string id) => _mine != null && _mine.Map == map && _mine.Id == id;

    private bool IsSeated(string id)
    {
        ObjectsServer? server = _options.Server();
        return server != null && server.People().Any(person => person.Seat != null && Js.As<string>(person.Seat[0]) == id);
    }

    /// <summary>The engine: a click on that piece, or on none.</summary>
    public void Select(string? id, string map, ObjectsClick at)
    {
        Close();
        Hush();
        Piece? piece = id == null ? null : _options.Piece(map, id);
        Furnishing? kind = piece == null ? null : _catalog.Get(piece.DefinitionKey);
        if (piece == null || kind == null || _hand != null || map != _options.Where().Map)
        {
            return;
        }

        bool known = _options.Server() != null;
        SeatPlan? seat = kind.Seat;
        if (seat == null && !known)
        {
            return;
        }

        ObjectsDeed? does = known && seat == null && _options.Deed != null ? _options.Deed(piece) : null;
        Shown shown = new Shown(map, piece.Id, piece, kind, does);
        _shown = shown;
        _name.textContent = kind.Name;
        _note.hidden = true;
        _use.disabled = false;
        _use.hidden = seat == null && kind.Act == null && does == null;
        if (seat != null)
        {
            bool here = IsMine(map, piece.Id);
            // Of a bench, the end one clicked on
            Rows<double> places = PlacesOf(seat);
            Rows<int> free = Free(map, piece.Id, seat)
                .Sort((a, b) => Math.Abs(piece.X + places[a] + 0.5 - at.X) - Math.Abs(piece.X + places[b] + 0.5 - at.X));
            bool none = free.Count == 0;
            shown.Place = here || none ? null : free[0];
            _use.textContent = here ? "Stand up" : none ? "Taken" : "Sit";
            _use.disabled = !here && none;
        }
        else if (does != null)
        {
            _use.textContent = does.Label;
        }
        else if (kind.Act != null)
        {
            _use.textContent = kind.Act.Label;
        }

        _move.hidden = _remove.hidden = !known;
        // The server would say no: said before they carry it across the place
        string? why = !known ? null : _options.Kept(map, piece) ?? (IsSeated(piece.Id) ? "seated" : null);
        bool refused = Js.Truthy(why);
        _move.disabled = _remove.disabled = refused;
        if (refused)
        {
            Note(Said(Palette.NotDone, why));
        }

        _box.hidden = false;
        PlaceBox(piece, kind, at);
        _options.Change?.Invoke();
    }

    /// <summary>Above the piece as it is drawn, or under it where there is no room.</summary>
    private void PlaceBox(Piece piece, Furnishing kind, ObjectsClick at)
    {
        double width = _box.offsetWidth, height = _box.offsetHeight;
        Box room = PanelDom.Room(_options.Canvas);
        double foot = piece.Y + piece.Height;
        double middle = at.Left + ((piece.X + (piece.Width / 2) - at.X) * at.Size);
        double above = at.Top + (Math.Max(foot - kind.Height - at.Y, -Clear) * at.Size) - Gap - height;
        double under = at.Top + ((foot - at.Y) * at.Size) + Gap;
        _box.style.left = Js.Text(Js.Round(Math.Max(Edge, Math.Min(middle - (width / 2), room.Width - width - Edge)))) + "px";
        _box.style.top = Js.Text(Js.Round(above >= Edge ? above : Math.Min(under, room.Height - height - Edge))) + "px";
    }

    // --- sitting ---

    /// <summary>Where a member on that seat is drawn (Seats), or null for no seat.</summary>
    public SeatPlace? PlaceOf(string map, string id, double place)
    {
        Piece? piece = _options.Piece(map, id);
        SeatPlan? seat = piece == null ? null : _catalog.Get(piece.DefinitionKey)?.Seat;
        if (piece == null || seat == null)
        {
            return null;
        }

        double? across = PlaceAt(PlacesOf(seat), place);
        if (across == null)
        {
            return null;
        }

        SeatPlace there = new SeatPlace();
        there.Map = map;
        there.X = piece.X + across.Value;
        there.Y = piece.Y + piece.Height - 1 - seat.Lift;
        there.Front = Bases.DepthOf(piece);
        there.Behind = seat.Behind;
        return there;
    }

    /// <summary>A place no seat has gives null, whatever a server said.</summary>
    [Template("{places}[{place}]")] private static extern double? PlaceAt(Rows<double> places, double place);

    private async Task Sit(string map, string id, double place)
    {
        double asked = _moves;
        ObjectsServer? connection = _options.Server();
        if (connection != null)
        {
            PanelAnswer answer = await connection.Sit(map, id, place);
            // They walked on while the answer came, and the server has seen it
            if (asked != _moves)
            {
                return;
            }

            if (Js.Truthy(answer.Error))
            {
                Stood();
                Say(NotSat(answer.Error));
                return;
            }
        }

        SeatPlace? there = PlaceOf(map, id, place);
        if (there == null)
        {
            return;
        }

        _mine = new Mine(map, id, place);
        Seats.Seat(_options.Who(), there);
        _options.Change?.Invoke();
    }

    /// <summary>They are on no seat any more. The server took them off it, when the page asks.</summary>
    public void Stood()
    {
        _mine = null;
        Seats.Seat(_options.Who(), null);
        _options.Change?.Invoke();
    }

    private async Task Stand()
    {
        ObjectsServer? connection = _options.Server();
        Mine? was = _mine;
        Stood();
        if (was != null && connection != null)
        {
            await connection.Sit(was.Map, null, null);
        }
    }

    private void Used()
    {
        if (_shown == null)
        {
            return;
        }

        Shown of = _shown;
        Close();
        if (of.Kind.Seat != null)
        {
            if (of.Place == null)
            {
                Stand();
                return;
            }

            double place = of.Place.Value;
            Go(of.Piece, of.Map, Beside, _ => Sit(of.Map, of.Piece.Id, place));
            return;
        }

        Go(of.Piece, of.Map, AtHand, there =>
        {
            if (of.Does != null)
            {
                of.Does.Run(there);
                return;
            }

            ObjectsServer? server = _options.Server();
            if (server != null)
            {
                server.Use(of.Map, there.Id);
            }

            if (_options.Act != null)
            {
                _options.Act(there, of.Kind.Act);
            }
        });
    }

    // --- moving, removing ---

    /// <summary>Lets go of the piece in hand.</summary>
    public void Drop()
    {
        if (_hand == null)
        {
            return;
        }

        _hand = null;
        BuildConfig config = new BuildConfig();
        config.Enabled = false;
        _engine.SetBuildMode(config);
        Hush();
    }

    private async Task Lift()
    {
        if (_shown == null)
        {
            return;
        }

        Shown of = _shown;
        Close();
        Head(null);
        // One does not carry what one sits on
        if (_mine != null && _mine.Id == of.Id)
        {
            await Stand();
        }

        if (_options.Piece(of.Map, of.Id) != of.Piece || _options.Where().Map != of.Map)
        {
            return;
        }

        _hand = new Hand(of.Map, of.Id, of.Piece);
        BuildConfig config = new BuildConfig();
        config.Enabled = true;
        config.Tool = "Move";
        config.Definition = of.Kind;
        config.Moving = of.Piece;
        config.SelectionKey = of.Kind.Key;
        _engine.SetBuildMode(config);
        Say(_options.Finger ? "Tap where it goes." : "Click where it goes. Escape lets go of it.", false);
    }

    private async Task Remove()
    {
        Shown? of = _shown;
        ObjectsServer? connection = _options.Server();
        if (of == null || connection == null)
        {
            return;
        }

        _move.disabled = _remove.disabled = _use.disabled = true;
        if (_mine != null && _mine.Id == of.Id)
        {
            await Stand();
        }

        PanelAnswer answer = await connection.Furnish(FurnishQuestion.Erase(of.Map, of.Id));
        if (_shown != of)
        {
            return;
        }

        if (!Js.Truthy(answer.Error))
        {
            Close();
            return;
        }

        _move.disabled = _remove.disabled = _use.disabled = false;
        Note(Palette.WhyNot(answer.Error));
    }

    // --- what the page asks ---

    /// <summary>As Drop(), when build mode is already somebody else's (Palette).</summary>
    public void LetGo()
    {
        _hand = null;
        Hush();
    }

    /// <summary>The engine: that tile was chosen for the piece in hand.</summary>
    public async Task Put(double x, double y)
    {
        Hand? of = _hand;
        ObjectsServer? connection = _options.Server();
        if (of == null || of.Asking)
        {
            return;
        }

        of.Asking = true;
        PanelAnswer answer = connection != null ? await connection.Furnish(FurnishQuestion.Move(of.Map, of.Id, x, y)) : PanelAnswer.Not("unreachable");
        of.Asking = false;
        if (_hand != of)
        {
            return;
        }

        if (!Js.Truthy(answer.Error))
        {
            Drop();
            return;
        }

        if (answer.Error == "unknown")
        {
            Drop();
        }

        Say(Palette.WhyNot(answer.Error));
    }

    /// <summary>The player made a step, or went through a door.</summary>
    public void Moved()
    {
        _moves++;
        Close();
        // A step takes one off the seat. The server saw the same step
        if (_mine != null)
        {
            Stood();
        }

        if (_errand != null)
        {
            Advance();
        }
    }

    /// <summary>Somebody furnished: what one was about to move or do may be gone.</summary>
    public void Changed()
    {
        if (_errand != null)
        {
            _errand.Way = null;
        }

        if (_shown != null && _options.Piece(_shown.Map, _shown.Id) != _shown.Piece)
        {
            Close();
        }

        if (_hand != null && _options.Piece(_hand.Map, _hand.Id) != _hand.Piece)
        {
            bool own = _hand.Asking;
            Drop();
            if (!own)
            {
                Say("Somebody else just moved that.");
            }
        }

        // Theirs is never moved under them, but for what a lost connection missed
        if (_mine != null)
        {
            SeatPlace? there = PlaceOf(_mine.Map, _mine.Id, _mine.Place);
            if (there != null)
            {
                Seats.Seat(_options.Who(), there);
            }
            else
            {
                Stood();
            }
        }
    }

    /// <summary>The server has the player on their tile again, and on no seat: they ask for theirs.</summary>
    public void Again()
    {
        if (_mine != null)
        {
            Sit(_mine.Map, _mine.Id, _mine.Place);
        }
    }

    [Template("({ id: {id}, key: {key}, use: {use}, note: {note} })")] private static extern object PieceState(string id, string key, string? use, string note);
    [Template("({ id: {id}, place: {place} })")] private static extern object SeatState(string id, double place);
    [Template("({ piece: {piece}, hand: {hand}, going: {going}, seat: {seat}, said: {said} })")]
    private static extern ObjectsState StateOf(object? piece, string? hand, bool going, object? seat, string said);

    public ObjectsState State
    {
        get
        {
            object? piece = _shown == null ? null
                : PieceState(_shown.Id, _shown.Piece.DefinitionKey, _use.hidden ? null : _use.textContent, _note.hidden ? "" : _note.textContent);
            object? seat = _mine == null ? null : SeatState(_mine.Id, _mine.Place);
            string? hand = _hand == null ? null : _hand.Id;
            return StateOf(piece, hand, _errand != null, seat, _bar.hidden ? "" : _barNote.textContent);
        }
    }

    /// <summary>Whether a piece is in hand.</summary>
    public bool Carrying => _hand != null;
}
