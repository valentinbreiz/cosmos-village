using System;
using System.Threading.Tasks;
using Transpose;

namespace Village;

/// <summary>Where the player stands: a map, a place on it, and the way they look.</summary>
[ObjectLiteral]
public sealed class LivePlace
{
    [Name("map")] public string? Map;
    [Name("x")] public double X;
    [Name("y")] public double Y;
    [Name("f")] public double F;

    public static LivePlace Of(string? map, double x, double y, double f) => new LivePlace { Map = map, X = x, Y = y, F = f };
}

/// <summary>A step made while the server was being told where.</summary>
[ObjectLiteral]
internal sealed class LiveStep
{
    [Name("x")] public double X;
    [Name("y")] public double Y;
    [Name("f")] public double F;
}

/// <summary>Somebody else on the map, as the engine and the panels draw them. A plain object: an engine's Presence is a part of it.</summary>
[ObjectLiteral]
public sealed class LivePerson
{
    [Name("userId")] public string UserId = "";
    [Name("name")] public string Name = "";
    [Name("avatarUrl")] public string AvatarUrl = "";
    [Name("x")] public double X;
    [Name("y")] public double Y;
    [Name("facing")] public double Facing;
    [Name("buildingId")] public string? BuildingId;
    /// <summary>[piece, place] for one who sits: the id of a piece, and which of its places.</summary>
    [Name("seat")] public Rows<object>? Seat;
    [Name("worn")] public Outfit? Worn;
    /// <summary>Until when they are small, on the clock of performance.now(), or 0.</summary>
    [Name("small")] public double Small;
    /// <summary>They have no heart left.</summary>
    [Name("ghost")] public bool Ghost;
}

/// <summary>Somebody in a building, while the player is outdoors. `Map`: the inside they are on.</summary>
[ObjectLiteral]
public sealed class LiveIndoors
{
    [Name("userId")] public string UserId = "";
    [Name("name")] public string Name = "";
    [Name("avatarUrl")] public string AvatarUrl = "";
    [Name("map")] public string Map = "";
}

/// <summary>
/// The welcome: what the server says of the village once it knows the member. A
/// plain object, and so is each of its parts, as the server sent it: null where
/// there is none of that.
/// </summary>
[ObjectLiteral]
public sealed class LiveInfo
{
    /// <summary>The member's id.</summary>
    [Name("you")] public string? You;
    /// <summary>The id of a map -> its LiveRoom: read with Js.Field.</summary>
    [Name("rooms")] public object Rooms = null;
    /// <summary>Whether lines are said aloud.</summary>
    [Name("speech")] public bool Speech;
    /// <summary>What was changed of it so far. Null where nobody may furnish.</summary>
    [Name("furniture")] public object? Furniture;
    /// <summary>Whose each parcel is that somebody has. Null where there are none to claim.</summary>
    [Name("parcels")] public object? Parcels;
    /// <summary>The houses that stand, by their parcel: [look, x, y]. Null where one builds none.</summary>
    [Name("houses")] public object? Houses;
    /// <summary>What was painted so far, by map. Null where nobody may paint.</summary>
    [Name("paint")] public object? Paint;
    /// <summary>What plays in the club, and since when. Null where there is none.</summary>
    [Name("music")] public object? Music;
    /// <summary>The same of the cinema.</summary>
    [Name("film")] public object? Film;
    /// <summary>What lies about, what the member carries and has on. Null where nobody carries anything.</summary>
    [Name("items")] public object? Items;
    /// <summary>What the member has in their stomach, their hearts and what they are good at. Null where nobody is hungry.</summary>
    [Name("body")] public object? Body;
    /// <summary>What the animals do that the time does not say. Null where there are none.</summary>
    [Name("animals")] public object? Animals;
}

/// <summary>The room of a map, as the server lists them.</summary>
[ObjectLiteral]
public sealed class LiveRoom
{
    [Name("room")] public string Room = "";
    [Name("name")] public string? Name;
}

/// <summary>A room one may link, for a manager. `Under`: the space it is in.</summary>
[ObjectLiteral]
public sealed class LiveChoice
{
    [Name("room")] public string Room = "";
    [Name("name")] public string Name = "";
    [Name("under")] public string? Under;
}

