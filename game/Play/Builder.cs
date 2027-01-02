using System;
using System.Threading.Tasks;

namespace Village;

/// <summary>Something one builds with: a piece of the catalog, a house, a ground or a wall.</summary>
public sealed class BuildChoice
{
    /// <summary>"" for the ground as it was built.</summary>
    public readonly string Key, Name;
    /// <summary>Its picture in the atlas of the pieces, in tiles. A wall has a picture of its own.</summary>
    public readonly double X, Y, Width, Height;
    /// <summary>The very object of the scene, which the engine gets.</summary>
    public readonly Furnishing? Piece;
    public readonly PaintGround? Ground;
    public readonly WallSet? Wall;

    private BuildChoice(string key, string name) { Key = key; Name = name; }

    public BuildChoice(Furnishing piece) : this(piece.Key, piece.Name)
    {
        Piece = piece;
        X = piece.X;
        Y = piece.Y;
        Width = piece.Width;
        Height = piece.Height;
    }

    public BuildChoice(PaintGround ground) : this(ground.Key, ground.Name)
    {
        Ground = ground;
        X = ground.X;
        Y = ground.Y;
        Width = Height = 1;
    }

    public BuildChoice(WallSet wall) : this(wall.Key, wall.Name) { Wall = wall; }

    /// <summary>What takes the paint off.</summary>
    public static BuildChoice AsBuilt() => new BuildChoice("", "Original ground");

    public bool IsHouse => Piece != null && Piece.House != null;
}

/// <summary>What shows build mode: its panel (BuildPanel), and what stands beside the map for it.</summary>
public interface IBuildView
{
    /// <summary>Whose it is, before anything else is asked of it.</summary>
    void Serve(Builder builder);
    /// <summary>Something of it changed.</summary>
    void Draw();
}

/// <summary>What build mode is made with.</summary>
public sealed class BuilderOptions
{
    public Engine Engine = null;
    public Scene Scene = null;
    /// <summary>Whether the player steers with a finger.</summary>
    public bool Finger;
    /// <summary>What they point with where there is neither a finger nor a mouse, or null.</summary>
    public Stick? Stick;
    /// <summary>The map one stands on, and where on it.</summary>
    public Func<Map> Where = null;
    public Func<LivePlace> Here = null;
    /// <summary>(map, id): whether that is a piece of furniture.</summary>
    public Func<string, string, bool> Has = null;
    /// <summary>Those one may build now, as pieces: none without a parcel.</summary>
    public Func<Rows<Furnishing>> Houses = null;
    /// <summary>Whether that is one a member built.</summary>
    public Func<string, bool> IsHouse = null;
    /// <summary>What one paints the ground with.</summary>
    public Rows<PaintGround> Grounds = new Rows<PaintGround>();
    /// <summary>Whether one may paint on this map.</summary>
    public Func<bool> MayPaint = null;
    /// <summary>(map, id): the tile of a wall, or null for anything else.</summary>
    public Func<string, string, Spot?> Wall = null;
    /// <summary>The live server, or null while there is none.</summary>
    public Func<Live?> Server = null;
    /// <summary>Whether nothing else is in the way: a piece one carries, a large picture. Always when it is not said.</summary>
    public Func<bool>? Clear;
    /// <summary>It opened, closed, or another tool was taken.</summary>
    public Action? Change;
}

/// <summary>
/// Build mode (palette.js): what a member furnishes the village with.
///
/// The engine does the rest (SetBuildMode): it draws the piece under the
/// pointer, green where it fits and red where it does not, finds the one that
/// is clicked, and says which tile was chosen. The live server then decides
/// (live.py), and everyone sees the change, this player included: it is not
/// drawn before the server said yes.
///
/// Whoever has a parcel without a house finds the houses there too. One is
/// placed as a piece is, on that parcel alone (Houses), and takes the place of
/// what stands there: the server counts it, and it is asked once.
///
/// And two tools paint, where the member may: the ground, and walls. They are
/// drawn in strokes, which the engine shows as they are made (Paint).
/// </summary>
public sealed class Builder
{
    /// <summary>The engine's names of the tools.</summary>
    public const string Look = "Pan", Furnish = "Furnish", Shift = "Move", Erase = "Erase", Ground = "Paint", Fence = "Walls";
    /// <summary>The two kinds that are none of the catalog's.</summary>
    public const string Everything = "Everything", Lots = "Houses";
    private const string Outside = "Nature", Inside = "Living room";

