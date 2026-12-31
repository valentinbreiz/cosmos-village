using System.Threading.Tasks;
using Transpose;
using Transpose.Core;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>
/// What of an account only the page has: the session of the chat beside it, and pictures sent.
///
/// On the chat's site the village shares the browser's origin with WizardChat,
/// which keeps its session in localStorage. That text is read here, never
/// written. WizardChat does not open on a phone, its sign-in included: there the
/// village has one of its own (login.html).
/// </summary>
public static partial class Account
{
    /// <summary>Where WizardChat keeps its accounts. Its key, not ours.</summary>
    public const string AccountsKey = "wizardchat.accounts";
    /// <summary>Where one signs in: the chat, at the root of the site the village is on.</summary>
    public const string Chat = "/";
    /// <summary>And where the chat does not open.</summary>
    public const string Login = "login.html";
    /// <summary>20 MB at half a megabit a second.</summary>
    private const double UploadMs = 300000;

    private static readonly es5.RegExp s_phone = new es5.RegExp("iPhone|iPod|Android.+Mobile", "i");

    /// <summary>
    /// The session of the chat's active account, from the text it stores, or
    /// null. The shape is WizardChat's:
    ///   { active: user id, accounts: { user id: { session: { userId, accessToken, homeserverUrl } } } }
    /// Anything else is no session: a chat that changes its storage makes
    /// guests, not errors.
    /// </summary>
    public static Session? SessionFrom(object? text)
    {
        if (!Js.IsString(text))
        {
            return null;
        }

        KeptAccounts state;
        try
        {
            state = Js.Parse<KeptAccounts>(Js.As<string>(text));
        }
        catch
        {
            return null;
        }

        if (!NetPage.IsRecord(state) || !Js.IsString(state.Active) || !NetPage.IsRecord(state.Accounts))
        {
            return null;
        }

        object accounts = Js.As<object>(state.Accounts);
        string active = Js.As<string>(state.Active);
        if (!NetPage.Owns(accounts, active))
        {
            return null;
        }

        return Sound(Js.Field<KeptAccount>(accounts, active)?.Session);
    }

    /// <summary>
    /// The session to walk under, or null: the village's own, else the one the
    /// chat keeps in this browser. The own one first: somebody signed in here
    /// on purpose, and a session of the chat's that is no longer accepted would
    /// otherwise stand in front of it for good.
    /// </summary>
    public static Session? ReadSession(SiteStorage? storage = null)
    {
        SiteStorage kept = storage ?? NetPage.Storage();
        Session? own = OwnSession(kept);
        if (own != null)
        {
            return own;
        }

        try
        {
            return SessionFrom(kept.Get(AccountsKey));
        }
        catch
        {
            return null;    // a browser that keeps nothing for this site
        }
    }

    /// <summary>
    /// Whether the chat opens in this browser. On a phone WizardChat shows a
    /// page about its apps and nothing else, no sign-in: this is its own rule,
    /// read in its script at v26.12.11.
    /// </summary>
    public static bool ChatOpens(BrowserSeen? browser = null)
    {
        BrowserSeen seen = browser ?? NetPage.Browser();
        return !(seen.UserAgentData?.Mobile ?? NetPage.Fits(s_phone, seen.UserAgent));
    }

    /// <summary>
    /// Hands a picture to the homeserver, for a message to carry: `Mxc`, or
    /// `Why`: large (with `Most`, the bytes it takes, when it says), forbidden,
    /// slow, refused, unreachable, or stopped, by `signal`. Never fails.
    /// </summary>
    public static async Task<Uploaded> Upload(Session session, PastedFile blob, string name, Dom.AbortSignal? signal = null, double wait = UploadMs)
    {
        // Asked first: one too large is told at once, not after minutes on the way
        MatrixAnswer config = await Call(session, "v1/media/config");
        object? most = config.Status == 200 ? Js.FieldOf<object>(config.Body, "m.upload.size") : null;
        if (Js.IsFinite(most) && blob.Size > Js.As<double>(most))
        {
            return new Uploaded(null, "large", Js.As<double>(most));
        }

        try
        {
            HttpAnswer response = await Ask(session, session.Homeserver + "/_matrix/media/v3/upload?filename=" + NetPage.Encoded(name), new HttpOptions
            {
                Method = "POST",
                Cache = "no-store",
                Signal = NetPage.TimeoutOr(wait, signal),
                Body = blob,    // which says its own kind
            });
            if (!response.Ok)
            {
                return new Uploaded(null, response.Status == 403 ? "forbidden" : response.Status == 413 ? "large" : response.Status == 429 ? "slow" : "refused");
            }

            object? mxc = Js.As<MatrixBody?>(await response.Json())?.ContentUri;
            return Js.IsString(mxc) && AccountRules.PartsOf(Js.As<string>(mxc)) != null ? new Uploaded(Js.As<string>(mxc)) : new Uploaded(null, "refused");
        }
        catch
        {
            return new Uploaded(null, signal != null && signal.aborted ? "stopped" : "unreachable");
        }
    }
}

/// <summary>What came of handing a picture to the homeserver: `Mxc`, or `Why` not.</summary>
public sealed class Uploaded
{
    public readonly string? Mxc;
    /// <summary>"large" (with `Most`, the bytes it takes, when it says), "forbidden", "slow", "refused", "unreachable" or "stopped".</summary>
    public readonly string? Why;
    public readonly double? Most;

    public Uploaded(string? mxc, string? why = null, double? most = null)
    {
        Mxc = mxc;
        Why = why;
        Most = most;
    }
}

/// <summary>What a browser says it is: `navigator`.</summary>
[ObjectLiteral]
public sealed class BrowserSeen
{
    [Name("userAgent")] public string? UserAgent;
    [Name("userAgentData")] public BrowserData? UserAgentData;
}

[ObjectLiteral]
public sealed class BrowserData
{
    [Name("mobile")] public bool? Mobile;
}

/// <summary>What WizardChat stores: { active, accounts: { user id: { session } } }.</summary>
[ObjectLiteral]
internal sealed class KeptAccounts
{
    [Name("active")] public object? Active;
    [Name("accounts")] public object? Accounts;
}

[ObjectLiteral]
internal sealed class KeptAccount
{
    [Name("session")] public object? Session;
}
