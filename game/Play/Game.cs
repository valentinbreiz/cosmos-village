using System;
using System.Threading.Tasks;

namespace Village;

/// <summary>What a version of the game shows of it, each optional: what has nothing to show it is not in that version.</summary>
public sealed class GameViews
{
    public IPieceView? Pieces;
    /// <summary>Where the panels the game draws itself are shown: build mode, the bag. With what stands beside the map for each.</summary>
    public IPanelStage? Panels;
    public IBuildView? Building;
    public IHandView? Hand;
    public IBodyView? Body;
    public IMeetingView? Animals;
    public IPlaceView? Place;
    /// <summary>The room of the map. Without one, but with what one writes with, the game draws it itself (ChatPanel).</summary>
    public IChatView? Chat;
    public IWriting? Writing;
    /// <summary>Whether nothing of that version is over the village: a large picture, a game.</summary>
    public Func<bool>? Free;
    /// <summary>Whether nobody is to be heard, as during a film.</summary>
    public Func<bool>? Hush;
}

/// <summary>
/// The village as it is played: the same in a browser and on a console.
///
/// The engine draws the world, moves the player and calls back (IEngineHost).
/// What it says is given here to each part of the game, and so is what the live
/// server says. Each part has its own class and its own view: Handling (a piece
/// one chose), Builder (build mode), BagKeeper, BodyKeeper, Meeting (an animal),
/// PlaceCard (a building, a parcel), ChatKeeper (the room of the map, and who
/// speaks there). Company has the player and the connection, Neighbours the
/// village as its members make it, Rights what one may change.
///
/// A view is drawn here too when it is a Panel (game/Ui): build mode and the bag
/// are, and where there is a stick and no page all the others: the chat, how one
/// is, a piece, an animal, a parcel. Those of a page are of whoever shows the
/// game (Host), who makes one with its views, and hears the events below for the
/// rest of what it draws, as does Play of a console.
/// </summary>
public sealed class Game : IEngineHost
{
    private readonly GameViews _views;
    /// <summary>Whether the player steers with a finger.</summary>
    private readonly bool _finger;
    private string _map;
    private double _x, _y, _facing;
    private double? _zoom;
    /// <summary>How many others were on the map when that was last said.</summary>
    private int _others;
    /// <summary>How near they looked before they took the binoculars: the engine's own to begin with.</summary>
    private double _nearer = 0.65;
    private Walker? _walker;
    private BagPanel? _bagPanel;
    private BuildPanel? _buildPanel;
    private readonly ChatPanel? _chatPanel;
    private YouPanel? _youPanel;

    public readonly Scene Scene;
    /// <summary>The maps by their id, the rooms of the houses with them.</summary>
    public readonly Table<string, Map> Maps = new Table<string, Map>();
    public readonly Neighbours Near;
    public readonly Company Company;
    public readonly Rights Rights;
    public readonly PlaceCard Place;
    /// <summary>What is said on the map, or null in a version that shows none of it.</summary>
    public readonly ChatKeeper? Chat;
    /// <summary>The panels one goes between, with a stick.</summary>
    public readonly Tabs Tabs = new Tabs();
    /// <summary>How what the game draws over the village looks.</summary>
    public readonly Skin Skin;

    // What whoever shows the game may do more, each once the thing is done
    public Action<double>? Zoomed;
    /// <summary>The player is on another map.</summary>
    public Action? Arrived;
    /// <summary>The player made a step.</summary>
    public Action? Moved;
    /// <summary>What the place is called, or how many are there, is not as it was.</summary>
    public Action? Renamed;
    /// <summary>Whose the parcels are, as it was told.</summary>
    public Action<object?>? Parcelled;
    /// <summary>The player used that piece.</summary>
    public Action<Piece>? Used;
    /// <summary>What is heard of the live server beside what the game takes of it.</summary>
    public Action<LiveHandlers>? Listening;
    public Action<LiveInfo>? Welcomed;
    /// <summary>The player manages the village.</summary>
    public Action? Managing;
    public Action<Rows<LivePerson>, Rows<LiveIndoors>>? Met;
    public Action? Connected;
    /// <summary>What went wrong, or something the player is to know, in a version without a view of the pieces, whose bar says it.</summary>
    public Action<string>? Told;
    /// <summary>What the part of that view shows changed.</summary>
    public Action? PiecesChanged, BuildingChanged, BagChanged, BodyChanged;

