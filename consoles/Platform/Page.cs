using System;
using System.Threading.Tasks;
using Transpose.Core;

namespace Village;

// What the engine and the world ask of a page (src/Platform/Own/Engine.EnginePage.cs, World.WorldPage.cs,
// Places/PlacesPage.cs): here, of the Stage.

/// <summary>Where the canvas is on the screen.</summary>
public sealed class Bounds
{
    public double Left, Top, Width, Height;
    public double Bottom => Top + Height;
    public Bounds(double left, double top, double width, double height) { Left = left; Top = top; Width = width; Height = height; }
}

/// <summary>What a page has beside the canvas: a console has none.</summary>
internal sealed class HudPiece
{
    public bool IsConnected => false;
    public Bounds GetBounds() => Stage.Box;
}

internal sealed class Watcher
{
    public void Observe(Surface canvas) { }
    public void Disconnect() { }
}

internal sealed class Sight
{
    public bool IsIntersecting => true;
}

internal sealed class Reply
{
    private readonly byte[]? _read;
    public Reply(byte[]? read) { _read = read; }
    public bool Ok => _read != null;
    public Promise<TilesetFile> Json() => new Promise<TilesetFile>(Task.FromResult(Js.As<TilesetFile>(Village.Json.Read(_read))));
}

public sealed class KeyEvent
{
    public string Key = "", Code = "";
    public bool ShiftKey;
    public object? Target => null;
    public void PreventDefault() { }
}

public sealed class PointerEvent
{
    public string Type = "", PointerType = "touch";
    public double ClientX, ClientY, Button, PointerId;
    public bool ShiftKey;
    public void PreventDefault() { }
}

public sealed class WheelEvent
{
    public double DeltaY, DeltaMode;
    public void PreventDefault() { }
}

internal static class EnginePage
{
    public static Surface CanvasOf(string id) => Stage.Screen;
    public static object Window() => Stage.Window;
    public static bool IsHidden() => Stage.IsHidden;
    public static double PixelRatio() => Stage.Ratio;
    public static void Listen(object target, string type, object then) => Stage.Listen(target, type, then);
    public static void ListenAs(object target, string type, object then, bool passive) => Stage.Listen(target, type, then);
    public static void Unlisten(object target, string type, object then) => Stage.Unlisten(target, type, then);
    public static double NextFrame(Action<double> then) => Stage.NextFrame(then);
    public static void ForgetFrame(double id) => Stage.ForgetFrame(id);
    public static bool CanWatchSize() => false;
    public static Watcher WatchSize(Action then) => new Watcher();
    public static bool CanWatchSight() => false;
    public static Watcher WatchSight(Action<Rows<Sight>> then) => new Watcher();
    public static Bounds BoundsOf(Surface canvas) => Stage.Box;
    public static bool IsShown(Surface canvas) => true;
    public static void Toggle(Surface canvas, string name, bool on) { }
    public static void Focus(Surface canvas) { }
    public static void Capture(Surface canvas, double id) { }
    public static void Release(Surface canvas, double id) { }
    public static object? ParentOf(Surface canvas) => null;
    public static HudPiece? Find(object host, string selector) => null;
    public static Promise<Reply> FetchTileset(string key) => new Promise<Reply>(Asked("tilesets/" + key + ".json"));
    private static async Task<Reply> Asked(string name) => new Reply(await Stage.Files(name));
    public static string AddressOf(string address) => address;
    public static string Lower(string text) => text.ToLowerInvariant();
    public static double NumberOr(double x, double otherwise) => Js.Truthy(x) ? x : otherwise;
}

internal static class WorldPage
{
    public static Surface Offscreen(double width, double height) => new Surface(width, height);
    public static WorldQuery LessMovement() => new WorldQuery();
    public static T There<T>(T? item) where T : class => item!;
    public static T Field<T>(object item, string key) => Js.Field<T>(item, key)!;
}

internal sealed class WorldQuery
{
    public bool Matches => Stage.LessMovement;
}

internal static class PlacesPage
{
    public static bool HasOffscreen() => true;
    public static Surface Offscreen(double width, double height) => new Surface(width, height);
}

/// <summary>The bytes of a picture seen four at a time, a pixel each.</summary>
internal sealed class WholePixels
{
    private readonly Bytes _bytes;
    public WholePixels(Bytes bytes) { _bytes = bytes; }
    private Span<uint> All => System.Runtime.InteropServices.MemoryMarshal.Cast<byte, uint>(_bytes.Data);
    public void Fill(double pixel) => All.Fill((uint)pixel);
    public double this[int index] => All[index];
}
