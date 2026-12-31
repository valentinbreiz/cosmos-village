using System;
using System.Threading.Tasks;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>
/// What stands around Valour's village engine in place of Valour (host.js).
///
/// The engine draws the world and moves the player. It asks for three things: a
/// canvas, a scene, and an object it calls back (IEngineHost). In Valour that
/// object is a Blazor component, which then talks to Valour's servers. Here it is
/// this class, and what it talks to is Matrix:
///
///   Account     who the player is: the account the chat is signed in to, or on a
///               phone the one signed in to from here (login.html)
///   Live        who else is on the map, through the village's live server
///   RoomWatch   the Matrix room said on each map, read and written as the member
///
/// Each other part of the village has its own class, made and told of what
/// happens from here. This file has the start; the rest is in Host.*.cs: the
/// card of a place and the parcels (Place), the room of a building (Link), what
/// is said (Chat), the picture one sends (Held), those of the room (Pictures),
/// its videos (Videos), lines said aloud and the page kept awake (Aloud), the
/// panels (Panels), what members do (Deeds), the live server (Others), what the
/// engine tells (Engine), and all the words (Words).
///
/// A guest walks alone: all but the account need a member. They see the village
/// as it is furnished and painted when they come.
/// </summary>
public sealed partial class Host : IEngineHost
{
    /// <summary>How long the village waits for the homeserver before it starts without it.</summary>
    private const double AccountWaitMs = 1500;
    /// <summary>The map inside the cinema (cinema.py). The live server says what plays there, and on which.</summary>
    private const string Hall = "6";

    /// <summary>What the page shows, and what a test can read.</summary>
    private readonly HostView _view = HostView.Make();
    private readonly Dom.HTMLCanvasElement _canvas = Find<Dom.HTMLCanvasElement>("village-canvas");
    private Session? _session;
    private Scene _scene = null;
    /// <summary>The maps by their id, the rooms of the houses with them.</summary>
    private readonly Table<string, Map> _maps = new Table<string, Map>();
    /// <summary>The player as the scene has them. The engine reads their id, name and picture there each time it draws.</summary>
    private Character? _me;
    private HostGlobal _global = null;

    private Engine? _engine;
    /// <summary>Who the player is, once the homeserver said a member.</summary>
    private Identity? _member;
    /// <summary>The connection to the live server.</summary>
    private Live? _live;
    /// <summary>Map id -> LiveRoom, as the live server lists them: a plain object.</summary>
    private object _rooms = NetPage.Nothing<object>();

    /// <summary>The village as its members make it, on the maps and on the engine.</summary>
    private Neighbours _near = null;
    private HouseKeeper _houses => _near.Houses;
    private FurnitureKeeper _furniture => _near.Furniture;
    private ParcelKeeper _parcels => _near.Parcels;
    private PaintKeeper _paint => _near.Paint;
    private MusicPanel _music = null;
    private Film _film = null;
    private Arcade _arcade = null;
    // Made once the engine runs
    /// <summary>The panel one furnishes from.</summary>
    private Palette? _palette;
    /// <summary>What a click on a piece of furniture opens.</summary>
    private Objects? _objects;
    /// <summary>What the player carries.</summary>
    private BagKeeper? _bag;
    /// <summary>And how they are.</summary>
    private BodyKeeper? _body;
    /// <summary>What a click on an animal opens.</summary>
    private Meeting? _meeting;
    /// <summary>The map made small, in the corner.</summary>
    private Minimap? _minimap;

    private static T Find<T>(string id) => PanelDom.ById<T>(id);

    /// <summary>What the module does as it is read.</summary>
    public void Run()
    {
        // Apart from the village itself: one that did not start may be what a
        // newer one repairs
        Dom.HTMLElement update = Find<Dom.HTMLElement>("village-update");
        Update.WatchBuild(HostPage.Build(), newer => { update.hidden = !newer; });
        PanelDom.Listen(Find<Dom.HTMLElement>("village-update-reload"), "click", _ => HostPage.Reload());
        PanelDom.Listen(Find<Dom.HTMLElement>("village-update-later"), "click", _ => { update.hidden = true; });
        NetPage.Loose(Begin());
    }

    private async Task Begin()
    {
        try
        {
            await Start();
        }
        catch (Exception error)
        {
            HostPage.Complain(error);
            Show(error.Message == "" ? "The village did not start." : error.Message);
        }
    }