    /// <summary>To be made before the engine: the rooms of the houses are maps like the others from here on.</summary>
    public Game(Scene scene, bool finger, GameViews views)
    {
        Scene = scene;
        FindPictures(scene);
        _finger = finger;
        _views = views;
        Skin = new Skin(DrawPanels);
        Near = new Neighbours(scene) { Where = () => Here };
        for (int i = 0; i < scene.Maps.Count; i++)
        {
            Maps.Set(scene.Maps[i].Id, scene.Maps[i]);
        }

        Village.Body.Know(scene.Body);
        Company = new Company(scene, Near) { Welcomed = Welcome, Connected = TakeConnection, Met = Meet };
        Rights = new Rights(Near, Company, Maps);
        Place = new PlaceCard(Near, Company, Maps, () => Builder?.IsOpen == true || Bag?.IsOpen == true || Body?.IsOpen == true, views.Place ?? (Steers == null ? null : new ParcelPanel(Js.Sure(views.Panels), Skin)));
        if (Steers != null)
        {
            Place.HowToBuild = "To put a house on it, press " + Steers.Panels + ", then Build.";
        }

        _chatPanel = views.Chat == null && views.Writing != null && views.Panels != null ? new ChatPanel(views.Panels, Skin, views.Writing, Tabs) : null;
        IChatView? chat = views.Chat ?? _chatPanel;
        if (chat != null)
        {
            Chat = new ChatKeeper(new ChatOptions { Company = Company, Where = () => _map, Place = () => NameOf(_map), Engine = () => Engine, Hush = views.Hush, Named = Place.Draw }, chat);
        }

        _map = scene.StartingMapId;
        _x = Company.Me?.X ?? 0;
        _y = Company.Me?.Y ?? 0;
        ListenNear();
    }

    // --- the parts, once the engine runs, where they are shown ---

    public Engine? Engine { get; private set; }
    public Builder? Builder { get; private set; }
    public Handling? Handling { get; private set; }
    public BagKeeper? Bag { get; private set; }
    public BodyKeeper? Body { get; private set; }
    public Meeting? Meeting { get; private set; }
    /// <summary>What is beside the player, for a button: where there is a stick, and nothing to click with.</summary>
    public Around? Around { get; private set; }

    /// <summary>What the panels are met with where there is no pointer, or null.</summary>
    private Stick? Steers => _views.Panels?.Stick;

    /// <summary>`host`: who the engine calls instead of this, and passes it on.</summary>
    public Engine Start(IEngineHost? host = null)
    {
        Engine engine = new Engine("village-canvas", host ?? this, Scene, _finger);
        Engine = Near.Engine = engine;
        _walker = new Walker(engine, Scene.Maps, () => Here, () => PiecesChanged?.Invoke(), () => Say(Refusals.Sit.Of("far")));
        IPieceView? pieces = _views.Pieces ?? (Steers == null ? null : new PiecePanel(Js.Sure(_views.Panels), Skin));
        if (pieces != null)
        {
            Handling = MakeHandling(engine, pieces);
        }

        if (_views.Panels != null && _views.Hand != null)
        {
            Bag = MakeBag(_views.Panels, _views.Hand);
            Tabs.Add("bag", "Bag", () => Bag.IsOffered, Bag.Open);
        }

        if (_views.Panels != null)
        {
            Builder = MakeBuilder(engine, _views.Panels);
            Tabs.Add("build", "Build", () => Builder.IsThere, Builder.Open);
        }

        if (_chatPanel != null)
        {
            Tabs.Add("chat", "Chat", () => Company.IsLive, OpenChat);
        }

        if (_views.Body != null)
        {
            Body = MakeBody(_views.Body);
            // A page has its own, of HTML
            if (_views.Panels != null && Steers != null)
            {
                _youPanel = new YouPanel(_views.Panels, Skin, Tabs);
                _youPanel.Serve(Body);
                Tabs.Add("you", "You", () => Body.Shown != null, Body.Open);
            }
        }

        IMeetingView? animals = _views.Animals ?? (Steers == null ? null : new AnimalPanel(Js.Sure(_views.Panels), Skin));
        if (animals != null)
        {
            Meeting = MakeMeeting(animals);
        }

        if (Steers != null)
        {
            Around = MakeAround(Steers);
        }

        if (Js.Truthy(Scene.BuildCatalogImageUrl))
        {
            engine.WhenPicture(Js.Sure(Scene.BuildCatalogImageUrl), ShowAtlas);
        }

        return engine;
    }

