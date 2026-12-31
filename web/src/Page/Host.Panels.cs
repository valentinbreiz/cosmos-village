using System;
using System.Threading.Tasks;
using Dom = Transpose.Core.dom;

namespace Village;

// The panels: what each is made with, and what one opening does to the others
public sealed partial class Host
{
    /// <summary>What the pieces ask of the live server, made with it.</summary>
    private ObjectsServer? _server;

    /// <summary>The player as they are drawn: their id, a guest's too.</summary>
    private string? Me() => _me?.UserId;

    private static Task<PanelAnswer> Answered(Task<LiveAnswer>? asked) => Js.As<Task<PanelAnswer>>(asked ?? Unreachable());

    // --- the furniture ---

    private void ReadyPalette(Engine engine)
    {
        PaletteOptions options = new PaletteOptions();
        options.Engine = engine;
        options.Scene = _scene;
        options.Canvas = _canvas;
        options.Finger = _finger;
        options.Where = () => new PalettePlace(_view.MapId, IsOutdoors());
        options.Has = (map, id) => _furniture.Has(map, id);
        options.Ask = question => Answered(_live?.Furnish(question));
        // On the parcel one has, while it has none
        options.Houses = () =>
        {
            Plot? own = _parcels.Mine;
            return own != null && !_houses.On(own.Id) && IsOutdoors() ? _houses.Looks : new Rows<Furnishing>();
        };
        options.IsHouse = id => _houses.PlotOf(id) != null;
        options.Build = house => Answered(_live?.Build(house));
        options.Grounds = _paint.Grounds;
        options.Wall = (map, id) => _paint.WallAt(map, id);
        options.MayPaint = MayPaint;
        options.Paint = stroke => Answered(_live?.Paint(stroke));
        options.Change = ChangedPalette;
        _palette = new Palette(options);
    }

    private bool MayPaint()
    {
        Map? map = _maps.Get(_view.MapId);
        return Js.Truthy(_live?.Info?.Paint) && map != null && (Paint.PaintAreas(map, "Paint") ?? new Rows<Box>()).Count > 0;
    }

    private void ChangedPalette()
    {
        Palette? palette = _palette;
        if (palette == null)
        {
            return;
        }

        _view.Build.Open = palette.Opened;
        _view.Build.Tool = palette.Opened ? palette.Tool : null;
        _view.Build.Item = palette.Item ?? null;
        // The panel has the engine now: nothing else is in hand
        if (palette.Opened)
        {
            _objects?.Close();
            _meeting?.Close();
            _objects?.LetGo();
            _bag?.Close();
            _body?.Close();
        }

        OfferThings();
        DrawPlace();
    }

    /// <summary>Whether the member may furnish that map: in a house, whoever lives there; in the dungeon of the castle, nobody.</summary>
    private bool IsTheirs(string mapId)
    {
        Plot? plot = _houses.PlotOfRoom(mapId);
        return _maps.Get(mapId)?.Closed != true && (plot == null || IsHome(plot));
    }

    /// <summary>Whether the member may furnish: anyone the live server knows, where it can keep what they do.</summary>
    private void OfferPalette()
    {
        bool offered = _view.Live == "live" && Js.Truthy(_live?.Info?.Furniture);
        _view.Build.Offered = offered;
        // The engine lets a piece be put anywhere on a map one may edit
        Rows<Map> maps = _maps.Values();
        for (int i = 0; i < maps.Count; i++)
        {
            maps[i].CanEdit = (offered || _palette?.Opened == true) && IsTheirs(maps[i].Id);
        }

        if (!IsTheirs(_view.MapId))
        {
            _palette?.Close();
        }

        _palette?.Offer(offered && IsTheirs(_view.MapId));
        // Another tab has the village now. A connection that only dropped
        // comes back, and the panel stays for it
        if (_view.Live == "elsewhere" || _view.Live == "refused")
        {
            _palette?.Close();
            _objects?.Drop();
        }

        OfferThings();
        // What the box offers is the server's to do
        _objects?.Close();
        OfferPaint();
    }

