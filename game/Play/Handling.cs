using System;
using System.Threading.Tasks;
using Transpose;

namespace Village;

/// <summary>A click on the village: where on the canvas (Left, Top), and on the map in tiles (X, Y) of Size pixels each.</summary>
public sealed class MapClick
{
    public readonly double Left, Top, X, Y, Size;
    public MapClick(double left, double top, double x, double y, double size) { Left = left; Top = top; X = x; Y = y; Size = size; }
}

/// <summary>What one does at a piece with what one carries.</summary>
public sealed class PieceDeed
{
    public readonly string Label;
    public readonly Action<Piece> Run;
    public PieceDeed(string label, Action<Piece> run) { Label = label; Run = run; }
}

/// <summary>What one may do with the piece one chose.</summary>
public sealed class PieceOffer
{
    public readonly string Map;
    public readonly Piece Piece;
    public readonly Furnishing Kind;
    public readonly PieceDeed? Deed;
    /// <summary>The place one would sit on, or null to stand up.</summary>
    public double? Place;
    /// <summary>What using it is called, or null where there is nothing to do with it.</summary>
    public string? Use;
    public bool CanUse = true;
    /// <summary>The server knows the player: they may ask to move it, unless it is kept.</summary>
    public bool IsMovable, IsKept;
    /// <summary>An answer of the server is waited for.</summary>
    public bool IsAsking;
    /// <summary>Why something is not possible, or "".</summary>
    public string Note = "";
    public PieceOffer(string map, Piece piece, Furnishing kind, PieceDeed? deed) { Map = map; Piece = piece; Kind = kind; Deed = deed; }
}

/// <summary>What shows what one does with a piece: a box beside it, and a bar for what is in hand.</summary>
public interface IPieceView
{
    /// <summary>Whose it is, before anything else is asked of it.</summary>
    void Serve(Handling handling);
    void Open(PieceOffer offer, MapClick at);
    /// <summary>What may be done with it changed.</summary>
    void Draw(PieceOffer offer);
    void Close();
    void DrawBar(Notice notice, bool carrying);
}

/// <summary>What Handling is made with.</summary>
public sealed class HandlingOptions
{
    public Engine Engine = null;
    public Scene Scene = null;
    /// <summary>(map, id): that piece as it is shown now, or null. Another object once it was moved (Furniture).</summary>
    public Func<string, string, Piece?> Piece = null;
    /// <summary>Whether the player steers with a finger.</summary>
    public bool Finger;
    /// <summary>What they point with where there is neither a finger nor a mouse, or null.</summary>
    public Stick? Stick;
    /// <summary>The map they are on: asked for with a stick alone.</summary>
    public Func<Map>? Ground;
    /// <summary>Who says something for a moment, or null where the bar of the view does.</summary>
    public Action<string>? Told;
    /// <summary>The id the player is drawn under.</summary>
    public Func<string> Who = null;
    /// <summary>Where they stand.</summary>
    public Func<LivePlace> Where = null;
    /// <summary>(map, piece): why it is not the player's to move (Refusals.Furnish), or null.</summary>
    public Func<string, Piece, string?> Kept = null;
    /// <summary>Who takes the player up to a piece.</summary>
    public Walker Walker = null;
    /// <summary>The live server, or null when it keeps nothing of what this player does: a guest, or no answer.</summary>
    public Func<Live?> Server = null;
    /// <summary>What they do there with what they carry, before what one does with such a piece, or null.</summary>
    public Func<Piece, PieceDeed?>? Deed;
    /// <summary>The player does something with that piece.</summary>
    public Action<Piece, PieceAct?>? Act;
    /// <summary>What is shown changed.</summary>
    public Action? Change;
}

/// <summary>The piece shown, for a test to read.</summary>
[ObjectLiteral]
public sealed class PieceShown
{
    [Name("id")] public string Id = "";
    [Name("key")] public string Key = "";
    [Name("use")] public string? Use;
    [Name("note")] public string Note = "";
}

/// <summary>The seat the player has.</summary>
[ObjectLiteral]
public sealed class SeatTaken
{
    [Name("id")] public string Id = "";
    [Name("place")] public double Place;
}

/// <summary>What is shown and done, for a test to read: a plain object.</summary>
[ObjectLiteral]
public sealed class HandlingState
{
    [Name("piece")] public PieceShown? Piece;
    [Name("hand")] public string? Hand;
    [Name("going")] public bool Going;
    [Name("seat")] public SeatTaken? Seat;
    [Name("said")] public string Said = "";
}