    /// <summary>
    /// The scene names its pictures from its own directory. They are given their
    /// full addresses, the same ones the engine works out for the picture of the
    /// tileset (build.py, third rule), so the atlas is asked for once.
    /// </summary>
    private static void FindPictures(Scene scene)
    {
        Rows<WallSet> sets = scene.BuildWallSets ?? new Rows<WallSet>();
        for (int i = 0; i < sets.Count; i++)
        {
            string? address = sets[i].ImageUrl;
            if (address != null && address != "")
            {
                sets[i].ImageUrl = EnginePage.AddressOf(address);
            }
        }

        string? catalog = scene.BuildCatalogImageUrl;
        if (catalog != null && catalog != "")
        {
            scene.BuildCatalogImageUrl = EnginePage.AddressOf(catalog);
        }
    }

    /// <summary>A picture of the panels came.</summary>
    private void DrawPanels()
    {
        _bagPanel?.Draw();
        _buildPanel?.Draw();
        _chatPanel?.Draw();
        _youPanel?.Draw();
    }

    private void OpenChat()
    {
        Builder?.Close();
        Handling?.Close();
        Bag?.Close();
        Body?.Close();
        _chatPanel?.Open();
    }

    /// <summary>Writes what was just said over the map, where the game draws the chat (ChatPanel.DrawFresh).</summary>
    public void DrawFresh(Canvas pen, double width, double height, double foot) => _chatPanel?.DrawFresh(pen, width, height, foot);

    private Builder MakeBuilder(Engine engine, IPanelStage stage)
    {
        _buildPanel = new BuildPanel(stage, Skin, new BuildArt(Scene, engine.WhenPicture, DrawPanels), Tabs);
        return new Builder(new BuilderOptions
        {
            Engine = engine,
            Scene = Scene,
            Finger = _finger,
            Stick = stage.Stick,
            Where = () => Js.Sure(MapNow),
            Here = () => Here,
            Has = Near.Furniture.Has,
            // On the parcel one has, while it has none
            Houses = () =>
            {
                Plot? own = Near.Parcels.Mine;
                return own != null && !Near.Houses.On(own.Id) && IsOutdoors ? Near.Houses.Looks : new Rows<Furnishing>();
            },
            IsHouse = id => Near.Houses.PlotOf(id) != null,
            Grounds = Near.Paint.Grounds,
            Wall = Near.Paint.WallAt,
            MayPaint = () => Rights.MayPaint(_map),
            Server = () => Company.Live,
            Clear = () => IsClear,
            Change = TakeBuilding,
        }, _buildPanel, _views.Building);
    }

    /// <summary>Whether the player walks or builds: they carry no piece, and nothing is over the village.</summary>
    private bool IsClear => Handling?.IsCarrying != true && (_views.Free == null || _views.Free());

    private Handling MakeHandling(Engine engine, IPieceView view)
    {
        return new Handling(new HandlingOptions
        {
            Engine = engine,
            Scene = Scene,
            Finger = _finger,
            Stick = Steers,
            Ground = () => Js.Sure(MapNow),
            Told = _views.Pieces != null ? null : words => Told?.Invoke(words),
            Piece = Near.Furniture.PieceOf,
            Walker = Js.Sure(_walker),
            Who = () => Js.Sure(Near.Me()),
            Where = () => Here,
            Kept = Rights.WhyKept,
            Server = () => IsFurnishing ? Company.Live : null,
            Deed = piece => Bag?.At(piece),
            Act = (piece, act) =>
            {
                Near.ShowUse(Near.Me(), act);
                Used?.Invoke(piece);
            },
            Change = () => PiecesChanged?.Invoke(),
        }, view);
    }

