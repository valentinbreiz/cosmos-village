using System;
using System.Threading.Tasks;
using Transpose;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>What the panel is made with.</summary>
public sealed class PaletteOptions
{
    public Engine Engine = null;
    public Scene Scene = null;
    /// <summary>The canvas of the village, which gets the keys back.</summary>
    public Dom.HTMLCanvasElement Canvas = null;
    /// <summary>Whether the page is steered with a finger.</summary>
    public bool Finger;
    /// <summary>The map one stands on.</summary>
    public Func<PalettePlace> Where = null;
    /// <summary>(map, id): whether that is a piece of furniture.</summary>
    public Func<string, string, bool> Has = null;
    /// <summary>Asks the live server.</summary>
    public Func<FurnishQuestion, Task<PanelAnswer>> Ask = null;
    /// <summary>Those one may build now, as pieces: none without a parcel.</summary>
    public Func<Rows<Furnishing>> Houses = null;
    /// <summary>Whether that is one a member built.</summary>
    public Func<string, bool> IsHouse = null;
    /// <summary>Asks the live server for one: the error "pieces", with their count, while some stand there.</summary>
    public Func<HouseQuestion, Task<PanelAnswer>> Build = null;
    /// <summary>What one paints the ground with.</summary>
    public Rows<PaintGround> Grounds = new Rows<PaintGround>();
    /// <summary>Whether one may paint on this map.</summary>
    public Func<bool> MayPaint = null;
    /// <summary>(map, id): the tile of a wall, or null for anything else.</summary>
    public Func<string, string, Spot?> Wall = null;
    /// <summary>Asks the live server for a stroke.</summary>
    public Func<PaintQuestion, Task<PanelAnswer>> Paint = null;
    /// <summary>The panel opened, closed, or another tool was taken.</summary>
    public Action? Change;
}

/// <summary>The map one stands on, as the panel asks for it.</summary>
public sealed class PalettePlace
{
    public readonly string Id;
    public readonly bool Outdoors;
    public PalettePlace(string id, bool outdoors) { Id = id; Outdoors = outdoors; }
}

/// <summary>
/// Build mode (palette.js): the panel a member furnishes the village from.
///
/// The engine does the rest (SetBuildMode): it draws the piece under the
/// pointer, green where it fits and red where it does not, finds the one that
/// is clicked, and says which tile was chosen. The live server then decides
/// (live.py), and everyone's page shows the change, this one's included: it
/// is not drawn before the server said yes.
///
/// Whoever has a parcel without a house finds the houses there too. One is
/// placed as a piece is, on that parcel alone (houses.js), and takes the place
/// of what stands there: the server counts it, and it is asked once.
///
/// And two tools paint, where the member may: the ground, and walls. They are
/// drawn in strokes, which the engine shows as they are made (paint.js), and
/// the panel lists the grounds or the walls in place of the pieces.
/// </summary>
public sealed partial class Palette
{
    /// <summary>The largest a piece is shown in the panel, in pixels.</summary>
    private const double Preview = 56;
    /// <summary>A house is shown at half its size, whatever that is: they compare.</summary>
    private const double HouseScale = 0.5;
    private const string Every = "Everything", Houses = "Houses";

    private readonly PaletteOptions _options;
    private readonly Engine _engine;
    private readonly Scene _scene;
    private readonly Rows<Choice> _catalog;
    private readonly Dom.HTMLElement _open, _panel, _note, _items, _sure, _find;
    private readonly Dom.HTMLSelectElement _kind;
    private readonly Dom.HTMLInputElement _search;
    private readonly Rows<Dom.HTMLElement> _tools;
    /// <summary>What the two tools paint with, and the one each had last.</summary>
    private readonly Table<string, Rows<Choice>> _paints = new Table<string, Rows<Choice>>();
    private readonly Table<string, Choice> _last = new Table<string, Choice>();
    private bool _opened, _offered;
    /// <summary>The houses among the pieces, as last asked.</summary>
    private Rows<Choice> _lots = new Rows<Choice>();
    /// <summary>The house that waits for a yes: some pieces go with it.</summary>
    private HouseQuestion? _pending;
    private string _tool = "Pan";
    private Choice? _item;
    /// <summary>An address -> the picture pieces are cut from, or null, once it came.</summary>
    private readonly Table<string, Task<Photo?>> _atlases = new Table<string, Task<Photo?>>();

