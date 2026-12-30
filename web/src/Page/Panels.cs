using Transpose;

namespace Village;

/// <summary>What the live server answers to whoever furnishes, builds, paints or sits: `error` when it did nothing. A plain object.</summary>
[ObjectLiteral]
public sealed class PanelAnswer
{
    [Name("error")] public string? Error;
    /// <summary>With the error "pieces": how many stand where the house would.</summary>
    [Name("count")] public double Count;
    /// <summary>And how many tiles of walls.</summary>
    [Name("walls")] public double? Walls;
    [Template("({ error: {error} })")] public static extern PanelAnswer Not(string error);
}

/// <summary>What one asks of the server about a piece of furniture: { map, do, ... } as live.py takes it. The keys come in the order the JavaScript sends them.</summary>
[ObjectLiteral]
public sealed class FurnishQuestion
{
    [Name("map")] public string Map = "";
    /// <summary>"place", "move" or "erase".</summary>
    [Name("do")] public string Do = "";
    [Name("id")] public string? Id;
    [Name("key")] public string? Key;
    [Name("x")] public double? X;
    [Name("y")] public double? Y;

    /// <summary>A new piece. Without a key nothing is sent of it.</summary>
    [Template("({ map: {map}, do: \"place\", x: {x}, y: {y}, key: ({key}) ?? undefined })")]
    public static extern FurnishQuestion Place(string map, double x, double y, string? key);
    /// <summary>"move" or "erase", from the panel.</summary>
    [Template("({ map: {map}, do: {what}, x: {x}, y: {y}, id: {id} })")]
    public static extern FurnishQuestion Panel(string map, string what, double x, double y, string id);
    /// <summary>The piece in hand goes there.</summary>
    [Template("({ map: {map}, do: \"move\", id: {id}, x: {x}, y: {y} })")]
    public static extern FurnishQuestion Move(string map, string id, double x, double y);
    [Template("({ map: {map}, do: \"erase\", id: {id} })")]
    public static extern FurnishQuestion Erase(string map, string id);
}

/// <summary>A house one asks for on one's own parcel: { look, x, y, clear }.</summary>
[ObjectLiteral]
public sealed class HouseQuestion
{
    [Name("look")] public string Look = "";
    [Name("x")] public double X;
    [Name("y")] public double Y;
    /// <summary>What stands there may go.</summary>
    [Name("clear")] public bool? Clear;

    [Template("({ look: {look}, x: {x}, y: {y} })")] public static extern HouseQuestion Of(string look, double x, double y);
    [Template("Object.assign({}, {house}, { clear: true })")] public static extern HouseQuestion Cleared(HouseQuestion house);
}

/// <summary>A stroke of the ground or of walls: { map, do, key, at }. `at`: its tiles as Paint.RowsOf gives them.</summary>
[ObjectLiteral]
public sealed class PaintQuestion
{
    [Name("map")] public string Map = "";
    /// <summary>"ground" or "walls".</summary>
    [Name("do")] public string Do = "";
    /// <summary>With what, or null: as it was built, or no wall.</summary>
    [Name("key")] public string? Key;
    [Name("at")] public Rows<double> At = new Rows<double>();

    [Template("({ map: {map}, do: {what}, key: {key}, at: {at} })")] public static extern PaintQuestion Of(string map, string what, string? key, Rows<double> at);
}