    private static void Show(string message)
    {
        Dom.HTMLElement status = Find<Dom.HTMLElement>("village-status");
        status.textContent = message;
        status.hidden = message == "";
    }

    /// <summary>
    /// Who the player is, beside the zoom: a member's name, or the way to sign in.
    /// `own`: they signed in from here, and their name leads to where they sign out.
    /// </summary>
    private static void ShowAccount(Identity who, bool own)
    {
        Dom.HTMLElement box = Find<Dom.HTMLElement>("village-account");
        bool member = who.State == "member";
        Rows<string> said = member ? Rows.Of(who.Name ?? "", who.UserId ?? "") : s_guest.Get(who.State) ?? Rows.Of("", "");
        string? way = member ? (own ? Account.Login : null) : who.State == "unreachable" ? null : Account.ChatOpens() ? Account.Chat : Account.Login;
        Dom.HTMLElement text = PanelDom.Make<Dom.HTMLElement>(way != null ? "a" : "span");
        text.textContent = said[0];
        if (way != null)
        {
            Js.As<Dom.HTMLAnchorElement>(text).href = way;
        }

        HostPage.Fill(box, text);
        box.title = said[1];
        PanelDom.SetData(box, "state", who.State);
        box.hidden = false;
    }

    /// <summary>
    /// Whether the chat signed in, out, or to another account, in another tab or
    /// before one came back to this one: the village starts again as whoever is
    /// there now. A token renewed for the same member changes nothing.
    /// </summary>
    private bool IsSomebodyElse()
    {
        Session? now = Account.ReadSession(), session = _session;
        if (_view.Account != null && _view.Account.State == "member")
        {
            return now == null || now.UserId != _view.Account.UserId;
        }

        return now != null && (session == null || now.UserId != session.UserId || now.AccessToken != session.AccessToken);
    }

    private void FollowAccount()
    {
        HostPage.ListenAll("storage", e =>
        {
            string? key = HostPage.KeptKey(e);
            if ((key == null || key == Account.AccountsKey || key == Account.OwnKey) && IsSomebodyElse())
            {
                HostPage.Reload();
            }
        });
        HostPage.ListenAll("pageshow", e =>
        {
            if (HostPage.IsPersisted(e) && IsSomebodyElse())
            {
                HostPage.Reload();
            }
        });
    }

    private async Task Start()
    {
        // Asked now, beside the world: who the player is
        _session = Account.ReadSession();
        Task<Identity> asked = Account.Identify(_session);
        FollowAccount();
        // What members changed of the furniture. A member is told again when the
        // live server knows them; a guest only has this
        Task<ToldChanges?> changed = Neighbours.AskChanged();
        _scene = await ReadScene();
        NameArtists();

        // The rooms of the houses are maps like the others from here on
        _near = new Neighbours(_scene);
        _near.Where = () => LivePlace.Of(_view.MapId, _view.X, _view.Y, _view.Facing);
        _near.Me = Me;
        ListenNear();
        for (int i = 0; i < _scene.Maps.Count; i++)
        {
            _maps.Set(_scene.Maps[i].Id, _scene.Maps[i]);
        }

        Body.Know(_scene.Body);
        _music = Music.MakeMusic(MusicPage());
        _film = MakeFilm();
        ListenPlace();
        ListenLink();
        ListenHeld();
        ListenPictures();
        ListenChat();
        ReadyStay();
        _arcade = new Arcade(_canvas, words => _objects?.Say(words), () => { _view.Arcade = _arcade.State; });

        Find<Dom.HTMLElement>("village-title").textContent = Js.Field<string>(_scene, "title");
        _me = _scene.Characters.Find(character => character.IsLocalPlayer);
        _view.MapId = _scene.StartingMapId;
        if (_me != null)
        {
            _view.X = _me.X;
            _view.Y = _me.Y;
        }

        DrawMap();
        // What a test reads; the engine joins it once it runs
        _global = HostGlobal.Make(_scene, _view, _music, _film, _stay);

        // The homeserver has answered before the world is read, as a rule, and
        // the player starts as themselves. A slow one does not hold the village
        // up: they start as a guest and change when it answers
        Identity? early = await HostPage.Within(asked, AccountWaitMs);
        if (early != null)
        {
            Become(early);
        }
        else
        {
            NetPage.Loose(BecomeLater(asked));
        }

        Engine engine = StartEngine();
        ReadyPalette(engine);
        ReadyObjects(engine);
        ReadyBag();
        ReadyBody();
        ReadyMeeting();
        NetPage.Loose(_near.TakeChanged(changed));
        if (_member != null)
        {
            Together(_member);
        }

        ListenPage(engine);
    }