    /// <summary>A line of the panel: a piece of the catalog, a house, a ground or a wall. The very object of the scene for the first two, which the engine gets.</summary>
    [ObjectLiteral]
    private sealed class Choice
    {
        /// <summary>"" for the ground as it was built.</summary>
        [Name("key")] public string Key = "";
        [Name("name")] public string Name = "";
        [Name("category")] public string? Category;
        [Name("x")] public double X;
        [Name("y")] public double Y;
        [Name("width")] public double Width;
        [Name("height")] public double Height;
        [Name("house")] public HousePlan? House;
        [Name("tile")] public string? Tile;
        [Name("wallSet")] public WallSet? WallSet;

        [Template("({ key: \"\", name: \"Original ground\" })")] public static extern Choice AsBuilt();
        [Template("Object.assign({}, {ground}, { width: 1, height: 1 })")] public static extern Choice Of(PaintGround ground);
        [Template("({ key: {key}, name: {name}, wallSet: {wallSet} })")] public static extern Choice OfWall(string key, string name, WallSet wallSet);
        /// <summary>Of a ground, the tile the engine shows under the pointer.</summary>
        [Template("({ key: {key}, footprintWidth: 1, footprintHeight: 1 })")] public static extern Furnishing Brush(string key);
    }

    public Palette(PaletteOptions options)
    {
        _options = options;
        _engine = options.Engine;
        _scene = options.Scene;
        _catalog = Js.As<Rows<Choice>?>(_scene.BuildCatalog) ?? new Rows<Choice>();
        _open = PanelDom.ById<Dom.HTMLElement>("village-build-open");
        _panel = PanelDom.ById<Dom.HTMLElement>("village-build");
        _note = PanelDom.ById<Dom.HTMLElement>("village-build-note");
        _kind = PanelDom.ById<Dom.HTMLSelectElement>("village-build-kind");
        _search = PanelDom.ById<Dom.HTMLInputElement>("village-build-search");
        _items = PanelDom.ById<Dom.HTMLElement>("village-build-items");
        _tools = PanelDom.All<Dom.HTMLElement>("#village-build [data-tool]");
        _sure = PanelDom.ById<Dom.HTMLElement>("village-build-sure");
        _find = PanelDom.ById<Dom.HTMLElement>("village-build-find");

        Rows<Choice> grounds = Rows.Of(Choice.AsBuilt());
        for (int i = 0; i < options.Grounds.Count; i++)
        {
            grounds.Add(Choice.Of(options.Grounds[i]));
        }

        Rows<Choice> walls = new Rows<Choice>();
        Rows<WallSet> sets = _scene.BuildWallSets ?? new Rows<WallSet>();
        for (int i = 0; i < sets.Count; i++)
        {
            WallSet set = sets[i];
            walls.Add(Choice.OfWall(set.Key, set.Name, set));
        }

        _paints.Set("Paint", grounds);
        _paints.Set("Walls", walls);
        Listen();
    }

    private void Listen()
    {
        PanelDom.Listen(_sure, "click", _ =>
        {
            if (_pending != null)
            {
                Raise(_pending);
            }
        });
        PanelDom.Listen(_kind, "change", _ =>
        {
            _search.value = "";
            List();
        });
        PanelDom.Listen(_search, "input", _ => List());
        PanelDom.Listen(_open, "click", _ => Open());
        PanelDom.Listen(PanelDom.ById<Dom.HTMLElement>("village-build-close"), "click", _ => Close());
        for (int i = 0; i < _tools.Count; i++)
        {
            Dom.HTMLElement button = _tools[i];
            PanelDom.Listen(button, "click", _ => Take(PanelDom.Data(button, "tool")));
        }

        PanelDom.ListenAll("keydown", e => Pressed(Js.As<Dom.KeyboardEvent>(e)), false);
    }

