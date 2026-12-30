using System.Threading.Tasks;
using Transpose;

namespace Village;

/// <summary>What the page shows, and what a test can read: `view` of host.js, a plain object with its keys. Never the token.</summary>
[ObjectLiteral]
public sealed class HostView
{
    [Name("mapId")] public string MapId = "";
    // Both null while the scene has no player
    [Name("x")] public double X;
    [Name("y")] public double Y;
    [Name("facing")] public double Facing;
    /// <summary>In percents, or null until the engine said it.</summary>
    [Name("zoom")] public double? Zoom;
    [Name("building")] public string? Building;
    [Name("plot")] public string? Plot;
    [Name("account")] public HostAccount? Account;
    /// <summary>The last things the engine told, by the name of each.</summary>
    [Name("calls")] public Rows<string> Calls = new Rows<string>();
    /// <summary>The state of the connection to the live server (LiveHandlers.State), or null for a guest.</summary>
    [Name("live")] public string? Live;
    /// <summary>How many others are on the map.</summary>
    [Name("people")] public double People;
    [Name("room")] public object? Room;
    [Name("manager")] public bool Manager;
    [Name("speech")] public HostSpeech Speech = null;
    [Name("build")] public HostBuild Build = null;
    [Name("object")] public object? Object;
    [Name("parcels")] public object? Parcels;
    [Name("houses")] public double Houses;
    [Name("painted")] public double Painted;
    [Name("music")] public object? Music;
    [Name("film")] public object? Film;
    [Name("bag")] public object? Bag;
    [Name("body")] public object? Body;
    [Name("arcade")] public object? Arcade;
    [Name("minimap")] public object? Minimap;
    /// <summary>{ on, awake }, or null where the page is not steered with a finger.</summary>
    [Name("stay")] public object? Stay;

    [Template("({ mapId: null, x: null, y: null, facing: 0, zoom: null, building: null, plot: null, account: null, calls: [], live: null, people: 0, room: null, manager: false, speech: { offered: false, on: false, ready: false, saying: false }, build: { offered: false, open: false, tool: null, item: null }, object: null, parcels: null, houses: 0, painted: 0, music: null, film: null, bag: null, body: null, arcade: null, minimap: null })")]
    public static extern HostView Make();
    [Template("({ id: {id}, name: {name}, state: {state}, lines: {lines} })")] public static extern object RoomOf(string id, string name, string state, double lines);
    [Template("({ mine: {mine}, taken: {taken} })")] public static extern object ParcelsOf(string? mine, double taken);
    [Template("({ on: {on}, awake: {awake} })")] public static extern object StayOf(bool on, bool awake);
}

/// <summary>Who the player is, as a test reads it.</summary>
[ObjectLiteral]
public sealed class HostAccount
{
    [Name("state")] public string State = "";
    [Name("userId")] public string? UserId;
    [Name("name")] public string? Name;
    /// <summary>Whether their picture came.</summary>
    [Name("avatar")] public bool Avatar;

    [Template("({ state: {state}, userId: {userId}, name: {name}, avatar: false })")] public static extern HostAccount Of(string state, string? userId, string? name);
}

[ObjectLiteral]
public sealed class HostSpeech
{
    [Name("offered")] public bool Offered;
    [Name("on")] public bool On;
    [Name("ready")] public bool Ready;
    [Name("saying")] public bool Saying;
}

[ObjectLiteral]
public sealed class HostBuild
{
    [Name("offered")] public bool Offered;
    [Name("open")] public bool Open;
    [Name("tool")] public string? Tool;
    [Name("item")] public string? Item;
}

/// <summary>`globalThis.cosmosVillage`: what a test and the bench read. What was a module of the JavaScript is the static class of the C#.</summary>
[ObjectLiteral]
public sealed class HostGlobal
{
    [Name("engine")] public object? Engine;
    [Name("minimap")] public object? Minimap;
    [Name("live")] public object? Live;
    [Name("speech")] public object? Speech;

    [Template("(globalThis.cosmosVillage = { engine: null, scene: {scene}, view: {view}, ghosts: Village.Ghosts, music: {music}, film: {film}, stay: {stay}, items: Village.Items, acts: Village.Acts, animals: Village.Animals })")]
    public static extern HostGlobal Make(Scene scene, HostView view, MusicPanel music, Film film, Stay? stay);
}

/// <summary>The room of the map one stands on.</summary>
internal sealed class HostRoom
{
    public readonly string Id;
    public string Name;
    /// <summary>As RoomWatchOptions.State says it.</summary>
    public string State = "loading";
    public RoomWatch Watch = null;
    public HostRoom(string id, string name) { Id = id; Name = name; }
}

/// <summary>What came of a line sent. `Why` not, and `Most`: the bytes a picture may be, when it was too large.</summary>
internal sealed class HostSent
{
    public readonly bool Ok;
    public readonly string? Why;
    public readonly double? Most;
    public HostSent(bool ok, string? why, double? most = null) { Ok = ok; Why = why; Most = most; }
}

/// <summary>What a guest is told of the village as members changed it (live?furniture): a plain object, of which nothing is sure.</summary>
[ObjectLiteral]
internal sealed class HostChanged
{
    [Name("maps")] public object? Maps;
    /// <summary>The parcels somebody has.</summary>
    [Name("taken")] public Rows<string>? Taken;
    [Name("houses")] public object? Houses;
    [Name("paint")] public object? Paint;
    [Name("lying")] public object? Lying;
    [Name("soil")] public object? Soil;
    [Name("animals")] public object? Animals;
}

/// <summary>Somebody does something with a thing, as the live server says it.</summary>
[ObjectLiteral]
internal sealed class HostDeed
{
    [Name("id")] public string Id = "";
    [Name("do")] public string Do = "";
    [Name("key")] public string? Key;
    [Name("piece")] public string? Piece;
    [Name("to")] public Rows<Rows<double>>? To;
    [Name("got")] public object? Got;

    [Template("({ id: {id}, do: \"throw\", key: {key}, to: [{to}] })")] public static extern HostDeed Throw(string id, string? key, Rows<double>? to);
    [Template("({ id: {id}, do: \"read\", key: \"book\" })")] public static extern HostDeed Read(string id);
}

/// <summary>Who did what was said of a thing: { map, by } of a change of what lies about, or of a flight.</summary>
[ObjectLiteral]
internal sealed class HostDone
{
    [Name("map")] public string? Map;
    [Name("by")] public string? By;
}

/// <summary>Somebody got better at something.</summary>
[ObjectLiteral]
internal sealed class HostLevel
{
    [Name("id")] public string Id = "";
    [Name("skill")] public string Skill = "";
    [Name("level")] public double Level;
}

/// <summary>`items` of the welcome.</summary>
[ObjectLiteral]
internal sealed class HostThings
{
    [Name("lying")] public object? Lying;
    [Name("soil")] public object? Soil;
    [Name("buried")] public Rows<Rows<object>>? Buried;
    [Name("on")] public object? On;
}
