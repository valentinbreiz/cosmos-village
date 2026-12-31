using System;
using System.Threading.Tasks;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>
/// The village on a page (host.js): what is the browser's alone around the game,
/// which is the same everywhere (Game). It finds who the player is in the
/// account the chat is signed in to, or on a phone the one signed in to from
/// here (login.html), reads the world, and gives the game its panels.
///
/// What only the page has is made here too: the room of the map (Chat), the
/// music of the club, the film of the cinema, the arcade, the small map. The
/// rest of this class is in Host.World.cs, what the world is read from, and
/// Host.Listen.cs, what is drawn when something happens in the game.
///
/// A guest walks alone: all but the account need a member. They see the village
/// as it is furnished and painted when they come.
/// </summary>
public sealed partial class Host
{
    /// <summary>How long the village waits for the homeserver before it starts without it.</summary>
    private const double AccountWaitMs = 1500;
    /// <summary>The map inside the cinema (cinema.py). The live server says what plays there, and on which.</summary>
    private const string Hall = "6";

    /// <summary>What a guest reads beside the zoom, and why they are one. The token on the map already says "Guest".</summary>
    private static readonly Phrases s_guest = new Phrases(Rows.Of(
        "guest", "Sign in",
        "refused", "Sign in again",
        "unreachable", "chat unreachable"));
    private static readonly Phrases s_whyGuest = new Phrases(Rows.Of(
        "guest", "Signed in to the chat, you walk here under your own name.",
        "refused", "The chat no longer accepts the session kept in this browser.",
        "unreachable", "The chat's server did not answer. Reload the page to ask again."));

    /// <summary>What the page shows, and what a test can read.</summary>
    private readonly HostView _view = HostView.Make();
    private readonly Dom.HTMLCanvasElement _canvas = Find<Dom.HTMLCanvasElement>("village-canvas");
    /// <summary>Whether the page is steered with a finger: on a phone, or where the main pointer is one.</summary>
    private readonly bool _finger = Screen.IsPhone() || Screen.IsTouched();
    private Session? _session;
    private Game _game = null;
    private Chat _chat = null;
    private MusicPanel _music = null;
    private Film _film = null;
    private Arcade _arcade = null;
    /// <summary>The map made small, in the corner, once the engine runs.</summary>
    private Minimap? _minimap;
    private HostGlobal _global = null;

    private static T Find<T>(string id) => Elements.ById<T>(id);