/// <summary>What the server answers to a question: `Error` when it did nothing, "unreachable" when it did not answer. The rest is as each question has it.</summary>
[ObjectLiteral]
public sealed class LiveAnswer
{
    [Name("error")] public string? Error;
    /// <summary>Of `Choices`. To be looked at before it is used: Js.IsArray.</summary>
    [Name("rooms")] public Rows<LiveChoice>? Rooms;
    /// <summary>Of `Item` and `Animal`: a plain { thing: how many }.</summary>
    [Name("got")] public object? Got;
    /// <summary>Of `Animal`.</summary>
    [Name("mine")] public object? Mine;
    /// <summary>Of `Build`, with the error "pieces": how many the house takes the place of, and how many walls.</summary>
    [Name("count")] public double? Count;
    [Name("walls")] public double? Walls;
    /// <summary>Of `Video`: the picture is a JPEG in base64, and may be missing.</summary>
    [Name("title")] public object? Title;
    [Name("picture")] public object? Picture;

    /// <summary>What there is nobody to answer.</summary>
    public static Task<LiveAnswer> None() => Task.FromResult(new LiveAnswer { Error = "unreachable" });
}

/// <summary>What becomes of the connection to the live server, as LiveHandlers.State says it.</summary>
public static class LiveStates
{
    public const string Connecting = "connecting", Live = "live", Offline = "offline";
    /// <summary>The village is open somewhere else; the server does not know the member.</summary>
    public const string Elsewhere = "elsewhere", Refused = "refused";
}

/// <summary>What the page is told by a Live, each optional. What the server says of the world is handed on as it came, a plain object.</summary>
public sealed class LiveHandlers
{
    /// <summary>The server knows the member.</summary>
    public Action<LiveInfo>? Welcome;
    /// <summary>Who else is on the map, and from outdoors who is in the buildings, at each change.</summary>
    public Action<Rows<LivePerson>, Rows<LiveIndoors>>? People;
    /// <summary>The server has the member on that map.</summary>
    public Action<string>? Here;
    /// <summary>That member of the map just wrote in its room.</summary>
    public Action<string>? Said;
    /// <summary>A manager linked a room to a map: the whole list again, as LiveInfo.Rooms.</summary>
    public Action<object>? Rooms;
    /// <summary>This member may link rooms.</summary>
    public Action? Manager;
    /// <summary>Somebody furnished: { map, put, gone }.</summary>
    public Action<object>? Furniture;
    /// <summary>Somebody claimed a parcel or gave one back: the whole list again.</summary>
    public Action<object>? Parcels;
    /// <summary>Somebody built a house or took one down: the whole list again.</summary>
    public Action<object>? Houses;
    /// <summary>Somebody painted the ground or built walls: { map, ground, walls }.</summary>
    public Action<object>? Painted;
    /// <summary>The player is on no seat any more: it was taken away.</summary>
    public Action? Stand;
    /// <summary>(userId, piece): someone on the map does something with that piece of furniture.</summary>
    public Action<string, string>? Used;
    /// <summary>(map, piece, text, who): what that piece answers, to everyone there, and in whose voice: null when it is only read.</summary>
    public Action<string, string, string, string?>? Says;
    /// <summary>What plays in the club changed: { map, now, next }.</summary>
    public Action<object>? Music;
    /// <summary>What plays in the cinema did: the same, and asked: [how many who sit there ask for the next one, how many it takes], or none.</summary>
    public Action<object>? Film;
    /// <summary>Something was picked up or laid down: { map, put, gone, by }.</summary>
    public Action<object>? Lying;
    /// <summary>Something was planted or watered, or grew, or a hole was dug: { map, put, gone }.</summary>
    public Action<object>? Soil;
    /// <summary>What the player's hat shows them: [[map, x, y]].</summary>
    public Action<object?>? Buried;
    /// <summary>Somebody threw something: { map, id, key, from, to, ms, by }.</summary>
    public Action<object>? Thrown;
    /// <summary>Somebody on the map, the player too, does something: { id, do, key, piece, to, got }.</summary>
    public Action<object>? Did;
    /// <summary>(userId, got): and what came of what took them a while, { thing: how many }, or null when they left it.</summary>
    public Action<string, object?>? Done;
    /// <summary>(userId, text): and reads that aloud, the player too.</summary>
    public Action<string, string>? Tells;
    /// <summary>What the animals of a map do instead of what the time says: { map, now, acts, fed }.</summary>
    public Action<object>? Animals;
    /// <summary>Somebody on the map did something with one, the player too: { id, animal, do, key, got, says }.</summary>
    public Action<object>? Tended;
    /// <summary>What the player carries now, and has on: { bag, on }.</summary>
    public Action<object>? Bag;
    /// <summary>How they are now: { food, hearts, done: { skill: how often } }.</summary>
    public Action<object>? Body;
    /// <summary>Somebody on the map, the player too, got better at something: { id, skill, level }.</summary>
    public Action<object>? Level;
    /// <summary>"connecting", "live", "offline", "elsewhere" (another tab took over), "refused".</summary>
    public Action<string>? State;
}