    private static readonly Phrases s_hints = new Phrases(Rows.Of(
        Look, "Choose a piece, then click where it goes. Drag the map to look around.",
        Furnish, "Click where it goes. Hold Space and drag to look around.",
        Shift, "Click a piece, then where it goes. Escape lets go of it.",
        Erase, "Click a piece or a wall to remove it.",
        Ground, "Click or drag to paint. Hold Shift and drag for a rectangle.",
        Fence, "Click or drag to build. Hold Shift and drag for four walls."));

    /// <summary>With a finger there is no Space, no Escape and no pointer to follow.</summary>
    private static readonly Phrases s_touched = new Phrases(Rows.Of(
        Look, "Choose a piece, then tap where it goes. Drag the map to look around.",
        Furnish, "Tap where it goes.",
        Shift, "Tap a piece, then where it goes.",
        Erase, "Tap a piece or a wall to remove it.",
        Ground, "Tap or drag to paint. Press Look to move the map.",
        Fence, "Tap or drag to build. Press Look to move the map."));

    /// <summary>With a stick, by the names of its buttons.</summary>
    private static Phrases Steered(Stick stick) => new Phrases(Rows.Of(
        Look, "Look around with the stick. " + stick.No + ": back.",
        Furnish, stick.Yes + ": put it there. Hold " + stick.Area + " for small steps. " + stick.No + ": back.",
        Lots, stick.Yes + ": build it there. " + stick.No + ": back.",
        Shift, stick.Yes + ": take a piece, then put it where it goes. " + stick.No + ": back.",
        Erase, stick.Yes + ": remove the piece or the wall. " + stick.No + ": back.",
        Ground, "Hold " + stick.Yes + " to paint, or " + stick.Area + " for a rectangle. " + stick.No + ": back.",
        Fence, "Hold " + stick.Yes + " to build, or " + stick.Area + " for four walls. " + stick.No + ": back."));

    /// <summary>The tools that paint: what the server calls it.</summary>
    private static readonly Phrases s_paints = new Phrases(Rows.Of(Ground, "ground", Fence, "walls"));

    private readonly BuilderOptions _options;
    private readonly IBuildView _panel;
    private readonly IBuildView? _beside;
    private readonly Phrases _hints;
    private readonly Engine _engine;
    private readonly Rows<BuildChoice> _catalog;
    /// <summary>What the two tools paint with, and the one each had last.</summary>
    private readonly Table<string, Rows<BuildChoice>> _paints = new Table<string, Rows<BuildChoice>>();
    private readonly Table<string, BuildChoice> _last = new Table<string, BuildChoice>();
    private bool _offered;
    /// <summary>The houses among the pieces, as last asked, and all that ever were, by key.</summary>
    private Rows<BuildChoice> _lots = new Rows<BuildChoice>();
    private readonly Table<string, BuildChoice> _looks = new Table<string, BuildChoice>();
    /// <summary>The house that waits for a yes: some pieces go with it.</summary>
    private HouseQuestion? _pending;

    /// <summary>`beside`: what stands beside the map, where something does.</summary>
    public Builder(BuilderOptions options, IBuildView panel, IBuildView? beside = null)
    {
        _options = options;
        _panel = panel;
        _beside = beside;
        _hints = options.Stick != null ? Steered(options.Stick) : options.Finger ? s_touched : s_hints;
        Aim = options.Stick == null ? null : new Aim(options.Engine, options.Where, options.Here);
        _engine = options.Engine;
        _catalog = (options.Scene.BuildCatalog ?? new Rows<Furnishing>()).Map(piece => new BuildChoice(piece));
        Rows<BuildChoice> grounds = Rows.Of(BuildChoice.AsBuilt());
        grounds.AddAll(options.Grounds.Map(ground => new BuildChoice(ground)));
        _paints.Set(Ground, grounds);
        _paints.Set(Fence, (options.Scene.BuildWallSets ?? new Rows<WallSet>()).Map(wall => new BuildChoice(wall)));
        panel.Serve(this);
        beside?.Serve(this);
    }

    private void Draw()
    {
        _panel.Draw();
        _beside?.Draw();
    }

