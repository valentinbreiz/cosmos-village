using System;
using System.Threading.Tasks;
using Transpose.Core;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>What is asked of the homeserver. Each request with the member's token goes through `Ask`.</summary>
public static partial class Account
{
    /// <summary>Who am I and my profile, together.</summary>
    private const double AnswerMs = 10000;
    private const double PictureMs = 15000;
    /// <summary>A thumbnail of 96 pixels is a few thousand.</summary>
    private const double PictureBytes = 1 << 20;
    /// <summary>A size every Synapse has ready, cropped square.</summary>
    private const double PictureSize = 96;
    /// <summary>A picture as it was sent.</summary>
    private const double OriginalMs = 60000;
    private const double OriginalBytes = 32 << 20;
    /// <summary>One that moves in the log is fetched whole: what Discord takes from anyone.</summary>
    private const double MovingBytes = 10 << 20;
    /// <summary>20 MB at half a megabit a second.</summary>
    private const double UploadMs = 300000;
    private const double SignInMs = 30000;
    /// <summary>What the account's list of sessions calls it.</summary>
    private const string Device = "Cosmos village";

    /// <summary>The kind a GIF chosen in Discord comes as (Rooms.cs, `Film`).</summary>
    private static readonly Rows<string> s_filmTypes = Rows.Of("video/mp4");
    /// <summary>What the village's own server may be shown: the letters of a token, and not too many.</summary>
    private static readonly es5.RegExp s_openId = new es5.RegExp(@"^[A-Za-z0-9._~+/=-]{1,512}$");

    /// <summary>
    /// Where a homeserver hands out a small picture of something it stores
    /// (`mxc://server/id`), or null for anything else. A profile's picture is
    /// an address its owner chose: only that form is ever asked for, and only
    /// of the homeserver.
    /// </summary>
    public static string? Thumbnail(string server, object? mxc, double width = PictureSize, double height = PictureSize, string method = "crop")
    {
        Found? parts = Js.IsString(mxc) ? NetPage.Find(s_mxc, Js.As<string>(mxc)) : null;
        if (parts == null)
        {
            return null;
        }

        return server + "/_matrix/client/v1/media/thumbnail/" + parts.Group(1) + "/" + parts.Group(2)
            + "?width=" + Js.Text(width) + "&height=" + Js.Text(height) + "&method=" + method;
    }

    /// <summary>Where it hands out the thing itself, or null: `Thumbnail`'s rule.</summary>
    public static string? Original(string server, object? mxc)
    {
        Found? parts = Js.IsString(mxc) ? NetPage.Find(s_mxc, Js.As<string>(mxc)) : null;
        return parts == null ? null : server + "/_matrix/client/v1/media/download/" + parts.Group(1) + "/" + parts.Group(2);
    }

    /// <summary>One request to the session's homeserver, with its token. The only place the token is used. `options` is this request's own.</summary>
    private static Task<HttpAnswer> Ask(Session session, string address, HttpOptions options)
    {
        options.Headers = NetPage.Bearer(options.Headers, session.AccessToken);
        options.Credentials = "omit";
        options.ReferrerPolicy = "no-referrer";
        // A homeserver answers these itself. An answer that sends elsewhere
        // is not followed, with or without the token
        options.Redirect = "error";
        return NetPage.Fetch(address, options);
    }

