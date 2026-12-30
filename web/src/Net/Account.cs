using Transpose.Core;

namespace Village;

/// <summary>
/// Who the player is (account.js): the account the chat is signed in to, in
/// this browser, or on a phone the one signed in to from here.
///
/// On the chat's site the village shares the browser's origin with WizardChat,
/// which keeps its session in localStorage. That text is read here, never
/// written, and three things are taken from it: who (a Matrix user id), where
/// (their homeserver) and the access token.
///
/// WizardChat does not open on a phone, its sign-in included. There the village
/// has one of its own (login.html), and keeps the same three things under a key
/// of its own. The password goes to the homeserver, once, and is kept nowhere.
///
/// The token is the member's whole account. Here it
///   - goes to the homeserver of its own session, in the Authorization header
///     of the requests made through `Ask` below, and nowhere else: not into an
///     address, a log, or anything the page keeps or shows. Those requests are:
///     who am I, a member's profile and picture, the rooms of the maps
///     (Rooms.cs), the pictures sent there and those the member sends,
///     `OpenId`, and `SignOut`
///   - never goes to the village's own server (Live.cs). That one is shown a
///     token of another kind, which the homeserver makes for this and which
///     proves a name and opens nothing (`OpenId`)
///   - is never renewed: a token the homeserver refuses makes a guest. Renewing
///     is the chat's to do, and a second renewal would sign it out
///
/// This half reads and keeps the session. Account.Asks.cs has the requests.
/// Nothing here touches the page.
/// </summary>
public static partial class Account
{
    /// <summary>Where WizardChat keeps its accounts. Its key, not ours.</summary>
    public const string AccountsKey = "wizardchat.accounts";
    /// <summary>Where the village keeps the account signed in to from its own page.</summary>
    public const string OwnKey = "village.account";
    /// <summary>Where one signs in: the chat, at the root of the site the village is on.</summary>
    public const string Chat = "/";
    /// <summary>And where the chat does not open.</summary>
    public const string Login = "login.html";
    /// <summary>The server whose accounts walk here, as their names end.</summary>
    public const string Server = "gocosmos.org";
    /// <summary>The longest name drawn under a token, in characters.</summary>
    public const int NameLength = 32;
    /// <summary>The kinds of picture drawn here, and sent from here.</summary>
    public static readonly Rows<string> PictureTypes = Rows.Of("image/png", "image/jpeg", "image/webp", "image/gif");

    private static readonly es5.RegExp s_userId = new es5.RegExp(@"^@[^\s:]+:[^\s]+$", "u");
    /// <summary>What a header can carry.</summary>
    private static readonly es5.RegExp s_token = new es5.RegExp(@"^[\x21-\x7e]+$");
    private static readonly es5.RegExp s_mxc = new es5.RegExp(@"^mxc:\/\/([A-Za-z0-9.-]+(?::\d{1,5})?|\[[0-9A-Fa-f:.]+\](?::\d{1,5})?)\/([A-Za-z0-9_-]+)$");
    /// <summary>
    /// Not drawn, or drawn to mislead: controls, the marks that turn the
    /// direction of text around, the space of no width. The joiners that
    /// scripts and emoji need (U+200C, U+200D) stay.
    /// </summary>
    private static readonly es5.RegExp s_unseen = new es5.RegExp(@"[\u0000-\u001f\u007f-\u009f\u200b\u200e\u200f\u2028-\u202e\u2060-\u2069\ufeff]", "gu");
    private static readonly es5.RegExp s_spaces = new es5.RegExp(@"\s+", "gu");
    private static readonly es5.RegExp s_twoSpaces = new es5.RegExp(" {2,}", "g");
    private static readonly es5.RegExp s_lastSlashes = new es5.RegExp(@"\/+$");
    private static readonly es5.RegExp s_phone = new es5.RegExp("iPhone|iPod|Android.+Mobile", "i");
    private static readonly es5.RegExp s_named = new es5.RegExp(@"^@?([^\s:@]+)(?::(\S+))?$", "u");
    private static readonly Rows<string> s_here = Rows.Of("localhost", "127.0.0.1", "[::1]");