    private BagKeeper MakeBag(IPanelStage stage, IHandView hand)
    {
        _bagPanel = new BagPanel(stage, Skin, Tabs);
        return new BagKeeper(new BagOptions
        {
            Room = Scene.Items?.Room ?? 0,
            Where = () => Here,
            Ask = AskItem,
            Walk = Walk,
            Say = Say,
            Free = () => Builder?.IsOpen != true && IsClear,
            Clear = () => IsClear,
            Pieces = () => Near.Furniture.Of(_map),
            Wait = () => Acts.UntilShown(Near.Me()),
            OnFeels = feels =>
            {
                Stride.Hasten(feels.Fast ?? 0);
                Items.Shrink(Near.Me(), feels.Small ?? 0);
            },
            OnOpen = () =>
            {
                Builder?.Close();
                Handling?.Close();
                Body?.Close();
                _chatPanel?.Close();
            },
            OnChange = () =>
            {
                BagChanged?.Invoke();
                Place.Draw();
            },
        }, _bagPanel, hand);
    }

    private BodyKeeper MakeBody(IBodyView view)
    {
        return new BodyKeeper(new BodyEvents
        {
            Open = () =>
            {
                Builder?.Close();
                Handling?.Close();
                Bag?.Close();
                _chatPanel?.Close();
            },
            Change = () =>
            {
                _youPanel?.Draw();
                BodyChanged?.Invoke();
                Place.Draw();
            },
            Empty = empty =>
            {
                Stride.Starve(empty);
                if (empty)
                {
                    Say("Your stomach is empty: no sprint, and you lose hearts as you go. With none left you are a ghost.");
                }
            },
            Ghost = ghost =>
            {
                Ghosts.Become(Near.Me(), ghost, ghost ? 0 : Acts.UntilEaten(Near.Me()));
                if (ghost)
                {
                    Say("You have no heart left: you are a ghost until you eat something.");
                }
            },
        }, view);
    }

    private Meeting MakeMeeting(IMeetingView view)
    {
        return new Meeting(new MeetingOptions
        {
            Where = () => Here,
            May = () => Rights.MayTend,
            Has = key => Bag?.Has(key) == true,
            Held = () => Bag?.Worn.Hand,
            Hold = Hold,
            Ask = question => Company.Live?.Animal(question) ?? LiveAnswer.None(),
            Walk = Walk,
            Say = Say,
        }, view);
    }

    private Around MakeAround(Stick stick)
    {
        return new Around(new AroundOptions
        {
            Button = stick.Area,
            Where = () => Here,
            Way = () => Engine?.Way,
            Free = () => Builder?.IsOpen != true && IsClear,
            Pieces = () => Near.Furniture.Of(_map),
            Piece = piece =>
            {
                PieceOffer? offer = Handling?.OfferAt(piece);
                return offer == null || offer.Use == null || !offer.CanUse ? null : new AroundDeed(offer.Use, () => Handling?.UseAt(offer));
            },
            Tends = sight => Meeting?.Offers(sight.One, sight.Seen) == true,
            Animal = sight => new AroundDeed(Animals.KindOf(sight.One).Name, () => Meeting?.Select(sight.One.Id, 0, 0, 0)),
            Parcel = id => new AroundDeed(NameOfParcel(id), () => SelectParcel(id)),
        });
    }

    private Task<LiveAnswer> AskItem(BagQuestion question) => Company.Live?.Item(question) ?? LiveAnswer.None();

    /// <summary>Puts that thing in the player's hand: whether it is there.</summary>
    private async Task<bool> Hold(string key) => Company.Live == null || !Js.Truthy((await AskItem(BagQuestion.Wear(_map, key))).Error);

    private void Walk(string map, Func<Box?> find, double reach, Action<Box> then) => _walker?.Walk(map, find, reach, then);

    /// <summary>The player goes their own way: no longer where they were taken.</summary>
    public void StopWalking() => _walker?.Stop();

    /// <summary>Whether they are taken somewhere now.</summary>
    public bool IsTaken => _walker?.IsGoing == true;

    // --- what a stick points at the map with ---

    /// <summary>While the stick is for that, in build mode or with a piece one carries, or null.</summary>
    public Aim? Aim => Builder?.Aim?.IsOn == true ? Builder.Aim : Handling?.Aim?.IsOn == true ? Handling.Aim : null;

    /// <summary>What one does next with it, or what went wrong.</summary>
    public string AimNote => Handling?.IsCarrying == true ? Handling.Hint : Builder?.Note ?? "";
    public bool IsAimWrong => Handling?.IsCarrying != true && Builder?.IsWrong == true;