    /// <summary>Escape lets go of what one holds, then leaves. In the line of the room's box it is that box's own.</summary>
    private void Pressed(Dom.KeyboardEvent e)
    {
        if (!_opened || e.key != "Escape")
        {
            return;
        }

        object? target = e.target;
        if (PanelDom.IsIn(target, "form, dialog, input") && target != _search)
        {
            return;
        }

        if (target == _search && Js.Truthy(_search.value))
        {
            _search.value = "";
            List();
            return;
        }

        if (_tool != "Pan")
        {
            Take("Pan");
        }
        else
        {
            Close();
        }

        PanelDom.Focus(_options.Canvas);
    }

    // --- the pieces ---

    /// <summary>The picture at that address, "" for none: asked for once.</summary>
    private Task<Photo?> Picture(string address)
    {
        Task<Photo?>? known = _atlases.Get(address);
        if (known == null)
        {
            known = Fetch(address);
            _atlases.Set(address, known);
        }

        return known;
    }

    private static async Task<Photo?> Fetch(string address)
    {
        // Not Task.FromResult: it would name HTMLImageElement in the script
        if (address == "")
        {
            return null;
        }

        try
        {
            // The engine has decoded it already: this is the same address
            Table<string, string> found = await Atlas.ResolvePreviewImages(Rows.Of<string?>(address));
            Photo image = new Photo();
            PanelDom.Load(image, found.Get(address));
            await PanelDom.Decode(image).ToTask();
            return image;
        }
        catch (Exception)
        {
            return null;
        }
    }

    /// <summary>Three tiles of a wall, from one end to the other.</summary>
    private static void DrawWall(Surface cut, Picture image, WallSet set)
    {
        double height = Walls.RoomWallSize + Walls.RoomWallRise;
        Surface tile = PanelDom.Make<Surface>("canvas");
        cut.Width = 3 * Walls.RoomWallSize;
        cut.Height = height;
        Rows<int> masks = Rows.Of(Walls.East, Walls.East | Walls.West, Walls.West);
        for (int i = 0; i < masks.Count; i++)
        {
            // Each on a canvas of its own: the engine clears the one it draws on
            tile.Width = Walls.RoomWallSize;
            tile.Height = height;
            Walls.RenderRoomWall(tile.Pen(), image, set.OriginX, set.OriginY, masks[i], Js.Truthy(set.TopColor) ? set.TopColor : "#f5f5f3");
            cut.Pen().DrawAt(tile, i * Walls.RoomWallSize, 0);
        }
    }

    private async Task Draw(Dom.HTMLElement canvas, Choice piece)
    {
        Surface cut = Js.As<Surface>(canvas);
        if (piece.Key == "")
        {
            cut.Width = cut.Height = 46;
            PanelDom.SetData(canvas, "none", "");
            return;
        }

        Photo? image = await Picture((piece.WallSet != null ? piece.WallSet.ImageUrl : _scene.BuildCatalogImageUrl) ?? "");
        if (image == null)
        {
            canvas.remove();
            return;
        }

        if (piece.WallSet != null)
        {
            DrawWall(cut, image, piece.WallSet);
            return;
        }

        double tile = _scene.BuildCatalogTileSize;
        double width = piece.Width * tile, height = piece.Height * tile;
        if (piece.House != null)
        {
            PanelDom.SetData(canvas, "house", "");
        }

        // Whole times its size, or its pixels would not all be as large
        double scale = Math.Max(1, Math.Floor(Preview / Math.Max(width, height)));
        double fits = piece.House != null ? HouseScale : Math.Min(1, Preview / Math.Max(width, height));
        cut.Width = width;
        cut.Height = height;
        canvas.style.width = Js.Text(Js.Round(width * scale * fits)) + "px";
        canvas.style.height = Js.Text(Js.Round(height * scale * fits)) + "px";
        cut.Pen().DrawImage(image, piece.X * tile, piece.Y * tile, width, height, 0, 0, width, height);
    }