    /// <summary>
    /// A picture of the homeserver's, as an address of this page for an image to
    /// load, or null: for no address, an answer that is not one of the kinds
    /// `types` has, or one of more than `most` bytes. Never fails.
    /// </summary>
    private static async Task<string?> Load(Session session, string? address, double timeout, double most, Rows<string> types)
    {
        if (address == null)
        {
            return null;
        }

        try
        {
            HttpAnswer response = await Ask(session, address, new HttpOptions { Signal = NetPage.Timeout(timeout) });
            if (!response.Ok || Js.Number(response.Header("Content-Length")) > most)
            {
                return null;
            }

            PastedFile blob = await response.Blob();
            string type = NetPage.Lower(NetPage.Trim(Js.Split(blob.Type, ";")[0]));
            if (!types.Has(type) || blob.Size == 0 || blob.Size > most)
            {
                return null;
            }

            return NetPage.AddressOf(blob);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>The address of a member's picture, for an image to load, or null. Never fails.</summary>
    private static Task<string?> Picture(Session session, object? mxc, double timeout)
    {
        return Load(session, Thumbnail(session.Homeserver, mxc), timeout, PictureBytes, PictureTypes);
    }

    /// <summary>
    /// A picture sent in a room, small (a size every Synapse has ready, whole)
    /// or as it was sent: the address of a copy this page holds, or null. The
    /// small one of a GIF is still: `moving` asks for the GIF itself, to show
    /// small, and gives null for a heavy one. `film` is for one that is a video.
    /// Whoever asked lets it go with URL.revokeObjectURL. Never fails.
    /// </summary>
    public static Task<string?> SentPicture(Session session, string? mxc, bool whole = false, bool moving = false, bool film = false)
    {
        return whole || moving
            ? Load(session, Original(session.Homeserver, mxc), OriginalMs, whole ? OriginalBytes : MovingBytes, film ? s_filmTypes : PictureTypes)
            : Load(session, Thumbnail(session.Homeserver, mxc, 320, 240, "scale"), PictureMs, PictureBytes, PictureTypes);
    }

    /// <summary>
    /// Who the homeserver says a session is: "guest" for no session, "refused"
    /// for one it does not accept, "unreachable" when it does not answer about
    /// it, "member" with their id, their name and the promise of their picture.
    /// Never fails.
    /// </summary>
    public static async Task<Identity> Identify(Session? session, double answer = AnswerMs, double pictureWait = PictureMs)
    {
        if (session == null)
        {
            return new Identity("guest");
        }

        object signal = NetPage.Timeout(answer);
        string client = session.Homeserver + "/_matrix/client/v3";
        object? who;
        try
        {
            HttpAnswer response = await Ask(session, client + "/account/whoami", new HttpOptions { Signal = signal, Cache = "no-store" });
            if (response.Status == 401 || response.Status == 403)
            {
                return new Identity("refused");
            }

            if (!response.Ok)
            {
                return new Identity("unreachable");
            }

            who = await response.Json();
        }
        catch
        {
            return new Identity("unreachable");
        }

        // The storage names one account and the token belongs to another
        if (!NetPage.IsRecord(who) || !NetPage.Same(Js.As<MatrixBody>(who).UserId, session.UserId))
        {
            return new Identity("refused");
        }

        MatrixBody profile = NetPage.Nothing<MatrixBody>();
        try
        {
            HttpAnswer response = await Ask(session, client + "/profile/" + NetPage.Encoded(session.UserId), new HttpOptions { Signal = signal, Cache = "no-store" });
            object? body = response.Ok ? await response.Json() : null;
            if (NetPage.IsRecord(body))
            {
                profile = Js.As<MatrixBody>(body);
            }
        }
        catch
        {
            // A member whose profile did not come is a member all the same
        }

        return new Identity("member", session.UserId, ShownName(profile.DisplayName, session.UserId), Picture(session, profile.AvatarUrl, pictureWait));
    }

    /// <summary>
    /// A request to the client API of the session's homeserver, with the
    /// member's token. `path` is what follows /_matrix/client/, `body` a plain
    /// object to send, if any. Never fails.
    /// </summary>
    public static async Task<MatrixAnswer> Call(Session session, string path, string method = "GET", object? body = null, double wait = AnswerMs)
    {
        try
        {
            HttpOptions options = new HttpOptions { Method = method, Cache = "no-store", Signal = NetPage.Timeout(wait) };
            if (body != null)
            {
                options.Body = Js.Json(body);
                options.Headers = NetPage.JsonHeaders();
            }

            HttpAnswer response = await Ask(session, session.Homeserver + "/_matrix/client/" + path, options);
            object? answer = null;
            try
            {
                answer = await response.Json();
            }
            catch
            {
                // An answer that is not JSON has its status all the same
            }

            return new MatrixAnswer(response.Status, NetPage.IsRecord(answer) ? Js.As<MatrixBody>(answer) : null);
        }
        catch
        {
            return new MatrixAnswer(0, null);
        }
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
        object? most = config.Status == 200 ? NetPage.Of(config.Body, "m.upload.size") : null;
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
            return Js.IsString(mxc) && NetPage.Fits(s_mxc, Js.As<string>(mxc)) ? new Uploaded(Js.As<string>(mxc)) : new Uploaded(null, "refused");
        }
        catch
        {
            return new Uploaded(null, signal != null && signal.aborted ? "stopped" : "unreachable");
        }
    }

    /// <summary>
    /// Signs in to a homeserver: `Session`, for `KeepSession`, or `Why`: wrong,
    /// slow (with `Seconds`, how long it asks to wait), unreachable or refused.
    /// Never fails.
    /// </summary>
    public static async Task<SignedIn> SignIn(string server, string user, string password, double wait = SignInMs)
    {
        int status = 0;
        MatrixBody? body = null;
        try
        {
            HttpAnswer response = await NetPage.Fetch(server + "/_matrix/client/v3/login", new HttpOptions
            {
                Method = "POST",
                Headers = NetPage.JsonHeaders(),
                Body = Js.Json(new SignInQuestion
                {
                    Type = "m.login.password",
                    Identifier = new SignInName { Type = "m.id.user", User = user },
                    Password = password,
                    Device = Device,
                }),
                Cache = "no-store",
                Credentials = "omit",
                ReferrerPolicy = "no-referrer",
                Redirect = "error",     // a password follows nobody elsewhere
                Signal = NetPage.Timeout(wait),
            });
            status = response.Status;
            body = Js.As<MatrixBody?>(await response.Json());
        }
        catch
        {
            // No answer, or one that is not JSON: a proxy's, while the homeserver is away
        }

        if (status == 200)
        {
            Session? session = Sound(new KeptSession { UserId = body?.UserId, AccessToken = body?.AccessToken, HomeserverUrl = server });
            return session != null ? new SignedIn(session) : new SignedIn(null, "refused");
        }

        if (status == 403)
        {
            return new SignedIn(null, "wrong");
        }

        if (status == 429)
        {
            double ms = Js.Number(body?.RetryAfterMs);
            return new SignedIn(null, "slow", Math.Max(1, Math.Ceiling((Js.Truthy(ms) ? ms : 60000) / 1000)));
        }

        return new SignedIn(null, status == 0 || status >= 500 ? "unreachable" : "refused");
    }

    /// <summary>
    /// Ends a session at the homeserver, which forgets its token. Whether it is
    /// over: true as well for one the homeserver no longer knew.
    /// </summary>
    public static async Task<bool> SignOut(Session session)
    {
        MatrixAnswer answer = await Call(session, "v3/logout", "POST", NetPage.Nothing<object>());
        return answer.Status == 200 || answer.Status == 401;
    }

    /// <summary>
    /// A token that proves the member's name to the village's own server, or
    /// null. Matrix calls it an OpenID token: whoever holds it can ask the
    /// homeserver whose it is, and nothing else. It opens no room and reads no
    /// message, and the homeserver forgets it within the hour.
    /// </summary>
    public static async Task<string?> OpenId(Session session)
    {
        MatrixAnswer answer = await Call(session, "v3/user/" + NetPage.Encoded(session.UserId) + "/openid/request_token", "POST", NetPage.Nothing<object>());
        object? token = answer.Status == 200 ? answer.Body?.AccessToken : null;
        return Js.IsString(token) && NetPage.Fits(s_openId, Js.As<string>(token)) ? Js.As<string>(token) : null;
    }

    /// <summary>
    /// The name and the picture of another member, as the homeserver gives them,
    /// the picture as in `Identify`. Never fails: a member whose profile did not
    /// come has the first part of their id for name.
    /// </summary>
    public static async Task<MemberProfile> Profile(Session session, string userId, double pictureWait = PictureMs)
    {
        MatrixAnswer answer = await Call(session, "v3/profile/" + NetPage.Encoded(userId));
        return new MemberProfile(ShownName(answer.Body?.DisplayName, userId), Picture(session, answer.Body?.AvatarUrl, pictureWait));
    }
}
