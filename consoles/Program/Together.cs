using System;
using System.Threading.Tasks;

namespace Village;

/// <summary>
/// The player among the others: a guest, or the member somebody signed in as on this console. What Host is on the page,
/// for what a console shows of it. Nothing here draws.
/// </summary>
internal sealed class Together
{
    public const string Guest = "guest", Asking = "asking", Unreachable = "unreachable", Refused = "refused", Connecting = "connecting", Joined = "live", Offline = "offline", Elsewhere = "elsewhere";
    private const string Unkept = "This console could not keep your account.";

    private readonly Scene _scene;
    private readonly Character? _me;
    private readonly string _guestId, _guestName;
    private Session? _session;
    private Live? _live;
    /// <summary>Whose handlers are listened to: the last connection's.</summary>
    private object? _turn;

    public readonly Neighbours Near;
    /// <summary>One of those above: "guest" without an account, "asking" while the homeserver is asked whose it is, then what Live says.</summary>
    public string State { get; private set; } = Guest;
    /// <summary>How many others are on the map.</summary>
    public int People { get; private set; }
    /// <summary>The member's name, or "".</summary>
    public string Name => Near.Member?.Name ?? "";
    public string UserId => _session?.UserId ?? "";
    /// <summary>Something of what is above is not as it was.</summary>
    public Action? Changed;

    /// <summary>To be made before the engine: it adds the rooms of the houses to the maps.</summary>
    public Together(Scene scene, Func<LivePlace> where)
    {
        _scene = scene;
        _me = scene.Characters.Find(character => character.IsLocalPlayer);
        _guestId = _me?.UserId ?? "";
        _guestName = _me?.Name ?? "";
        Near = new Neighbours(scene) { Where = where, Me = () => _me?.UserId, Named = () => Changed?.Invoke(), Housed = () => Changed?.Invoke() };
    }

    private void Tell(string state)
    {
        State = state;
        Changed?.Invoke();
    }

    /// <summary>The engine runs: whoever signed in before is asked for, and the village is made as it is now.</summary>
    public async Task Begin(Engine engine)
    {
        Near.Engine = engine;
        Task changed = Near.TakeChanged(Neighbours.AskChanged());
        await Join();
        await changed;
    }

    /// <summary>In as whoever this console keeps, if any.</summary>
    private async Task Join()
    {
        Session? session = _session = Account.OwnSession();
        if (session == null)
        {
            Tell(Guest);
            return;
        }

        Tell(Asking);
        Identity who = await Account.Identify(session);
        if (_session != session)
        {
            return;     // out meanwhile, or another
        }

        if (who.State != "member")
        {
            if (who.State == "refused")
            {
                // Over for good
                Account.ForgetSession();
                _session = null;
            }

            Tell(who.State == "refused" ? Refused : Unreachable);
            return;
        }

        if (_me != null)
        {
            _me.UserId = who.UserId ?? "";
            _me.Name = who.Name ?? "";
        }

        _scene.LocalMemberId = who.UserId ?? "";
        Near.Member = who;
        NetPage.Loose(TakeFace(who));
        Tell(Connecting);
        _live = Near.Live = new Live(session, NetPage.LiveAddress(), Near.Where(), Handlers());
    }

    private async Task TakeFace(Identity who)
    {
        string? address = who.Avatar == null ? null : await who.Avatar;
        if (address != null && _me != null && Near.Member == who)
        {
            _me.AvatarUrl = address;
        }
    }

    private LiveHandlers Handlers()
    {
        // One that was left still says that nobody is there, a frame later
        object turn = _turn = new object();
        LiveHandlers on = new LiveHandlers();
        Near.Listen(on);
        on.Welcome = Near.Welcome;
        on.Bag = Near.Dress;
        on.Says = (map, piece, text, who) => Near.ShowSaid(map, piece, text);
        on.People = (list, indoors) =>
        {
            if (_turn != turn)
            {
                return;
            }

            Near.Meet(list);
            if (People != list.Count)
            {
                People = list.Count;
                Changed?.Invoke();
            }
        };
        on.State = state =>
        {
            if (_turn == turn)
            {
                Tell(state);
            }
        };
        return on;
    }

    /// <summary>The player stands there now.</summary>
    public void At(string map, double x, double y, double facing) => _live?.At(map, x, y, facing);

    /// <summary>Signs in with what is typed. What went wrong, or "".</summary>
    public async Task<string> SignIn(string typed, string password)
    {
        string? user = Account.AccountNamed(typed);
        if (user == null)
        {
            return Entry.Other;
        }

        string wrong = await Entry.SignInAs(user, password, Unkept);
        if (wrong == "")
        {
            Part();
            NetPage.Loose(Join());
        }
        else if (wrong == Entry.Unreachable && NetPage.LastError == Wires.Clock)
        {
            // No certificate is of its day: nothing else would say why
            wrong = "Set the date and the time of this console, then try again.";
        }

        return wrong;
    }

    /// <summary>Signs out: a guest again. What went wrong, or "".</summary>
    public async Task<string> SignOut()
    {
        string wrong = await Entry.Leave();
        if (wrong == "")
        {
            Part();
            Tell(Guest);
            NetPage.Loose(Near.TakeChanged(Neighbours.AskChanged()));
        }

        return wrong;
    }

    /// <summary>Tries again: the homeserver did not answer, or the village is open somewhere else.</summary>
    public void Again()
    {
        Part();
        NetPage.Loose(Join());
    }

    /// <summary>The game ends: the server is told, and does not wait for them.</summary>
    public void Leave()
    {
        _turn = null;
        _live?.Stop();
    }

    /// <summary>Nobody but a guest is here any more.</summary>
    private void Part()
    {
        _turn = null;
        _live?.Stop();
        _live = Near.Live = null;
        Near.Member = null;
        _session = null;
        if (_me != null)
        {
            _me.UserId = _guestId;
            _me.Name = _guestName;
            _me.AvatarUrl = "";
        }

        _scene.LocalMemberId = _guestId;
        Near.Meet(new Rows<LivePerson>());
        People = 0;
    }
}