    public bool IsOpen { get; private set; }

    /// <summary>Whether it can be opened, and whether it is there to be: open, or to open.</summary>
    public bool IsOffered => _offered && !IsOpen;
    public bool IsThere => _offered || IsOpen;

    /// <summary>Whether a key opens it, or closes it.</summary>
    public bool MayTurn => IsOpen || (_offered && (_options.Clear == null || _options.Clear()));

    /// <summary>What a stick points with, or null where there is a pointer.</summary>
    public Aim? Aim { get; }

    /// <summary>What one does next, or what went wrong.</summary>
    public string Note { get; private set; } = "";
    public bool IsWrong { get; private set; }

    /// <summary>A yes is waited for: something goes with it.</summary>
    public bool IsWaiting => _pending != null;

    /// <summary>Whether one may paint here.</summary>
    public bool MayPaint { get; private set; }

    public string Tool { get; private set; } = Look;

    /// <summary>What is in hand, or null.</summary>
    public BuildChoice? Item { get; private set; }

    /// <summary>Whether what is chosen from is what one paints with, and not the pieces.</summary>
    public bool IsPainting => IsPaint(Tool);

    public bool IsPaint(string tool) => _paints.Has(tool);

    // --- what there is to choose from ---

    /// <summary>The kind of pieces that is listed, and what is typed to find one: that is looked for everywhere.</summary>
    public string Kind { get; private set; } = Everything;
    public string Typed { get; private set; } = "";

    /// <summary>With the tool in hand.</summary>
    public Rows<BuildChoice> Choices()
    {
        Rows<BuildChoice>? paints = _paints.Get(Tool);
        if (paints != null)
        {
            return paints;
        }

        string words = Js.Lower(Js.Trim(Typed));
        Rows<BuildChoice> all = _lots.Copy();
        all.AddAll(_catalog);
        return all.Where(one => words != "" ? Js.Holds(Js.Lower(one.Name), words) : Kind == Everything || one.Piece?.Category == Kind);
    }

    /// <summary>The player looks for that.</summary>
    public void Search(string words)
    {
        Typed = words;
        Draw();
    }

    /// <summary>The player wants to see the pieces of that kind.</summary>
    public void List(string kind)
    {
        Typed = "";
        Kind = kind;
        Draw();
    }

    /// <summary>That kind where there is one, or another there is.</summary>
    private void KeepKind(string kind)
    {
        Rows<string> kinds = Kinds();
        Kind = kinds.Has(kind) ? kind : kinds.Has(Outside) ? Outside : Everything;
    }

    /// <summary>The kinds of pieces, in order.</summary>
    public Rows<string> Kinds()
    {
        Group<string> known = new Group<string>();
        Rows<string> kinds = new Rows<string>(), all = Rows.Of(Everything);
        for (int i = 0; i < _catalog.Count; i++)
        {
            string kind = _catalog[i].Piece?.Category ?? "";
            if (!known.Has(kind))
            {
                known.Add(kind);
                kinds.Add(kind);
            }
        }

        if (_lots.Count > 0)
        {
            all.Add(Lots);
        }

        all.AddAll(kinds.Sort((a, b) => Js.Before(a, b) ? -1 : Js.Before(b, a) ? 1 : 0));
        return all;
    }

    private Rows<BuildChoice> Houses() => _options.Houses().Map(look =>
    {
        BuildChoice? known = _looks.Get(look.Key);
        if (known == null)
        {
            known = new BuildChoice(look);
            _looks.Set(look.Key, known);
        }

        return known;
    });

    /// <summary>The player chose that. The same again lets go of it. With a stick, one is on the map with it.</summary>
    public void Choose(BuildChoice choice)
    {
        if (!IsPainting && choice == Item && Aim == null)
        {
            Take(Look);
            return;
        }

        Take(IsPainting ? Tool : Furnish, choice);
        GoOut();
    }

    // --- the tools ---

    /// <summary>With a stick, what one does on the map is said there.</summary>
    private string Hint() => Aim == null ? _hints.Of(Tool) : Aim.IsOn ? _hints.Of(Item != null && Item.IsHouse ? Lots : Tool) : IsPainting ? "Choose one, then paint with it on the map." : "Choose a piece, then put it where it goes.";

    private void Say(string words, bool wrong)
    {
        Note = words;
        IsWrong = wrong;
    }

