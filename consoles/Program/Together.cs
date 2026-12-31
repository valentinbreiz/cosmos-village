using System;
using System.Threading.Tasks;

namespace Village;

/// <summary>
/// The account somebody signed in with on this console: asks for whoever is kept, signs in and out, and brings them among
/// the others (Company). Nothing here draws.
/// </summary>
internal sealed class Together
{
    /// <summary>Before there is a connection, which has its own words (LiveStates).</summary>
    public const string Guest = "guest", Asking = "asking", Unreachable = "unreachable";
    private const string Unkept = "This console could not keep your account.";

    private readonly Game _game;
    private readonly Company _company;
    private Session? _session;

    /// <summary>Something of what is below is not as it was, or of the place one is at.</summary>
    public Action? Changed;

    public Together(Game game)
    {
        _game = game;
        _company = game.Company;
        game.Connected = () => Tell(_company.State ?? Guest);
        game.Renamed = () => Changed?.Invoke();
    }

    /// <summary>Guest without an account, Asking while the homeserver is asked whose it is, then one of LiveStates.</summary>
    public string State { get; private set; } = Guest;

    /// <summary>The member's name, or "".</summary>
    public string Name => _company.Member?.Name ?? "";
    public string UserId => _session?.UserId ?? "";

    /// <summary>How many others are on the map.</summary>
    public int People => _company.People;

    private void Tell(string state)
    {
        State = state;
        Changed?.Invoke();
    }

    /// <summary>The engine runs: whoever signed in before is asked for, and the village is made as it is now.</summary>
    public async Task Begin()
    {
        Task changed = _game.Near.TakeChanged(Neighbours.AskChanged());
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

        if (_company.Become(who))
        {
            Tell(LiveStates.Connecting);
            _game.Join(session, NetPage.LiveAddress());
        }
        else if (who.State == "refused")
        {
            // Over for good
            Account.ForgetSession();
            _session = null;
            Tell(LiveStates.Refused);
        }
        else
        {
            Tell(Unreachable);
        }
    }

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
            Again();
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
            NetPage.Loose(_game.Near.TakeChanged(Neighbours.AskChanged()));
        }

        return wrong;
    }

    /// <summary>In again as whoever is kept now: they just signed in, the homeserver did not answer, or the village was open somewhere else.</summary>
    public void Again()
    {
        Part();
        NetPage.Loose(Join());
    }

    /// <summary>The game ends.</summary>
    public void Leave() => _company.Leave();

    private void Part()
    {
        _company.Part();
        _session = null;
    }
}
