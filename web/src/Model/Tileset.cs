using Transpose;

namespace Village;

/// <summary>A ground one paints: grass, sand, stone.</summary>
[ObjectLiteral]
public sealed class Terrain
{
    [Name("key")] public string Key = "";
    [Name("name")] public string Name = "";
    [Name("priority")] public double Priority;
}

/// <summary>One picture of a tileset, in tiles of its sheet, once read (normalizeTileDefinition).</summary>
[ObjectLiteral]
public sealed class TileDefinition
{
    [Name("key")] public string Key = "";
    [Name("name")] public string Name = "";
    [Name("kind")] public string Kind = "";
    [Name("x")] public double X;
    [Name("y")] public double Y;
    [Name("width")] public double Width;
    [Name("height")] public double Height;
    /// <summary>Whether each of its cells blocks, row by row.</summary>
    [Name("collision")] public Rows<bool>? Collision;
    [Name("collisionStates")] public Rows<string>? CollisionStates;
    [Name("terrainKey")] public string? TerrainKey;
    [Name("terrainRole")] public string? TerrainRole;
    [Name("terrainDirection")] public string? TerrainDirection;
    [Name("terrainAgainst")] public string? TerrainAgainst;
    [Name("terrainWeight")] public double TerrainWeight;
}

/// <summary>A picture that moves: `Count` frames, `Step` tiles apart, `Ms` each.</summary>
[ObjectLiteral]
public sealed class Frames
{
    [Name("x")] public double X;
    [Name("y")] public double Y;
    [Name("count")] public double Count;
    [Name("step")] public double Step;
    [Name("ms")] public double Ms;
}

/// <summary>How a plant leans (wind.js): the rows that do, and how far the top one goes.</summary>
[ObjectLiteral]
public sealed class Sway
{
    [Name("top")] public double Top;
    [Name("rows")] public double Rows;
    [Name("reach")] public double Reach;
    [Name("least")] public double? Least;
    [Name("slide")] public double? Slide;
}

/// <summary>The lamps of a picture: `At` is [x, y, how far, colour, flickers] each.</summary>
[ObjectLiteral]
public sealed class Lamp
{
    [Name("size")] public Rows<double> Size = new Rows<double>();
    [Name("at")] public Rows<Rows<object>> At = new Rows<Rows<object>>();
}

/// <summary>A tileset once loaded. `Frames`, `Sway`, `Lamps` and `Panes` are plain objects by the key of a picture, read with Js.Field.</summary>
public sealed class Tileset
{
    public Table<string, TileDefinition> Definitions = new Table<string, TileDefinition>();
    public Table<string, TerrainEntry> TerrainIndex = new Table<string, TerrainEntry>();
    public string? ImageUrl;
    public object? Frames, Sway, Lamps, Panes;
    public double TileSize = 16;
    /// <summary>How large its largest picture is, in tiles, once it was asked: 0 before.</summary>
    public double Largest;
}

/// <summary>An image being fetched, or there (loadTexture).</summary>
public sealed class Texture
{
    public Photo? Image;
    public bool Loaded, Failed;
}
