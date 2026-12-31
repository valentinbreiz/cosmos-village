namespace Village;

/// <summary>
/// Who the player is (account.js): the account signed in to from the village, on
/// a console or on a phone, or the one the chat is signed in to in this browser
/// (Account.Page.cs, of the page alone).
///
/// Of a session three things are kept: who (a Matrix user id), where (their
/// homeserver) and the access token. A page has them in localStorage, a console
/// in a file. The password goes to the homeserver, once, and is kept nowhere.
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
/// What a browser and a console each do their own way is in AccountRules.
/// </summary>
public static partial class Account
{
    /// <summary>Where the village keeps the account signed in to from its own page.</summary>
    public const string OwnKey = "village.account";
    /// <summary>The server whose accounts walk here, as their names end.</summary>
    public const string Server = "gocosmos.org";
    /// <summary>The longest name drawn under a token, in characters.</summary>
    public const int NameLength = 32;
    /// <summary>The kinds of picture drawn here, and sent from here.</summary>
    public static readonly Rows<string> PictureTypes = Rows.Of("image/png", "image/jpeg", "image/webp", "image/gif");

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

        return url.Origin + AccountRules.WithoutLastSlashes(url.Pathname);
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
        if (userId.Length > 255 || !AccountRules.IsUserId(userId))
        {
            return null;
        }

        if (!Js.IsString(session.AccessToken))
        {
            return null;
        }

        string accessToken = Js.As<string>(session.AccessToken);
        if (!AccountRules.IsToken(accessToken))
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
    /// The name drawn under a token: the display name, or the first part of the
    /// user id when there is none. A display name is whatever its owner typed,
    /// of any length, so it is cleaned and cut here.
    /// </summary>
    public static string ShownName(object? displayName, string userId)
    {
        string name = Clean(displayName);
        if (name == "")
        {
            name = Clean(Js.Split(Js.From(Js.TextOf(userId), 1), ":")[0]);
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
        return Js.Trim(AccountRules.Plain(text));
    }

    private static string CutTo(string text, double length)
    {
        Rows<string> letters = Js.Letters(text);
        return letters.Count <= length ? text : Js.TrimEnd(letters.Slice(0, Js.Int(length - 1)).Join("")) + "…";
    }

    /// <summary>
    /// The account somebody typed the name of, `ada` or `@ada:gocosmos.org`, as
    /// the homeserver takes it. Null for what is no name, or one of another server.
    /// </summary>
    public static string? AccountNamed(object? typed)
    {
        Rows<string?>? named = AccountRules.Named(Js.Lower(Js.Trim(Js.TextOf(typed))));
        return named != null && (named[1] ?? Server) == Server ? named[0] : null;
    }
}