    /// <summary>The pieces to choose from: what is typed is looked for everywhere.</summary>
    private Rows<Choice> Found()
    {
        string words = PanelDom.Searched(_search.value), kind = _kind.value;
        Rows<Choice> all = _lots.Copy();
        all.AddAll(_catalog);
        return all.Where(piece => words != "" ? PanelDom.Holds(PanelDom.Lower(piece.Name), words) : kind == Every || piece.Category == kind);
    }

    private void List()
    {
        Rows<Choice>? paints = _paints.Get(_tool);
        Rows<Choice> pieces = paints ?? Found();
        PanelDom.Fill(_items, pieces.Map(ButtonOf));
        _find.hidden = paints != null;
        _items.setAttribute("aria-label", s_lists.Get(_tool) ?? "Furniture");
        if (pieces.Count == 0)
        {
            _items.textContent = "Nothing by that name.";
        }

        _items.scrollTop = 0;
    }

    private Dom.HTMLElement ButtonOf(Choice piece)
    {
        Dom.HTMLButtonElement button = PanelDom.Make<Dom.HTMLButtonElement>("button");
        Dom.HTMLElement cut = PanelDom.Make<Dom.HTMLElement>("canvas"), name = PanelDom.Make<Dom.HTMLElement>("span");
        button.type = "button";
        button.className = "village-build-item";
        name.textContent = piece.Name;
        button.title = piece.Name;
        PanelDom.SetData(button, "key", piece.Key);
        button.setAttribute("aria-pressed", piece == _item ? "true" : "false");
        cut.setAttribute("aria-hidden", "true");
        button.appendChild(cut);
        button.appendChild(name);
        Draw(cut, piece);
        PanelDom.Listen(button, "click", e => Choose(piece, Js.As<Dom.UIEvent>(e)));
        return button;
    }

    private void Choose(Choice piece, Dom.UIEvent e)
    {
        // The same again lets go of it
        if (_paints.Has(_tool))
        {
            Take(_tool, piece);
        }
        else if (piece == _item)
        {
            Take("Pan");
        }
        else
        {
            Take("Furnish", piece);
        }

        // Clicked, the keys go back to the map; pressed with a key, they stay
        if (Js.Truthy(e.detail))
        {
            PanelDom.Focus(_options.Canvas);
        }
    }

    // --- the tools ---

    private string Hint() => Word(_options.Finger ? s_touched : s_hints, _tool);

    private void Say(string words, bool wrong = false)
    {
        _note.textContent = words;
        PanelDom.Toggle(_note, "data-wrong", wrong);
    }

    private void Wait(HouseQuestion? house)
    {
        _pending = house;
        _sure.hidden = house == null;
    }

    private void Take(string name, Choice? piece = null)
    {
        Wait(null);
        Rows<Choice>? paints = _paints.Get(name);
        bool other = paints != _paints.Get(_tool);
        _tool = name;
        // One paints with what one had, or with the first there is
        if (paints != null)
        {
            piece ??= _last.Get(name) ?? paints.Find(one => one.Key != "");
            _last.Set(name, piece);
        }

        _item = piece;
        if (other)
        {
            List();
        }

        BuildConfig config = new BuildConfig();
        config.Enabled = _opened;
        config.Tool = name;
        config.SelectionKey = piece?.Key ?? "";
        config.WallSet = piece?.WallSet;
        config.Definition = name == "Paint" ? Choice.Brush(Js.As<Choice>(piece).Tile ?? "") : name == "Walls" ? null : Js.As<Furnishing?>(piece);
        _engine.SetBuildMode(config);
        for (int i = 0; i < _tools.Count; i++)
        {
            _tools[i].setAttribute("aria-pressed", PanelDom.Data(_tools[i], "tool") == name ? "true" : "false");
        }

        Rows<Dom.HTMLElement> buttons = PanelDom.Children(_items);
        for (int i = 0; i < buttons.Count; i++)
        {
            buttons[i].setAttribute("aria-pressed", piece != null && PanelDom.Data(buttons[i], "key") == piece.Key ? "true" : "false");
        }

        Say(Hint());
        _options.Change?.Invoke();
    }