    /// <summary>The player took that tool. With a stick, one is on the map with it, once there is nothing more to choose.</summary>
    public void Pick(string tool)
    {
        Take(tool);
        if (!IsPainting)
        {
            GoOut();
        }
    }

    /// <summary>From the panel to the map, with a stick.</summary>
    public void GoOut()
    {
        if (Aim != null && IsOpen)
        {
            Aim.Begin(Tool, Item);
            Say(Hint(), false);
            Draw();
        }
    }

    /// <summary>And back: what was begun on the map is let go of.</summary>
    private void ComeBack()
    {
        if (Aim != null && Aim.IsOn)
        {
            Aim.End();
            Take(Tool, Item);
        }
    }

    /// <summary>That tool is in hand, with that.</summary>
    private void Take(string tool, BuildChoice? choice = null)
    {
        Hold(tool, choice);
        Draw();
    }

    private void Hold(string tool, BuildChoice? choice)
    {
        _pending = null;
        Rows<BuildChoice>? paints = _paints.Get(tool);
        Tool = tool;
        // One paints with what one had, or with the first there is
        if (paints != null)
        {
            choice ??= _last.Get(tool) ?? paints.Find(one => one.Key != "");
            _last.Set(tool, Js.Sure(choice));
        }

        Item = choice;
        _engine.SetBuildMode(new BuildConfig
        {
            Enabled = IsOpen, Tool = tool, SelectionKey = choice?.Key ?? "", WallSet = choice?.Wall, Definition = tool == Ground ? Brush(choice) : choice?.Piece,
        });
        Say(Hint(), false);
        _options.Change?.Invoke();
    }

    /// <summary>Of a ground, the tile the engine shows under the pointer.</summary>
    private static Furnishing Brush(BuildChoice? choice) => new Furnishing { Key = choice?.Ground?.Tile ?? "", FootprintWidth = 1, FootprintHeight = 1 };