    /// <summary>A step back from the map, or all of the way with `wholly`.</summary>
    public void LeaveAim(bool wholly)
    {
        if (Handling?.IsCarrying == true)
        {
            Handling.Drop();
        }
        else if (wholly)
        {
            Builder?.Close();
        }
        else
        {
            Builder?.Back();
        }
    }

    /// <summary>The picture of all things and animals. Without it each thing is a disc.</summary>
    private void ShowAtlas(Picture image)
    {
        Items.ShowThings(image);
        Animals.ShowAnimals(image);
        Bag?.Draw();
        Body?.Draw();
    }

    /// <summary>Says something to the player for a moment.</summary>
    public void Say(string words)
    {
        if (Handling != null)
        {
            Handling.Say(words);
        }
        else
        {
            Told?.Invoke(words);
        }
    }

    // --- where the player is ---

    public string MapId => _map;
    public Map? MapNow => Maps.Get(_map);
    public LivePlace Here => LivePlace.Of(_map, _x, _y, _facing);
    public bool IsOutdoors => MapNow?.MapKind == "Outdoor";

    /// <summary>What that place is called, a house by who lives there.</summary>
    public string NameOf(string mapId)
    {
        Plot? plot = Near.Houses.PlotOfRoom(mapId);
        return plot != null ? Near.Called(plot) : Maps.Get(mapId)?.Name ?? "";
    }

    // --- the others ---

    /// <summary>The homeserver said who the player is. Whether they are a member.</summary>
    public bool Become(Identity who)
    {
        bool member = Company.Become(who);
        Chat?.Draw();
        return member;
    }

    /// <summary>A member, and the engine running: the village is no longer walked alone.</summary>
    public void Join(Session session, string address)
    {
        Company.Join(session, address, Listen);
        Chat?.Draw();
    }

    /// <summary>They are a guest again: nobody else is there, and nothing of the room.</summary>
    public void Part()
    {
        Company.Part();
        Chat?.Open();
    }

    private void Listen(LiveHandlers on)
    {
        on.Bag = TakeBag;
        on.Body = mine => Body?.Tell(mine);
        on.Level = gain => ShowLevel(Js.As<ToldLevel>(gain));
        on.Stand = () => Handling?.Stood();
        on.Here = _ => Handling?.Again();
        on.Says = (map, piece, text, who) =>
        {
            if (Near.ShowSaid(map, piece, text) && Js.Truthy(who))
            {
                Chat?.Voice(Js.Sure(who), text);
            }
        };
        on.Said = _ => Chat?.Poke();
        on.Manager = () =>
        {
            Company.IsManager = true;
            Managing?.Invoke();
            OfferPaint();
            Place.Draw();
        };
        on.Rooms = list =>
        {
            Company.Rooms = list;
            Chat?.Open();
            Place.Draw();
        };
        Listening?.Invoke(on);
    }

    /// <summary>The live server knows the member: all of the village as it is now.</summary>
    private void Welcome(LiveInfo info)
    {
        TakeBag(info.Items);
        Body?.Tell(info.Body);
        Chat?.Welcome(info.Speech);
        Welcomed?.Invoke(info);
        Place.Draw();
    }

    private void Meet(Rows<LivePerson> list, Rows<LiveIndoors> indoors)
    {
        Met?.Invoke(list, indoors);
        // They walk all the time: what is said of them changes with their number alone
        if (_others != Company.People)
        {
            _others = Company.People;
            Renamed?.Invoke();
        }
    }

    private void TakeConnection()
    {
        // A parcel is claimed from its card, while there is somebody to ask
        Place.Draw();
        OfferBuilding();
        Connected?.Invoke();
        Chat?.Open();
        Renamed?.Invoke();
    }

    /// <summary>What the live server says the player carries, and has on.</summary>
    private void TakeBag(object? mine)
    {
        Near.Dress(mine);
        Bag?.Know(mine);
        LookAround();
    }

    /// <summary>Somebody got better at something: it is said over their head.</summary>
    private void ShowLevel(ToldLevel gain)
    {
        string? name = Village.Body.SkillName(gain.Skill);
        if (Js.Truthy(name) && Near.PlaceOf(gain.Id) != null)
        {
            Acts.Rise(gain.Id, name + " level " + Js.Text(gain.Level));
        }
    }