    public void Open()
    {
        if (_opened || !_offered)
        {
            return;
        }

        _opened = true;
        // A house is entered to live in, the village to walk in
        _lots = Js.As<Rows<Choice>>(_options.Houses());
        Fill(_lots.Count > 0 ? Houses : _options.Where().Outdoors ? "Nature" : "Living room");
        _search.value = "";
        _panel.hidden = false;
        PanelDom.Toggle(_panel.parentElement, "data-building", true);
        List();
        Show();
        Take("Pan");
        OfferPaint();
    }

    /// <summary>The two tools that paint, where one may.</summary>
    private void OfferPaint()
    {
        bool may = _options.MayPaint();
        for (int i = 0; i < _tools.Count; i++)
        {
            if (s_paints.Has(PanelDom.Data(_tools[i], "tool")))
            {
                _tools[i].hidden = !may;
            }
        }

        if (!may && _paints.Has(_tool))
        {
            Take("Pan");
        }
    }

    public void Close()
    {
        if (!_opened)
        {
            return;
        }

        _opened = false;
        _panel.hidden = true;
        _panel.parentElement.removeAttribute("data-building");
        Show();
        Take("Pan");
        PanelDom.Fill(_items, new Rows<Dom.HTMLElement>());
    }

    private void Show()
    {
        _open.hidden = _opened || !_offered;
        _open.setAttribute("aria-expanded", _opened ? "true" : "false");
    }

    [Template("Array.from(new Set({names})).sort()")] private static extern Rows<string> InOrder(Rows<string?> names);

    /// <summary>The kinds to choose from, that one chosen where it is among them.</summary>
    private void Fill(string kind)
    {
        Rows<string> names = Rows.Of(Every);
        if (_lots.Count > 0)
        {
            names.Add(Houses);
        }

        names.AddAll(InOrder(_catalog.Map(piece => piece.Category)));
        PanelDom.Fill(_kind, names.Map(OptionOf));
        _kind.value = names.Has(kind) ? kind : names.Has("Nature") ? "Nature" : Every;
    }

    private static Dom.HTMLElement OptionOf(string name)
    {
        Dom.HTMLOptionElement option = PanelDom.Make<Dom.HTMLOptionElement>("option");
        option.textContent = name;
        option.value = name;
        return option;
    }

    /// <summary>Asks for the house in hand on that tile, or for the one that waits for a yes.</summary>
    private async Task Raise(HouseQuestion house)
    {
        Wait(null);
        PanelAnswer answer = await _options.Build(house);
        if (!_opened)
        {
            return;
        }

        if (answer.Error == "pieces" && _item != null && _item.Key == house.Look)
        {
            Wait(HouseQuestion.Cleared(house));
            double walls = answer.Walls ?? 0;
            Rows<string> some = new Rows<string>();
            if (Js.Truthy(answer.Count))
            {
                some.Add(answer.Count == 1 ? "1 piece" : Js.Text(answer.Count) + " pieces");
            }

            if (walls != 0)
            {
                some.Add(walls == 1 ? "1 wall tile" : Js.Text(walls) + " wall tiles");
            }

            bool alone = answer.Count + walls == 1;
            Say(some.Join(" and ") + (alone ? " stands" : " stand") + " there or behind it. " + (alone ? "It goes" : "They go") + " if you build here.", true);
        }
        else if (Js.Truthy(answer.Error))
        {
            Say(WhyNotBuilt(answer.Error), true);
        }
        else
        {
            Say("Your house stands. Press Done, then walk in by its door.");
        }
    }