    private Engine StartEngine()
    {
        // Whether the engine draws its resting joystick: where the page is
        // steered with a finger. Not a count of touch points, which the engine
        // asked upstream (build.py takes that out): LibreWolf answers five on a
        // desktop. A real touch turns the joystick on in any case
        Engine engine = new Engine("village-canvas", this, _scene, _finger);
        _engine = _near.Engine = engine;
        _global.Engine = engine;
        MinimapOptions options = new MinimapOptions();
        options.Engine = engine;
        options.Canvas = _canvas;
        options.Where = () => new MinimapPlace(_maps.Get(_view.MapId), PlaceName());
        options.Player = () => MinimapPerson.Of(_view.X, _view.Y, _me?.AvatarUrl);
        options.Change = () => { _view.Minimap = _minimap?.State; };
        _minimap = new Minimap(options);
        _global.Minimap = _minimap;
        return engine;
    }

    /// <summary>
    /// The scene as built has a guest for player. A member takes their own id,
    /// name and picture: the engine reads all three from `_me` each time it draws,
    /// so they can come once it runs.
    /// </summary>
    private void Become(Identity who)
    {
        _view.Account = HostAccount.Of(who.State, who.UserId ?? null, who.Name ?? null);
        ShowAccount(who, _session != null && _session.Own);
        // Over for good: the page to sign in would say one still is
        if (who.State == "refused" && _session != null && _session.Own)
        {
            Account.ForgetSession();
        }

        DrawChat();
        if (who.State != "member" || _me == null)
        {
            _film.Begin();
            _music.Begin();
            return;
        }

        _me.UserId = who.UserId ?? "";
        _me.Name = who.Name ?? "";
        _scene.LocalMemberId = who.UserId ?? "";
        NetPage.Loose(TakeFace(_me, who));
        _member = _near.Member = who;
        if (_engine != null)
        {
            Together(who);
        }
    }

    private async Task BecomeLater(Task<Identity> asked)
    {
        Become(await asked);
    }

    private async Task TakeFace(Character me, Identity who)
    {
        Task<string?>? asked = who.Avatar;
        string? address = asked == null ? null : await asked;
        if (address == null || address == "")
        {
            return;
        }

        me.AvatarUrl = address;
        _minimap?.Moved();
        if (_view.Account != null)
        {
            _view.Account.Avatar = true;
        }
    }

    private void ListenPage(Engine engine)
    {
        PanelDom.Listen(Find<Dom.HTMLElement>("village-zoom-in"), "click", _ => engine.ZoomIn());
        PanelDom.Listen(Find<Dom.HTMLElement>("village-zoom-out"), "click", _ => engine.ZoomOut());
        PanelDom.Listen(Find<Dom.HTMLElement>("village-zoom-reset"), "click", _ => engine.ResetZoom());
        PanelDom.Listen(Find<Dom.HTMLElement>("village-place-enter"), "click", _ =>
        {
            Building? building = BuildingOf(_view.Building);
            if (building != null && Js.Truthy(building.InteriorMapId))
            {
                NetPage.Loose(engine.SetMap(Js.As<string>(building.InteriorMapId)));
            }
        });
        // Keys go to the engine through the window, but a click on a button
        // leaves the focus on it, where Space and Enter would press it again.
        // Not those of the line to write: the focus stays in its box. Nor the
        // one of a large picture, which gives it back to where it was
        Rows<Dom.HTMLElement> buttons = PanelDom.All<Dom.HTMLElement>("button[type=button]:not(dialog *, .village-chat-held *)");
        for (int i = 0; i < buttons.Count; i++)
        {
            PanelDom.Listen(buttons[i], "click", _ => GiveKeysBack());
        }

        GiveKeysBack();
    }

    /// <summary>The keys walk again.</summary>
    private void GiveKeysBack()
    {
        PanelDom.Focus(_canvas);
    }
}