    /// <summary>What Neighbours has done, of what the live server says of the village, or what a guest is told of it.</summary>
    private void ListenNear()
    {
        Near.Furnished = () =>
        {
            _walker?.LookAgain();
            Handling?.Furnished();
        };
        Near.Built = () => Place.LeaveHouse();
        Near.Named = () =>
        {
            Place.Draw();
            Renamed?.Invoke();
        };
        Near.Housed = () =>
        {
            Builder?.Refresh();
            Handling?.Close();
            Place.Draw();
            Renamed?.Invoke();
        };
        Near.Parcelled = owners =>
        {
            Parcelled?.Invoke(owners);
            // What one may do with a piece there may have changed with it, and
            // whether one may build
            OfferBuilding();
            Builder?.Refresh();
            Place.Draw();
            Renamed?.Invoke();
        };
    }

    // --- what is offered ---

    /// <summary>Whether the live server keeps what the player furnishes.</summary>
    public bool IsFurnishing { get; private set; }

    /// <summary>Whether the member may furnish, here and elsewhere.</summary>
    private void OfferBuilding()
    {
        IsFurnishing = Rights.MayFurnish;
        BuildingChanged?.Invoke();
        Rights.MarkEditable(IsFurnishing || Builder?.IsOpen == true);
        bool here = Rights.IsTheirs(_map);
        if (!here)
        {
            Builder?.Close();
        }

        Builder?.Offer(IsFurnishing && here);
        // The village is open somewhere else now. A connection that only dropped
        // comes back, and build mode stays for it
        if (Company.State == LiveStates.Elsewhere || Company.State == LiveStates.Refused)
        {
            Builder?.Close();
            Handling?.Drop();
        }

        OfferThings();
        // What one does with a piece is the server's to allow
        Handling?.Close();
        OfferPaint();
    }

    private void OfferPaint()
    {
        // A connection that dropped comes back: what was offered stays
        if (Builder?.IsOpen == true && Company.Info == null)
        {
            return;
        }

        Rights.MarkPaintable();
        Builder?.Refresh();
    }

    /// <summary>What the player is told of what is at hand: they pick it up by a key, or by a finger on it.</summary>
    private void OfferThings()
    {
        bool may = Rights.MayCarry;
        Bag?.Offer(may);
        Body?.Offer(may && Js.Truthy(Company.Info?.Body));
        Items.OfferThings(may && Builder?.IsOpen != true ? _views.Hand?.TakeKey : null);
    }

    /// <summary>Build mode opened or closed, or has another tool.</summary>
    private void TakeBuilding()
    {
        BuildingChanged?.Invoke();
        // It has the engine now: nothing else is in hand
        if (Builder?.IsOpen == true)
        {
            Handling?.Close();
            Meeting?.Close();
            Handling?.LetGo();
            Bag?.Close();
            Body?.Close();
            _chatPanel?.Close();
        }

        OfferThings();
        Place.Draw();
    }

    /// <summary>With binoculars in the hand one sees farther outdoors, and as before once they are put away.</summary>
    private void LookAround()
    {
        Engine? engine = Engine;
        if (engine == null || Bag == null)
        {
            return;
        }

        double was = Items.LeastZoom(), zoom = engine.TargetZoom();
        Items.LookFar(Items.SeesFar(Items.WornBy(Near.Me()), Scene.Items) && IsOutdoors);
        double least = Items.LeastZoom();
        if (least < was)
        {
            if (zoom >= was)
            {
                _nearer = zoom;
            }

            engine.ZoomTo(least);
        }
        else if (zoom < least)
        {
            engine.ZoomTo(_nearer);
        }
    }

    // --- what the engine says ---

    public void OnZoomChanged(double percent)
    {
        if (_zoom != null && _zoom != percent)
        {
            Handling?.Close();
        }

        _zoom = percent;
        Zoomed?.Invoke(percent);
    }

    public bool OnMapChanged(string mapId, double x, double y)
    {
        // The house was taken down while they walked in
        if (!Near.Houses.Open(mapId))
        {
            return false;
        }

        _map = mapId;
        _x = x;
        _y = y;
        Company.Forget();
        _others = 0;
        Builder?.Close();
        Handling?.Drop();
        Handling?.Moved();
        _walker?.Moved();
        if (Engine != null)
        {
            OfferBuilding();
        }

        Bag?.Draw();
        LookAround();
        Company.Live?.At(mapId, x, y, _facing);
        Meeting?.Close();
        Chat?.Open();
        Arrived?.Invoke();
        Renamed?.Invoke();
        return true;
    }