    public void Open()
    {
        if (IsOpen || !_offered)
        {
            return;
        }

        IsOpen = true;
        // A house is entered to live in, the village to walk in
        _lots = Houses();
        Typed = "";
        KeepKind(_lots.Count > 0 ? Lots : _options.Where().MapKind == "Outdoor" ? Outside : Inside);
        Hold(Look, null);
        OfferPaint();
        Draw();
    }

    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        IsOpen = false;
        Aim?.Forget();
        Take(Look);
    }

    public void Turn()
    {
        if (IsOpen)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    /// <summary>The player steps back: lets go of what they hold, then leaves. With a stick, from the map to the panel first.</summary>
    public void Back()
    {
        if (Aim != null && Aim.IsOn)
        {
            if (_engine.Carried != null)
            {
                Pick(Tool);
            }
            else
            {
                ComeBack();
            }
        }
        else if (Tool != Look && Aim == null)
        {
            Take(Look);
        }
        else
        {
            Close();
        }
    }

    /// <summary>The two tools that paint, where one may.</summary>
    private void OfferPaint()
    {
        MayPaint = _options.MayPaint();
        if (!MayPaint && IsPainting)
        {
            Aim?.End();
            Hold(Look, null);
        }
    }

    // --- what is asked of the server ---

    /// <summary>What the server said of it: why not, or what one does next.</summary>
    private void SayOf(string? error, Func<string?, string> why)
    {
        bool wrong = Js.Truthy(error);
        Say(wrong ? why(error) : Hint(), wrong);
        Draw();
    }

    /// <summary>Asks for the house in hand on that tile, or for the one that waits for a yes.</summary>
    private async Task Raise(HouseQuestion house)
    {
        _pending = null;
        Draw();
        LiveAnswer answer = await (_options.Server()?.Build(house) ?? LiveAnswer.None());
        if (!IsOpen)
        {
            return;
        }

        if (answer.Error == "pieces" && Item != null && Item.Key == house.Look)
        {
            // The yes is on the panel
            ComeBack();
            _pending = HouseQuestion.Cleared(house);
            Say(WordsOfLoss(answer.Count ?? 0, answer.Walls ?? 0), true);
        }
        else if (Js.Truthy(answer.Error))
        {
            Say(Refusals.WhyNotBuilt(answer.Error), true);
        }
        else
        {
            ComeBack();
            Say("Your house stands. Press Done, then walk in by its door.", false);
        }

        Draw();
    }

    /// <summary>What goes where a house would stand.</summary>
    private static string WordsOfLoss(double pieces, double walls)
    {
        Rows<string> some = new Rows<string>();
        if (pieces != 0)
        {
            some.Add(pieces == 1 ? "1 piece" : Js.Text(pieces) + " pieces");
        }

        if (walls != 0)
        {
            some.Add(walls == 1 ? "1 wall tile" : Js.Text(walls) + " wall tiles");
        }

        bool alone = pieces + walls == 1;
        return some.Join(" and ") + (alone ? " stands" : " stand") + " there or behind it. " + (alone ? "It goes" : "They go") + " if you build here.";
    }

    /// <summary>The player said yes: what stands there may go.</summary>
    public void Confirm()
    {
        if (_pending != null)
        {
            NetPage.Loose(Raise(_pending));
        }
    }

    private Task<LiveAnswer> AskStroke(string map, string? tool, string? key, Rows<Spot> tiles)
    {
        PaintQuestion stroke = new PaintQuestion { Map = map, Do = tool ?? "", Key = key, At = Paint.RowsOf(tiles) };
        return _options.Server()?.Paint(stroke) ?? LiveAnswer.None();
    }

    /// <summary>The engine: that tile was chosen, with the piece there or the one in hand.</summary>
    public async Task Chosen(double x, double y, string? id)
    {
        if (!IsOpen)
        {
            return;
        }

        if (Item != null && Item.IsHouse)
        {
            await Raise(new HouseQuestion { Look = Item.Key, X = x, Y = y });
            return;
        }

        string map = _options.Where().Id, of = Js.TextOf(id);
        Spot? wall = Tool == Erase ? _options.Wall(map, of) : null;
        if (wall != null)
        {
            LiveAnswer gone = await AskStroke(map, s_paints.Find(Fence), null, Rows.Of(wall));
            if (IsOpen)
            {
                SayOf(gone.Error, Refusals.WhyNotPainted);
            }

            return;
        }

        if (Tool == Erase && !_options.Has(map, of))
        {
            Say(_options.IsHouse(of) ? Aim != null ? "The sign before a house takes it down." : Refusals.Build.Of("standing") : Refusals.Furnish.Of("fixed"), true);
            Draw();
            return;
        }

        FurnishQuestion question = Tool == Erase ? FurnishQuestion.There(map, "erase", x, y, of)
            : Tool == Shift ? FurnishQuestion.There(map, "move", x, y, of) : FurnishQuestion.Place(map, x, y, Item?.Key);
        LiveAnswer answer = await (_options.Server()?.Furnish(question) ?? LiveAnswer.None());
        if (!IsOpen)
        {
            return;
        }

        // Somebody else took away the piece one had in hand
        if (answer.Error == "unknown" && Tool == Shift)
        {
            Pick(Shift);
        }

        SayOf(answer.Error, Refusals.Furnish.Of);
    }

    /// <summary>The engine: a stroke ended, over those tiles, with that ground or that wall.</summary>
    public async Task Painted(Rows<Spot> tiles, string? key)
    {
        if (!IsOpen || !IsPainting)
        {
            return;
        }

        string tool = Tool;
        LiveAnswer answer = await AskStroke(_options.Where().Id, s_paints.Find(tool), Js.Truthy(key) ? key : null, tiles);
        if (IsOpen && (Js.Truthy(answer.Error) || Tool == tool))
        {
            SayOf(answer.Error, Refusals.WhyNotPainted);
        }
    }

    // --- what happens around ---

    /// <summary>Whether the member may furnish, as far as the game knows.</summary>
    public void Offer(bool may)
    {
        _offered = may && _catalog.Count > 0;
        Draw();
    }

    /// <summary>One may build a house now, or paint, or no longer.</summary>
    public void Refresh()
    {
        if (!IsOpen)
        {
            return;
        }

        OfferPaint();
        Rows<BuildChoice> now = Houses();
        if (now.Count != _lots.Count)
        {
            _lots = now;
            KeepKind(Kind);
            if (Item != null && Item.IsHouse && _lots.Count == 0)
            {
                Aim?.End();
                Hold(Look, null);
            }
        }

        Draw();
    }
}