/// <summary>
/// What one does with a piece of furniture one chose (objects.js): sit on it, or
/// do what one does with such a thing, move it, delete it. The first two walk
/// the member up to it. The live server decides of all of them (live.py) and
/// tells the others.
///
/// Build mode (Builder) is for furnishing at length; a click there keeps its own
/// meaning, and nothing is offered here.
///
/// A guest, whom the server does not know, may only sit, for themselves.
/// </summary>
public sealed class Handling
{
    /// <summary>How far from a piece one uses it, in tiles: the server's own limits. A cup may stand in the middle of a table.</summary>
    private const double Beside = 1, AtHand = 3;

    private readonly HandlingOptions _options;
    private readonly IPieceView _view;
    private readonly Engine _engine;
    private readonly Notice _notice;
    private readonly Table<string, Furnishing> _catalog = new Table<string, Furnishing>();
    private PieceOffer? _offer;
    /// <summary>The piece one carries.</summary>
    private Hand? _hand;
    /// <summary>The seat the player has.</summary>
    private Seated? _mine;
    /// <summary>Counted, to know whether one stayed where they asked from.</summary>
    private double _moves;

    private sealed class Hand
    {
        public readonly string Map, Id;
        public readonly Piece Piece;
        /// <summary>The server has not answered yet.</summary>
        public bool Asking;
        public Hand(string map, Piece piece) { Map = map; Id = piece.Id; Piece = piece; }
    }

    private sealed class Seated
    {
        public readonly string Map, Id;
        public readonly double Place;
        public Seated(string map, string id, double place) { Map = map; Id = id; Place = place; }
        public bool IsOn(string map, string id) => Map == map && Id == id;
    }

    public Handling(HandlingOptions options, IPieceView view)
    {
        _options = options;
        _view = view;
        _engine = options.Engine;
        _notice = new Notice(() => _hand != null, DrawBar);
        Aim = options.Stick == null || options.Ground == null ? null : new Aim(_engine, options.Ground, options.Where);
        Rows<Furnishing> catalog = options.Scene.BuildCatalog ?? new Rows<Furnishing>();
        for (int i = 0; i < catalog.Count; i++)
        {
            _catalog.Set(catalog[i].Key, catalog[i]);
        }

        view.Serve(this);
    }

    private void Changed() => _options.Change?.Invoke();

    private void DrawBar()
    {
        _view.DrawBar(_notice, _hand != null);
        Changed();
    }

    /// <summary>For a moment, or for as long as a piece is in hand.</summary>
    public void Say(string words, bool wrong = true)
    {
        if (_options.Told != null)
        {
            _options.Told(words);
        }
        else
        {
            _notice.Say(words, wrong);
        }
    }

    /// <summary>What a stick puts the piece in hand with, or null where there is a pointer. And what one does with it.</summary>
    public Aim? Aim { get; }
    public string Hint => _options.Stick == null ? "" : _options.Stick.Yes + ": put it there. Hold " + _options.Stick.Area + " for small steps. " + _options.Stick.No + ": let go of it.";

    // --- what is offered ---

    public void Close()
    {
        if (_offer == null)
        {
            return;
        }

        _offer = null;
        _view.Close();
        Changed();
    }

    /// <summary>The places of a seat nobody is on, the player's own left out too.</summary>
    private Rows<int> Free(string map, string id, SeatPlan seat)
    {
        Group<double> taken = new Group<double>();
        Live? server = _options.Server();
        Rows<LivePerson> people = server == null ? new Rows<LivePerson>() : server.People;
        for (int i = 0; i < people.Count; i++)
        {
            Rows<object>? on = people[i].Seat;
            if (on != null && Js.As<string>(on[0]) == id)
            {
                taken.Add(Js.As<double>(on[1]));
            }
        }

        if (_mine != null && _mine.IsOn(map, id))
        {
            taken.Add(_mine.Place);
        }

        Rows<int> free = new Rows<int>();
        for (int place = 0; place < seat.Places.Count; place++)
        {
            if (!taken.Has(place))
            {
                free.Add(place);
            }
        }

        return free;
    }

    private bool IsSeated(string id)
    {
        Live? server = _options.Server();
        return server != null && server.People.Any(person => person.Seat != null && Js.As<string>(person.Seat[0]) == id);
    }

    /// <summary>The engine: a click on that piece, or on none.</summary>
    public void Select(string? id, string map, MapClick at)
    {
        Close();
        _notice.Hush();
        Piece? piece = id == null ? null : _options.Piece(map, id);
        _offer = piece == null || map != _options.Where().Map ? null : OfferOf(map, piece, at.X);
        if (_offer != null)
        {
            _view.Open(_offer, at);
            Changed();
        }
    }

    /// <summary>What they may do with a piece of the map they are on, from where they stand, or null for nothing.</summary>
    public PieceOffer? OfferAt(Piece piece)
    {
        LivePlace here = _options.Where();
        return OfferOf(Js.Sure(here.Map), piece, here.X + 0.5);
    }