    // --- a piece one clicks on ---

    private void ReadyObjects(Engine engine)
    {
        ObjectsOptions options = new ObjectsOptions();
        options.Engine = engine;
        options.Scene = _scene;
        options.Canvas = _canvas;
        options.Piece = (map, id) => _furniture.PieceOf(map, id);
        options.Finger = _finger;
        options.Who = () => Js.As<string>(Me());
        options.Where = () => new ObjectsPlace(_view.MapId, _view.X, _view.Y);
        options.Kept = WhyKept;
        options.Server = () => _view.Build.Offered ? _server : null;
        options.Deed = piece => _bag?.At(piece);
        options.Act = (piece, act) =>
        {
            _near.ShowUse(Me(), act);
            if (_arcade.Is(piece))
            {
                NetPage.Loose(_arcade.Play(piece));
            }
        };
        options.Change = () => { _view.Object = _objects?.State; };
        _objects = new Objects(options);
    }

    /// <summary>Why a piece is not the player's to move, or null.</summary>
    private string? WhyKept(string map, Piece piece)
    {
        if (piece.Rooted == true)
        {
            return "rooted";
        }

        if (_maps.Get(map)?.Closed == true)
        {
            return "closed";
        }

        Plot? plot = _houses.PlotOfRoom(map);
        if (plot != null)
        {
            string? state = _parcels.State(plot);
            return state == "theirs" ? "home" : state == "free" ? "empty" : null;
        }

        return _parcels.Kept(map, piece) ? "parcel" : null;
    }

    private static ObjectsServer ServerOf(Live live)
    {
        ObjectsServer server = new ObjectsServer();
        server.People = () => Js.As<Rows<ObjectsPerson>>(live.People);
        server.Sit = (map, piece, place) => Answered(live.Sit(map, piece, place));
        server.Use = (map, piece) => live.Use(map, piece);
        server.Furnish = question => Answered(live.Furnish(question));
        return server;
    }

    // --- what one carries ---

    private void ReadyBag()
    {
        BagOptions options = new BagOptions();
        options.Canvas = _canvas;
        options.Room = _scene.Items?.Room ?? 0;
        options.Where = () => new BagPlace(_view.MapId, _view.X, _view.Y);
        options.Ask = change => _live != null ? _live.Item(change) : Unreachable();
        options.Walk = WalkToHeap;
        options.Say = words => _objects?.Say(words);
        options.Free = () => _palette?.Opened != true && _objects?.Carrying != true && !_large.open && !_arcade.Open;
        options.Finger = _finger;
        options.Pieces = () => _furniture.Of(_view.MapId);
        options.Wait = () => Acts.UntilShown(Me());
        options.OnFeels = feels =>
        {
            Stride.Hasten(feels.Fast ?? 0);
            Items.Shrink(Me(), feels.Small ?? 0);
        };
        options.OnOpen = () =>
        {
            _palette?.Close();
            _objects?.Close();
            _body?.Close();
        };
        options.OnChange = () =>
        {
            _view.Bag = _bag?.State;
            DrawPanels();
        };
        _bag = new BagKeeper(options);
        // The engine has decoded it already: this is the same address
        string? address = _scene.BuildCatalogImageUrl;
        if (address != null && address != "")
        {
            NetPage.Loose(ShowAtlas(address));
        }
    }

    /// <summary>A thing that lies there takes a tile, as a member does.</summary>
    private void WalkToHeap(string map, Func<Heap?> find, Func<Heap, Task> then)
    {
        Heap? found = null;
        _objects?.Walk(map, () =>
        {
            found = find();
            return found == null ? null : Box.Of(found.X, found.Y, 1, 1);
        }, Items.Reach, _ => NetPage.Loose(then(Js.As<Heap>(found))));
    }