    // --- what the page asks ---

    /// <summary>Whether the member may furnish, as far as the page knows.</summary>
    public void Offer(bool may)
    {
        _offered = may && _catalog.Count > 0;
        Show();
    }

    /// <summary>One may build a house now, or paint, or no longer.</summary>
    public void Refresh()
    {
        if (!_opened)
        {
            return;
        }

        OfferPaint();
        Rows<Choice> now = Js.As<Rows<Choice>>(_options.Houses());
        if (now.Count == _lots.Count)
        {
            return;
        }

        _lots = now;
        Fill(_kind.value);
        List();
        if (_item != null && _item.House != null && _lots.Count == 0)
        {
            Take("Pan");
        }
    }

    /// <summary>The engine: that tile was chosen, with the piece there or the one in hand.</summary>
    public async Task Chosen(double x, double y, string? id)
    {
        if (!_opened)
        {
            return;
        }

        if (_item != null && _item.House != null)
        {
            await Raise(HouseQuestion.Of(_item.Key, x, y));
            return;
        }

        string map = _options.Where().Id, of = Js.TextOf(id);
        Spot? wall = _tool == "Erase" ? _options.Wall(map, of) : null;
        if (wall != null)
        {
            PanelAnswer gone = await _options.Paint(PaintQuestion.Of(map, "walls", null, Village.Paint.RowsOf(Rows.Of(wall))));
            if (_opened)
            {
                bool wrong = Js.Truthy(gone.Error);
                Say(wrong ? Why(gone.Error) : Hint(), wrong);
            }

            return;
        }

        FurnishQuestion question;
        if (_tool == "Erase")
        {
            if (!_options.Has(map, of))
            {
                Say(_options.IsHouse(of) ? Word(s_notBuilt, "standing") : Word(NotDone, "fixed"), true);
                return;
            }

            question = FurnishQuestion.Panel(map, "erase", x, y, of);
        }
        else if (_tool == "Move")
        {
            question = FurnishQuestion.Panel(map, "move", x, y, of);
        }
        else
        {
            question = FurnishQuestion.Place(map, x, y, _item?.Key);
        }

        PanelAnswer answer = await _options.Ask(question);
        if (!_opened)
        {
            return;
        }

        // Somebody else took away the piece one had in hand
        if (answer.Error == "unknown" && _tool == "Move")
        {
            Take("Move");
        }

        if (Js.Truthy(answer.Error))
        {
            Say(WhyNot(answer.Error), true);
        }
        else
        {
            Say(Hint());
        }
    }

    /// <summary>The engine: a stroke ended, over those tiles, with that ground or that wall.</summary>
    public async Task Painted(Rows<Spot> tiles, string? key)
    {
        if (!_opened || !_paints.Has(_tool))
        {
            return;
        }

        string name = _tool;
        PanelAnswer answer = await _options.Paint(PaintQuestion.Of(_options.Where().Id, Word(s_paints, name), Js.Truthy(key) ? key : null, Village.Paint.RowsOf(tiles)));
        if (!_opened)
        {
            return;
        }

        if (Js.Truthy(answer.Error))
        {
            Say(Why(answer.Error), true);
        }
        else if (_tool == name)
        {
            Say(Hint());
        }
    }

    public bool Opened => _opened;

    /// <summary>The engine's name of the tool in hand: "Pan", "Furnish", "Move", "Erase", "Paint" or "Walls".</summary>
    public string Tool => _tool;

    /// <summary>The key of what is in hand, or null.</summary>
    public string? Item => _item?.Key;
}
