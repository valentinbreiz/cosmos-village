using Transpose;

namespace Village;

/// <summary>What `getBottomHudInset` found beside the canvas, for as long as it is there.</summary>
internal sealed class BottomHud
{
    public readonly object Host;
    public readonly Rows<HudPiece?> List;
    public BottomHud(object host, Rows<HudPiece?> list) { Host = host; List = list; }
}

/// <summary>A file of tilesets/, as JSON.parse gives it.</summary>
[ObjectLiteral]
internal sealed class TilesetFile
{
    [Name("image")] public string? Image;
    [Name("tileSize")] public double TileSize;
    [Name("definitions")] public object? Definitions;
    [Name("terrains")] public object? Terrains;
    [Name("frames")] public object? Frames;
    [Name("sway")] public object? Sway;
    [Name("lamps")] public object? Lamps;
    [Name("panes")] public object? Panes;
}