/// <summary>What the page sends, as live.py takes it: only the keys that are set are there, in the order they are set.</summary>
[ObjectLiteral]
internal sealed class LiveSent
{
    /// <summary>Null in what only adds to another (Numbered): a "" would take the place of its own.</summary>
    [Name("t")] public string? T;
    /// <summary>The OpenID token, which proves a name and opens nothing. In the hello alone.</summary>
    [Name("token")] public string? Token;
    [Name("map")] public string? Map;
    [Name("room")] public string? Room;
    [Name("id")] public string? Id;
    [Name("at")] public double? At;
    [Name("x")] public double? X;
    [Name("y")] public double? Y;
    [Name("f")] public double? F;
    [Name("n")] public int? N;
    [Name("who")] public string? Who;
    [Name("text")] public string? Text;
    [Name("do")] public string? Do;
    [Name("k")] public object? K;
    [Name("seconds")] public double? Seconds;

    /// <summary>A step.</summary>
    public static object Move(double x, double y, double f) => new LiveSent { T = "move", X = x, Y = y, F = f };

    /// <summary>That kind of question, about whatever `more` has.</summary>
    public static object About(string kind, object? more) => Js.Both(new LiveSent { T = kind }, more);

    /// <summary>And its number, which its answer carries.</summary>
    public static object Numbered(object asked, int n) => Js.Both(asked, new LiveSent { N = n });
}

/// <summary>What the server says. Nothing in it is sure: each part is looked at before it is used.</summary>
[ObjectLiteral]
internal sealed class LiveHeard
{
    [Name("t")] public string? T;
    [Name("n")] public object? N;
    [Name("id")] public object? Id;
    // Of a member: where, the way they look, on which seat, what they wear, for how long they are small, a ghost
    [Name("x")] public object? X;
    [Name("y")] public object? Y;
    [Name("f")] public object? F;
    [Name("s")] public object? S;
    [Name("w")] public object? W;
    [Name("z")] public object? Z;
    [Name("g")] public object? G;
    [Name("you")] public string? You;
    [Name("map")] public object? Map;
    [Name("players")] public object? Players;
    [Name("indoors")] public object? Indoors;
    [Name("rooms")] public object? Rooms;
    [Name("speech")] public object? Speech;
    [Name("furniture")] public object? Furniture;
    [Name("parcels")] public object? Parcels;
    [Name("houses")] public object? Houses;
    [Name("paint")] public object? Paint;
    [Name("music")] public object? Music;
    [Name("film")] public object? Film;
    [Name("items")] public object? Items;
    [Name("body")] public object? Body;
    [Name("animals")] public object? Animals;
    [Name("piece")] public object? Piece;
    [Name("text")] public object? Text;
    [Name("who")] public object? Who;
    [Name("skill")] public object? Skill;
    [Name("level")] public object? Level;
    [Name("animal")] public object? Animal;
    [Name("at")] public object? At;
    [Name("do")] public object? Do;
    [Name("got")] public object? Got;
    [Name("for")] public object? For;
    [Name("is")] public object? Is;
    [Name("on")] public object? On;
    [Name("why")] public object? Why;
}

/// <summary>What a WebSocket or the window tells.</summary>
[ObjectLiteral]
internal sealed class LiveEvent
{
    [Name("data")] public object? Data;
    [Name("persisted")] public object? Persisted;
}
