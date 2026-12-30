using System;
using Transpose;

namespace Village;

/// <summary>The picture a message carries.</summary>
public sealed class SentImage
{
    /// <summary>Where the homeserver keeps it, `mxc://server/id`, as its sender wrote it.</summary>
    public readonly string Mxc;
    /// <summary>What its sender says of its size: both, or neither when one is no size.</summary>
    public readonly double? Width, Height;
    public readonly string Name;
    /// <summary>What they wrote with it: the body, unless that is its file's name, which is all an older client puts there.</summary>
    public readonly string Words;
    /// <summary>A GIF, or another kind its sender says is animated.</summary>
    public readonly bool Moves;
    /// <summary>A GIF chosen in Discord's own list: the bridge hands over the silent video Discord made of it, and says so.</summary>
    public readonly bool Film;

    public SentImage(string mxc, double? width, double? height, string name, string words, bool moves, bool film)
    {
        Mxc = mxc;
        Width = width;
        Height = height;
        Name = name;
        Words = words;
        Moves = moves;
        Film = film;
    }
}

/// <summary>A line of a room, to show.</summary>
public sealed class RoomLine
{
    public readonly string Id, Sender;
    /// <summary>The start of what was written, or what stands for a picture in words.</summary>
    public readonly string Text;
    /// <summary>When, by the homeserver's clock (ms since 1970), or 0.</summary>
    public readonly double At;
    public readonly bool Emote;
    /// <summary>The links of all that was written: Links.Pieces takes both. With a picture, those of its words.</summary>
    public readonly Rows<TextLink> Links;
    public readonly SentImage? Picture;
    /// <summary>What the sender goes by in the room, and whether it is the member: a RoomWatch says it.</summary>
    public string Name = "";
    public bool Mine;

    public RoomLine(string id, string sender, string text, double at, bool emote, Rows<TextLink> links, SentImage? picture)
    {
        Id = id;
        Sender = sender;
        Text = text;
        At = at;
        Emote = emote;
        Links = links;
        Picture = picture;
    }
}

/// <summary>What came of writing in a room.</summary>
public sealed class RoomSent
{
    public readonly bool Ok;
    /// <summary>The message, once it is there.</summary>
    public readonly string? Id;
    /// <summary>"empty", "forbidden", "slow", "unreachable", "refused", or the state of a room that is not open.</summary>
    public readonly string? Why;

    public RoomSent(bool ok, string? id, string? why)
    {
        Ok = ok;
        Id = id;
        Why = why;
    }
}

/// <summary>A picture the homeserver was handed (Account.Upload), to send.</summary>
public sealed class HandedPicture
{
    public readonly string Mxc, Type, Name;
    public readonly double Size;
    public readonly double? Width, Height;

    public HandedPicture(string mxc, string type, double size, double? width, double? height, string name)
    {
        Mxc = mxc;
        Type = type;
        Size = size;
        Width = width;
        Height = height;
        Name = name;
    }
}

/// <summary>What a RoomWatch is told and asks. Each is optional.</summary>
public sealed class RoomWatchOptions
{
    /// <summary>Lines to add, oldest first, and whether they are fresh: false for the history read at the start.</summary>
    public Action<Rows<RoomLine>, bool>? Lines;
    /// <summary>"loading", "open", "outside" (the member is not in the room), "closed" (the homeserver refuses it), "unreachable".</summary>
    public Action<string>? State;
    /// <summary>The room's name, when it has one.</summary>
    public Action<string>? Title;
    /// <summary>False while the page is not shown: the room is then left alone...</summary>
    public Func<bool>? Visible;
    /// <summary>...unless this says its lines are still listened to.</summary>
    public Func<bool>? Awake;
    /// <summary>[user id, name] each, to start with: the member's own, whose first line is shown before the room has said what they go by in it.</summary>
    public Rows<Rows<string>>? Known;
    /// <summary>How often the room is asked for news (ms), and on a page that is not shown.</summary>
    public double Every = 4000, Away = 12000;
}

/// <summary>An event of a room, as the homeserver gives it: nothing in it is sure.</summary>
[ObjectLiteral]
internal sealed class RoomEvent
{
    [Name("type")] public object? Type;
    [Name("event_id")] public object? EventId;
    [Name("sender")] public object? Sender;
    [Name("origin_server_ts")] public object? At;
    [Name("content")] public RoomContent? Content;
    [Name("state_key")] public object? StateKey;
}

/// <summary>What a message says. "m.relates_to" is read by its name: C# has no word for it.</summary>
[ObjectLiteral]
internal sealed class RoomContent
{
    [Name("msgtype")] public object? MsgType;
    [Name("body")] public object? Body;
    [Name("filename")] public object? FileName;
    [Name("url")] public object? Url;
    [Name("info")] public PictureInfo? Info;
    [Name("rel_type")] public object? RelType;
    [Name("displayname")] public object? DisplayName;
}

[ObjectLiteral]
internal sealed class PictureInfo
{
    [Name("mimetype")] public object? MimeType;
    [Name("size")] public object? Size;
    [Name("w")] public object? W;
    [Name("h")] public object? H;
    [Name("is_animated")] public object? IsAnimated;
}

/// <summary>What is asked of a room: messages alone.</summary>
[ObjectLiteral]
internal sealed class RoomFilter
{
    [Name("types")] public Rows<string>? Types;
    [Name("lazy_load_members")] public bool LazyLoadMembers;
}