    /// <summary>`x`: where on the map one means, of a seat with several places.</summary>
    private PieceOffer? OfferOf(string map, Piece piece, double x)
    {
        Furnishing? kind = _catalog.Get(piece.DefinitionKey);
        bool known = _options.Server() != null;
        if (kind == null || _hand != null || (kind.Seat == null && !known))
        {
            return null;
        }

        PieceOffer offer = new PieceOffer(map, piece, kind, known && kind.Seat == null && _options.Deed != null ? _options.Deed(piece) : null);
        if (kind.Seat != null)
        {
            OfferSeat(offer, kind.Seat, x);
        }
        else
        {
            offer.Use = offer.Deed != null ? offer.Deed.Label : kind.Act?.Label;
        }

        // The server would say no: said before they carry it across the place
        string? why = !known ? null : _options.Kept(map, piece) ?? (IsSeated(piece.Id) ? "seated" : null);
        offer.IsMovable = known;
        offer.IsKept = Js.Truthy(why);
        offer.Note = offer.IsKept ? Refusals.Furnish.Of(why) : "";
        return offer;
    }

    /// <summary>To sit, of a bench on the end one clicked, or to stand up.</summary>
    private void OfferSeat(PieceOffer offer, SeatPlan seat, double x)
    {
        bool here = _mine != null && _mine.IsOn(offer.Map, offer.Piece.Id);
        Rows<double> places = seat.Places;
        double left = offer.Piece.X + 0.5;
        Rows<int> free = Free(offer.Map, offer.Piece.Id, seat).Sort((a, b) => Math.Abs(left + places[a] - x) - Math.Abs(left + places[b] - x));
        bool none = free.Count == 0;
        offer.Place = here || none ? null : free[0];
        offer.Use = here ? "Stand up" : none ? "Taken" : "Sit";
        offer.CanUse = here || !none;
    }

    // --- sitting ---

    /// <summary>Where a member on that seat is drawn (Seats), or null for no seat.</summary>
    private SeatPlace? PlaceOf(string map, string id, double place)
    {
        Piece? piece = _options.Piece(map, id);
        return Seats.PlaceOn(map, piece, piece == null ? null : _catalog.Get(piece.DefinitionKey), place);
    }

    private async Task Sit(string map, string id, double place)
    {
        double asked = _moves;
        Live? server = _options.Server();
        if (server != null)
        {
            LiveAnswer answer = await server.Sit(map, id, place);
            // They walked on while the answer came, and the server has seen it
            if (asked != _moves)
            {
                return;
            }

            if (Js.Truthy(answer.Error))
            {
                Stood();
                Say(Refusals.Sit.Of(answer.Error));
                return;
            }
        }

        SeatPlace? there = PlaceOf(map, id, place);
        if (there == null)
        {
            return;
        }

        _mine = new Seated(map, id, place);
        Seats.Seat(_options.Who(), there);
        Changed();
    }

    /// <summary>They are on no seat any more. The server took them off it, when it is told from outside.</summary>
    public void Stood()
    {
        _mine = null;
        Seats.Seat(_options.Who(), null);
        Changed();
    }

    private async Task Stand()
    {
        Live? server = _options.Server();
        Seated? was = _mine;
        Stood();
        if (was != null && server != null)
        {
            await server.Sit(was.Map, null, null);
        }
    }

    /// <summary>The player does what is offered: sits, stands up, or uses the piece.</summary>
    public void Use()
    {
        PieceOffer? of = _offer;
        if (of != null)
        {
            Close();
            UseAt(of);
        }
    }

    /// <summary>The same with what was offered of a piece, without a box.</summary>
    public void UseAt(PieceOffer of)
    {
        if (of.Kind.Seat == null)
        {
            WalkTo(of.Piece, of.Map, AtHand, there => Do(of, there));
        }
        else if (of.Place == null)
        {
            NetPage.Loose(Stand());
        }
        else
        {
            double place = Js.Sure(of.Place);
            WalkTo(of.Piece, of.Map, Beside, _ => NetPage.Loose(Sit(of.Map, of.Piece.Id, place)));
        }
    }

    private void Do(PieceOffer of, Piece there)
    {
        if (of.Deed != null)
        {
            of.Deed.Run(there);
            return;
        }

        _options.Server()?.Use(of.Map, there.Id);
        _options.Act?.Invoke(there, of.Kind.Act);
    }

    // --- walking ---

    private void WalkTo(Piece piece, string map, double reach, Action<Piece> then)
    {
        _options.Walker.Walk(map, () => _options.Piece(map, piece.Id), reach, there => then(Js.As<Piece>(there)));
    }

    /// <summary>The player goes their own way: no longer where they clicked.</summary>
    public void StopWalking() => _options.Walker.Stop();