    /// <summary>
    /// The address a session gives for its homeserver, as one to ask, or null.
    /// A token only travels encrypted: https, or this machine itself (a lab).
    /// </summary>
    public static string? Homeserver(object? value)
    {
        if (!Js.IsString(value))
        {
            return null;
        }

        WebAddress url;
        try
        {
            url = new WebAddress(Js.As<string>(value));
        }
        catch
        {
            return null;
        }

        bool here = s_here.Has(url.Hostname);
        if (url.Protocol != "https:" && !(url.Protocol == "http:" && here))
        {
            return null;
        }

        if (url.Username != "" || url.Password != "" || url.Search != "" || url.Hash != "")
        {
            return null;
        }

        return url.Origin + NetPage.Replace(url.Pathname, s_lastSlashes, "");
    }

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

    /// <summary>The three things taken from a session as it is stored, or null when one of them is not what it should be.</summary>
    private static Session? Sound(object? stored, bool own = false)
    {
        if (!NetPage.IsRecord(stored))
        {
            return null;
        }

        KeptSession session = Js.As<KeptSession>(stored);
        if (!Js.IsString(session.UserId))
        {
            return null;
        }

        string userId = Js.As<string>(session.UserId);
        if (userId.Length > 255 || !NetPage.Fits(s_userId, userId))
        {
            return null;
        }

        if (!Js.IsString(session.AccessToken))
        {
            return null;
        }

        string accessToken = Js.As<string>(session.AccessToken);
        if (!NetPage.Fits(s_token, accessToken))
        {
            return null;
        }

        string? server = Homeserver(session.HomeserverUrl);
        return server == null ? null : new Session(userId, accessToken, server, own);
    }

    /// <summary>The session signed in to from the village's own page, or null. `Own` tells it from the chat's.</summary>
    public static Session? OwnSession(SiteStorage? storage = null)
    {
        SiteStorage kept = storage ?? NetPage.Storage();
        try
        {
            return Sound(Js.Parse<object?>(Js.As<string>(kept.Get(OwnKey))), true);
        }
        catch
        {
            return null;
        }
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

    /// <summary>Keeps what `SignIn` gave. Whether the browser did.</summary>
    public static bool KeepSession(Session session, SiteStorage? storage = null)
    {
        SiteStorage kept = storage ?? NetPage.Storage();
        try
        {
            kept.Set(OwnKey, Js.Json(new KeptSession { UserId = session.UserId, AccessToken = session.AccessToken, HomeserverUrl = session.Homeserver }));
            return OwnSession(kept) != null;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Forgets the village's own session. The chat's is the chat's.</summary>
    public static void ForgetSession(SiteStorage? storage = null)
    {
        SiteStorage kept = storage ?? NetPage.Storage();
        try
        {
            kept.Drop(OwnKey);
        }
        catch
        {
            // Nothing is kept, then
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
    /// The name drawn under a token: the display name, or the first part of the
    /// user id when there is none. A display name is whatever its owner typed,
    /// of any length, so it is cleaned and cut here.
    /// </summary>
    public static string ShownName(object? displayName, string userId)
    {
        string name = Clean(displayName);
        if (name == "")
        {
            name = Clean(Js.Split(NetPage.From(Js.TextOf(userId), 1), ":")[0]);
        }

        return CutTo(name == "" ? "?" : name, NameLength);
    }

    /// <summary>One line of what someone wrote, cleaned as a name is and cut to `length` characters.</summary>
    public static string OneLine(object? value, double length)
    {
        return CutTo(Clean(value), length);
    }

    private static string Clean(object? value)
    {
        string text = Js.IsString(value) ? Js.As<string>(value) : "";
        text = NetPage.Replace(text, s_spaces, " ");
        text = NetPage.Replace(text, s_unseen, "");
        return NetPage.Trim(NetPage.Replace(text, s_twoSpaces, " "));
    }

    private static string CutTo(string text, double length)
    {
        Rows<string> letters = Js.Letters(text);
        return letters.Count <= length ? text : NetPage.TrimEnd(letters.Slice(0, Js.Int(length - 1)).Join("")) + "…";
    }

    /// <summary>
    /// The account somebody typed the name of, `ada` or `@ada:gocosmos.org`, as
    /// the homeserver takes it. Null for what is no name, or one of another server.
    /// </summary>
    public static string? AccountNamed(object? typed)
    {
        Found? found = NetPage.Find(s_named, NetPage.Lower(NetPage.Trim(Js.TextOf(typed))));
        return found != null && (found.Group(2) ?? Server) == Server ? found.Group(1) : null;
    }
}