    /// <summary>What the module does as it is read.</summary>
    public void Run()
    {
        // Apart from the village itself: one that did not start may be what a
        // newer one repairs
        Dom.HTMLElement update = Find<Dom.HTMLElement>("village-update");
        Update.WatchBuild(Screen.Build(), newer => { update.hidden = !newer; });
        Events.Listen(Find<Dom.HTMLElement>("village-update-reload"), "click", _ => Screen.Reload());
        Events.Listen(Find<Dom.HTMLElement>("village-update-later"), "click", _ => { update.hidden = true; });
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
            Screen.Complain(error);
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
                string? way = member ? (own ? Account.Login : null) : who.State == "unreachable" ? null : Account.ChatOpens() ? Account.Chat : Account.Login;
        Dom.HTMLElement text = Elements.Make<Dom.HTMLElement>(way != null ? "a" : "span");
        text.textContent = member ? who.Name ?? "" : s_guest.Of(who.State);
        if (way != null)
        {
            Js.As<Dom.HTMLAnchorElement>(text).href = way;
        }

        Elements.FillWith(box, text);
        box.title = member ? who.UserId ?? "" : s_whyGuest.Of(who.State);
        Elements.SetData(box, "state", who.State);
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
        Events.ListenAll("storage", e =>
        {
            string? key = Events.KeptKey(e);
            if ((key == null || key == Account.AccountsKey || key == Account.OwnKey) && IsSomebodyElse())
            {
                Screen.Reload();
            }
        });
        Events.ListenAll("pageshow", e =>
        {
            if (Events.IsPersisted(e) && IsSomebodyElse())
            {
                Screen.Reload();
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
        Scene scene = await ReadScene();
        NameArtists(scene);
        _game = new Game(scene, _finger, ViewsOf(scene));
        ListenGame();
        _view.MapId = _game.MapId;
        if (_game.Company.Me != null)
        {
            KnowPlace();
        }

        _music = Music.MakeMusic(MusicPage());
        _film = MakeFilm();
        _chat = new Chat(_game, _view, _session, _canvas, _finger, () => _film.Hush);
        _arcade = new Arcade(_canvas, words => _game.Say(words), () => { _view.Arcade = _arcade.State; });
        Find<Dom.HTMLElement>("village-title").textContent = Js.Field<string>(scene, "title");
        DrawMap();
        // What a test reads; the engine joins it once it runs
        _global = HostGlobal.Make(scene, _view, _music, _film, _chat.Stay);
        // The homeserver has answered before the world is read, as a rule, and
        // the player starts as themselves. A slow one does not hold the village
        // up: they start as a guest and change when it answers
        Identity? early = await NetPage.Within(asked, AccountWaitMs);
        if (early != null)
        {
            Become(early);
        }
        else
        {
            NetPage.Loose(BecomeLater(asked));
        }

        StartEngine();
        NetPage.Loose(ShowAtlas(scene.BuildCatalogImageUrl));
        NetPage.Loose(_game.Near.TakeChanged(changed));
        Join();
        ListenPage(Js.Sure(_game.Engine));
    }

    private GameViews ViewsOf(Scene scene)
    {
        return new GameViews
        {
            Pieces = new PieceBox(_canvas),
            Building = new BuildPanel(_canvas, scene),
            Bag = new BagPanel(_canvas, _finger),
            Body = new BodyPanel(),
            Animals = new MeetingBox(_canvas),
            Place = new PlacePanel(_canvas),
            Free = () => !_chat.HasLargePicture && !_arcade.Open,
        };
    }

    private void StartEngine()
    {
        // Whether the engine draws its resting joystick: where the page is
        // steered with a finger. Not a count of touch points, which the engine
        // asked upstream (build.py takes that out): LibreWolf answers five on a
        // desktop. A real touch turns the joystick on in any case
        _global.Engine = _game.Start(new EngineLog(_game, _view.Calls));
        _global.Minimap = _minimap = new Minimap(new MinimapOptions
        {
            Engine = Js.Sure(_game.Engine),
            Canvas = _canvas,
            Where = () => new MinimapPlace(_game.MapNow, _game.NameOf(_game.MapId)),
            Player = () => MinimapPerson.Of(_game.Here.X, _game.Here.Y, _game.Company.Me?.AvatarUrl),
            Change = () => { _view.Minimap = _minimap?.State; },
        });
    }

    /// <summary>The homeserver said who the player is.</summary>
    private void Become(Identity who)
    {
        _view.Account = HostAccount.Of(who.State, who.UserId ?? null, who.Name ?? null);
        ShowAccount(who, _session != null && _session.Own);
        // Over for good: the page to sign in would say one still is
        if (who.State == "refused" && _session != null && _session.Own)
        {
            Account.ForgetSession();
        }

        bool member = _game.Company.Become(who);
        _chat.DrawChat();
        if (member)
        {
            Join();
        }
        else
        {
            _film.Begin();
            _music.Begin();
        }
    }

    private async Task BecomeLater(Task<Identity> asked) => Become(await asked);

    /// <summary>A member, once the engine runs: the village is no longer walked alone.</summary>
    private void Join()
    {
        if (_game.Company.Member == null || _game.Engine == null)
        {
            return;
        }

        _chat.Stay?.Begin();
        _game.Join(Js.Sure(_session), Screen.LiveAddress());
        KnowCompany();
        _global.Live = _game.Company.Live;
        _chat.DrawChat();
    }

    private void ListenPage(Engine engine)
    {
        Events.Listen(Find<Dom.HTMLElement>("village-zoom-in"), "click", _ => engine.ZoomIn());
        Events.Listen(Find<Dom.HTMLElement>("village-zoom-out"), "click", _ => engine.ZoomOut());
        Events.Listen(Find<Dom.HTMLElement>("village-zoom-reset"), "click", _ => engine.ResetZoom());
        // Keys go to the engine through the window, but a click on a button
        // leaves the focus on it, where Space and Enter would press it again.
        // Not those of the line to write: the focus stays in its box. Nor the
        // one of a large picture, which gives it back to where it was
        Rows<Dom.HTMLElement> buttons = Elements.All<Dom.HTMLElement>("button[type=button]:not(dialog *, .village-chat-held *)");
        for (int i = 0; i < buttons.Count; i++)
        {
            Events.Listen(buttons[i], "click", _ => GiveKeysBack());
        }

        GiveKeysBack();
    }

    /// <summary>The keys walk again.</summary>
    private void GiveKeysBack() => Elements.Focus(_canvas);
}