    /// <summary>The picture of all things, once it is there. Without it each is a disc.</summary>
    private async Task ShowAtlas(string address)
    {
        try
        {
            Table<string, string> found = await Atlas.ResolvePreviewImages(Rows.Of<string?>(address));
            Photo image = new Photo();
            PanelDom.Load(image, found.Get(address));
            await HostPage.Decode(image);
            Items.ShowThings(image);
            Animals.ShowAnimals(image);
            _bag?.Draw();
            _body?.Draw();
        }
        catch (Exception)
        {
            // Then none is shown
        }
    }

    /// <summary>The bag or what one is: one at a time, where the card of a place is.</summary>
    private void DrawPanels()
    {
        PanelDom.Toggle(_canvas.parentElement, "data-bag", _bag?.Opened == true || _body?.Opened == true);
        if (_bag != null)
        {
            DrawPlace();
        }
    }

    /// <summary>What the player is told of what is at hand: they pick it up by a key, or by a finger on it.</summary>
    private void OfferThings()
    {
        LiveInfo? info = _live?.Info;
        bool may = _view.Live == "live" && info != null && Js.Truthy(info.Items);
        _bag?.Offer(may);
        _body?.Offer(may && info != null && Js.Truthy(info.Body));
        Items.OfferThings(may && _palette?.Opened != true ? (_finger ? "" : "E") : null);
    }

    // --- how one is ---

    private void ReadyBody()
    {
        BodyEvents on = new BodyEvents();
        on.Open = () =>
        {
            _palette?.Close();
            _objects?.Close();
            _bag?.Close();
        };
        on.Change = () =>
        {
            _view.Body = _body?.State;
            DrawPanels();
        };
        on.Empty = empty =>
        {
            Stride.Starve(empty);
            if (empty)
            {
                _objects?.Say("Your stomach is empty: no sprint, and you lose hearts as you go. With none left you are a ghost.");
            }
        };
        on.Ghost = ghost =>
        {
            Ghosts.Become(Me(), ghost, ghost ? 0 : Acts.UntilEaten(Me()));
            if (ghost)
            {
                _objects?.Say("You have no heart left: you are a ghost until you eat something.");
            }
        };
        _body = new BodyKeeper(on);
    }

    // --- the animals ---

    private void ReadyMeeting()
    {
        _meeting = new Meeting(
            canvas: _canvas,
            where: () => new MeetingPlace(_view.MapId, _view.X, _view.Y),
            may: () => _view.Live == "live" && Js.Truthy(_live?.Info?.Animals),
            has: Carries,
            held: () => _bag?.State.On.Hand,
            hold: Hold,
            named: NameOf,
            ask: change => Js.As<Task<AnimalAnswer>>(_live != null ? _live.Animal(change) : Unreachable()),
            walk: (map, find, reach, then) => _objects?.Walk(map, () => find(), reach, _ => NetPage.Loose(then())),
            say: words => _objects?.Say(words),
            gained: got => Items.SayGained(Js.Keys(got).Map(key => "+" + Js.TextOf(Js.Field<object>(got, key)) + " " + NameOf(key)).Join(", ")));
    }

    private bool Carries(string key)
    {
        if (_bag == null)
        {
            return false;
        }

        BagState state = _bag.State;
        return state.On.Hand == key || Js.Has(state.Bag, key);
    }

    /// <summary>Puts that thing in the player's hand: whether it is there.</summary>
    private async Task<bool> Hold(string key)
    {
        if (_live == null)
        {
            return true;
        }

        LiveAnswer answer = await _live.Item(new HostWear { Map = _view.MapId, Do = "wear", Key = key });
        return !Js.Truthy(answer.Error);
    }

    private static string NameOf(string key) => Items.KindOf(key)?.Name ?? key;
}

/// <summary>What is asked of the live server to have a thing in the hand.</summary>
[Transpose.ObjectLiteral]
internal sealed class HostWear
{
    [Transpose.Name("map")] public string Map = "";
    [Transpose.Name("do")] public string Do = "";
    [Transpose.Name("key")] public string Key = "";
}
