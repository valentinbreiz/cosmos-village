using System;
using System.Threading.Tasks;

namespace Village;

/// <summary>Signing in to the village, and out of it: the steps, and what is said when one fails. The page has a form for it (Login.cs), a console a screen.</summary>
public static class Entry
{
    public const string Other = "Only accounts of " + Account.Server + " can sign in here.";
    public const string Unreachable = "The chat's server does not answer. Try again.";
    private const string Wrong = "Wrong username or password.";
    private const string Refused = "Sign-in failed. Try again.";

    /// <summary>What to say of a homeserver that asks to wait.</summary>
    private static string TooFast(double seconds)
    {
        double minutes = Math.Ceiling(seconds / 60);
        return "Too many tries. Wait " + (seconds < 60 ? Js.Text(seconds) + " second" + (seconds == 1 ? "" : "s")
            : Js.Text(minutes) + " minute" + (minutes == 1 ? "" : "s")) + ".";
    }

    /// <summary>Where the accounts are: the homeserver the page may talk to, as its own server names it (Caddyfile). Null without an answer.</summary>
    private static async Task<string?> AccountsAt()
    {
        try
        {
            HttpAnswer answer = await NetPage.Fetch("homeserver", new HttpOptions { Cache = "no-store" });
            return answer.Ok ? Account.Homeserver(NetPage.Trim(await answer.Text())) : null;
        }
        catch
        {
            return null;
        }
    }

    /// <summary>Signs in as `user` (Account.AccountNamed), and keeps the session. What went wrong, or "". `unkept`: what to say where nothing can be kept.</summary>
    public static async Task<string> SignInAs(string user, string password, string unkept)
    {
        string? server = await AccountsAt();
        if (server == null)
        {
            return Unreachable;
        }

        SignedIn done = await Account.SignIn(server, user, password);
        if (done.Session == null)
        {
            return done.Why == "slow" ? TooFast(done.Seconds ?? 1) : done.Why == "wrong" ? Wrong : done.Why == "unreachable" ? Unreachable : Refused;
        }

        if (Account.KeepSession(done.Session))
        {
            return "";
        }

        // Nobody will hold that token: the homeserver forgets it too
        await Account.SignOut(done.Session);
        return unkept;
    }

    /// <summary>Ends the session signed in to from here. What went wrong, or "".</summary>
    public static async Task<string> Leave()
    {
        Session? session = Account.OwnSession();
        // Kept until the homeserver has forgotten it: a token thrown away here
        // alone would go on opening the account
        if (session != null && !await Account.SignOut(session))
        {
            return Unreachable;
        }

        Account.ForgetSession();
        return "";
    }
}