    // --- moving, removing ---

    /// <summary>Lets go of the piece in hand.</summary>
    public void Drop()
    {
        if (_hand == null)
        {
            return;
        }

        _hand = null;
        Aim?.End();
        _engine.SetBuildMode(new BuildConfig { Enabled = false });
        _notice.Hush();
    }

    /// <summary>As Drop(), when build mode is already somebody else's (Builder).</summary>
    public void LetGo()
    {
        _hand = null;
        Aim?.End();
        _notice.Hush();
    }

    private bool IsUnderMe(Piece piece) => _mine != null && _mine.Id == piece.Id;

    /// <summary>The player takes the piece in hand.</summary>
    public async Task Lift()
    {
        PieceOffer? of = _offer;
        if (of == null)
        {
            return;
        }

        Close();
        StopWalking();
        // One does not carry what one sits on. Without a seat nothing is waited
        // for: the next click may be where it goes
        if (IsUnderMe(of.Piece))
        {
            await Stand();
        }

        if (_options.Piece(of.Map, of.Piece.Id) != of.Piece || _options.Where().Map != of.Map)
        {
            return;
        }

        _hand = new Hand(of.Map, of.Piece);
        _engine.SetBuildMode(new BuildConfig { Enabled = true, Tool = "Move", Definition = of.Kind, Moving = of.Piece, SelectionKey = of.Kind.Key });
        if (Aim != null)
        {
            Aim.Carry(of.Piece);
        }
        else
        {
            Say(_options.Finger ? "Tap where it goes." : "Click where it goes. Escape lets go of it.", false);
        }
    }

    /// <summary>The player deletes the piece.</summary>
    public async Task Remove()
    {
        PieceOffer? of = _offer;
        Live? server = _options.Server();
        if (of == null || server == null)
        {
            return;
        }

        of.IsAsking = true;
        _view.Draw(of);
        if (IsUnderMe(of.Piece))
        {
            await Stand();
        }

        LiveAnswer answer = await server.Furnish(FurnishQuestion.Erase(of.Map, of.Piece.Id));
        if (_offer != of)
        {
            return;
        }

        if (!Js.Truthy(answer.Error))
        {
            Close();
            return;
        }

        of.IsAsking = of.IsKept = false;
        of.CanUse = true;
        of.Note = Refusals.Furnish.Of(answer.Error);
        _view.Draw(of);
    }

    /// <summary>The engine: that tile was chosen for the piece in hand.</summary>
    public async Task Put(double x, double y)
    {
        Hand? of = _hand;
        if (of == null || of.Asking)
        {
            return;
        }

        of.Asking = true;
        LiveAnswer answer = await (_options.Server()?.Furnish(FurnishQuestion.Move(of.Map, of.Id, x, y)) ?? LiveAnswer.None());
        of.Asking = false;
        if (_hand != of)
        {
            return;
        }

        if (!Js.Truthy(answer.Error) || answer.Error == "unknown")
        {
            Drop();
        }

        if (Js.Truthy(answer.Error))
        {
            Say(Refusals.Furnish.Of(answer.Error));
        }
    }

    // --- what happens around ---

    /// <summary>The player made a step, or went through a door.</summary>
    public void Moved()
    {
        _moves++;
        // Nobody walks with a panel over the map: with a stick, it is the end of the step one was making
        if (_options.Stick == null)
        {
            Close();
        }

        // A step takes one off the seat. The server saw the same step
        if (_mine != null)
        {
            Stood();
        }
    }

    /// <summary>Somebody furnished: what one was about to move or do may be gone.</summary>
    public void Furnished()
    {
        if (_offer != null && _options.Piece(_offer.Map, _offer.Piece.Id) != _offer.Piece)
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
        if (_mine == null)
        {
            return;
        }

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

    /// <summary>The server has the player on their tile again, and on no seat: they ask for theirs.</summary>
    public void Again()
    {
        if (_mine != null)
        {
            NetPage.Loose(Sit(_mine.Map, _mine.Id, _mine.Place));
        }
    }

    /// <summary>Whether a piece is in hand.</summary>
    public bool IsCarrying => _hand != null;

    /// <summary>Whether there is something to let go of, or to close.</summary>
    public bool IsBusy => _hand != null || _offer != null;

    public HandlingState State => new HandlingState
    {
        Piece = _offer == null ? null : new PieceShown { Id = _offer.Piece.Id, Key = _offer.Piece.DefinitionKey, Use = _offer.Use, Note = _offer.Note },
        Hand = _hand?.Id,
        Going = _options.Walker.IsGoing,
        Seat = _mine == null ? null : new SeatTaken { Id = _mine.Id, Place = _mine.Place },
        Said = _notice.IsShown ? _notice.Words : "",
    };
}