    public void OnLocalMoved(double x, double y, double facing, string? buildingId, string mapId)
    {
        _x = x;
        _y = y;
        _facing = facing;
        _map = mapId;
        Company.Live?.At(mapId, x, y, facing);
        Moved?.Invoke();
        Handling?.Moved();
        _walker?.Moved();
        Bag?.Moved();
        // With a stick nobody walks while it is open: it is the end of the step one was making
        if (Steers == null)
        {
            Meeting?.Close();
        }
    }

    /// <summary>Nothing of the village is selected any more: the click was for something on it.</summary>
    private void SelectNothing(string mapId, MapClick at)
    {
        Place.Clear();
        Handling?.Select(null, mapId, at);
        Place.Draw();
    }

    public void OnObjectSelected(string? objectId, string mapId, double left, double top, double x, double y, double size)
    {
        Meeting?.Close();
        MapClick at = new MapClick(left, top, x, y, size);
        bool carrying = Handling?.IsCarrying == true;
        // What lies there comes first: it is small, and whatever it lies on is not
        Heap? heap = Items.HeapAt(mapId, x, y);
        Animal? animal = heap != null || carrying || Builder?.IsOpen == true ? null : Animals.AnimalAt(mapId, x, y);
        if (animal != null)
        {
            SelectNothing(mapId, at);
            Meeting?.Select(animal.Id, left, top, size);
            return;
        }

        if (heap != null && !carrying)
        {
            SelectNothing(mapId, at);
            if (Bag != null && Bag.IsOffered)
            {
                Bag.Fetch(mapId, heap);
            }
            else if (Company.Account?.State == "guest")
            {
                Say("Sign in to the chat to pick things up.");
            }

            return;
        }

        // A sign stands before its parcel: a click on it is for that one
        string? signed = objectId == null && Place.IsEmpty ? Near.Parcels.SignAt(mapId, x, y) : null;
        if (signed != null)
        {
            Engine?.SetSelection(null, signed);
            SelectPlot(signed);
        }

        Handling?.Select(objectId, mapId, at);
        // There is one panel at a time with a stick: that of the piece, and not of the parcel it stands on
        if (Steers != null && Handling?.IsBusy == true)
        {
            Place.Clear();
            Place.Draw();
        }
    }

    public void OnBuildingSelected(string? buildingId, string mapId)
    {
        Place.SelectBuilding(buildingId);
        ShowPlace(buildingId);
    }

    public void OnPlotSelected(string? plotId, string mapId) => SelectPlot(plotId);

    private void SelectPlot(string? plotId)
    {
        Place.SelectPlot(plotId);
        ShowPlace(plotId);
    }

    private string NameOfParcel(string id)
    {
        Plot? plot = MapNow?.Plots?.Find(item => item.Id == id);
        return plot == null ? "" : Near.Houses.On(id) ? Near.Called(plot) : plot.Name;
    }

    /// <summary>The player stands at the sign of that parcel: the house on it, or the parcel.</summary>
    private void SelectParcel(string id)
    {
        string? house = Near.Houses.On(id) ? "house-" + id : null;
        Engine?.SetSelection(house, house == null ? id : null);
        Place.SelectBuilding(house);
        Place.SelectPlot(house == null ? id : null);
        ShowPlace(id);
    }

    private void ShowPlace(string? chosen)
    {
        if (chosen != null)
        {
            Bag?.Close();
        }

        Place.Draw();
    }

    public Task OnBuildTileSelected(double x, double y, string? objectId)
    {
        return Handling != null && Handling.IsCarrying ? Handling.Put(x, y) : Builder?.Chosen(x, y, objectId) ?? Task.CompletedTask;
    }

    public Task OnBuildTerrainStrokeSelected(Rows<Spot> tiles, string key) => Builder?.Painted(tiles, key) ?? Task.CompletedTask;
    public Task OnBuildWallStrokeSelected(Rows<Spot> tiles, string key) => OnBuildTerrainStrokeSelected(tiles, key);
}
