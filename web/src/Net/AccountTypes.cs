using System.Threading.Tasks;
using Transpose;

namespace Village;

/// <summary>Who one walks as: a member, their homeserver, and the token that is their whole account. Never on the page, in an address or in a log.</summary>
public sealed class Session
{
    public readonly string UserId, AccessToken, Homeserver;
    /// <summary>Signed in to from the village's own page, not from the chat.</summary>
    public readonly bool Own;

    public Session(string userId, string accessToken, string homeserver, bool own = false)
    {
        UserId = userId;
        AccessToken = accessToken;
        Homeserver = homeserver;
        Own = own;
    }
}

/// <summary>Who the homeserver says a session is (`Account.Identify`).</summary>
public sealed class Identity
{
    /// <summary>"guest", "refused", "unreachable" or "member". What follows is for a member alone.</summary>
    public readonly string State;
    public readonly string? UserId, Name;
    /// <summary>The address of their picture, or null: the name does not wait for it.</summary>
    public readonly Task<string?>? Avatar;

    public Identity(string state, string? userId = null, string? name = null, Task<string?>? avatar = null)
    {
        State = state;
        UserId = userId;
        Name = name;
        Avatar = avatar;
    }
}

/// <summary>The name and the picture of another member (`Account.Profile`).</summary>
public sealed class MemberProfile
{
    public readonly string Name;
    public readonly Task<string?> Avatar;

    public MemberProfile(string name, Task<string?> avatar)
    {
        Name = name;
        Avatar = avatar;
    }
}

/// <summary>What the homeserver answered: 0 when nothing did, and no body when it is not a JSON object.</summary>
public sealed class MatrixAnswer
{
    public readonly int Status;
    public readonly MatrixBody? Body;

    public MatrixAnswer(int status, MatrixBody? body)
    {
        Status = status;
        Body = body;
    }
}

/// <summary>What the village reads of the homeserver's answers. Whatever is in them is to be looked at before it is used.</summary>
[ObjectLiteral]
public sealed class MatrixBody
{
    [Name("user_id")] public object? UserId;
    [Name("access_token")] public object? AccessToken;
    [Name("retry_after_ms")] public object? RetryAfterMs;
    [Name("displayname")] public object? DisplayName;
    [Name("avatar_url")] public object? AvatarUrl;
    [Name("content_uri")] public object? ContentUri;
    [Name("event_id")] public object? EventId;
    [Name("name")] public object? Name;
    [Name("start")] public object? Start;
    [Name("end")] public object? End;
    [Name("state")] public object? State;
    [Name("chunk")] public object? Chunk;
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

/// <summary>What came of signing in: `Session`, or `Why` not.</summary>
public sealed class SignedIn
{
    public readonly Session? Session;
    /// <summary>"wrong", "slow" (with `Seconds`, how long it asks to wait), "unreachable" or "refused".</summary>
    public readonly string? Why;
    public readonly double? Seconds;

    public SignedIn(Session? session, string? why = null, double? seconds = null)
    {
        Session = session;
        Why = why;
        Seconds = seconds;
    }
}

/// <summary>What a browser keeps for a site: localStorage.</summary>
[External, Name("Storage")]
public sealed class SiteStorage
{
    private extern SiteStorage();
    [Name("getItem")] public extern string? Get(string key);
    [Name("setItem")] public extern void Set(string key, string value);
    [Name("removeItem")] public extern void Drop(string key);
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

/// <summary>A session as both the chat and the village keep it.</summary>
[ObjectLiteral]
internal sealed class KeptSession
{
    [Name("userId")] public object? UserId;
    [Name("accessToken")] public object? AccessToken;
    [Name("homeserverUrl")] public object? HomeserverUrl;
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

/// <summary>What is sent to sign in.</summary>
[ObjectLiteral]
internal sealed class SignInQuestion
{
    [Name("type")] public string Type = "";
    [Name("identifier")] public SignInName? Identifier;
    [Name("password")] public string Password = "";
    [Name("initial_device_display_name")] public string Device = "";
}

[ObjectLiteral]
internal sealed class SignInName
{
    [Name("type")] public string Type = "";
    [Name("user")] public string User = "";
}
