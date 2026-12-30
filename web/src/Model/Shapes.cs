using System;
using Transpose;

namespace Village;

/// <summary>A place, in tiles of a map or in pixels. A plain { x, y } of JavaScript.</summary>
[ObjectLiteral]
public class Spot
{
    [Name("x")] public double X;
    [Name("y")] public double Y;
    /// <summary>A new one, written { x, y } in place: `new Spot { ... }` makes a function each time.</summary>
    [Template("({ x: {x}, y: {y} })")] public static extern Spot Of(double x, double y);
}

/// <summary>A rectangle, in tiles of a map. A plain { x, y, width, height } of JavaScript.</summary>
[ObjectLiteral]
public class Box : Spot
{
    [Name("width")] public double Width;
    [Name("height")] public double Height;
    [Template("({ x: {x}, y: {y}, width: {width}, height: {height} })")] public static extern Box Of(double x, double y, double width, double height);
}

/// <summary>Something that stands: it is drawn in the order of `Sort`, the row of the map its foot is on.</summary>
public sealed class Drawable
{
    public readonly double Sort;
    public readonly Action Draw;
    public Drawable(double sort, Action draw) { Sort = sort; Draw = draw; }
}

/// <summary>Where a picture is on its sheet, once that sheet is there. Made anew for each drawing: one may change Sx and Sy.</summary>
public sealed class Sprite
{
    public Picture Image;
    /// <summary>The part of the sheet it is, in its pixels.</summary>
    public double Sx, Sy, Sw, Sh;
    public double TilesWide, TilesHigh;
    public Sprite(Picture image, double sx, double sy, double sw, double sh, double tilesWide, double tilesHigh)
    {
        Image = image; Sx = sx; Sy = sy; Sw = sw; Sh = sh; TilesWide = tilesWide; TilesHigh = tilesHigh;
    }
}

/// <summary>Whoever is on a map, the player or another. Where they stand is Tile*, where they are drawn Render*.</summary>
public sealed class Person
{
    public string UserId = "", Name = "", AvatarUrl = "", AccentColor = "";
    public double TileX, TileY, RenderX, RenderY;
    /// <summary>0 down, 1 left, 2 right, 3 up: where another looks.</summary>
    public double Facing;
    public string? BuildingId;
    // Of the player alone: the step they are taking
    public double StartX, StartY, TargetX, TargetY, ProgressMs, StepMs;
    public bool Moving;
}
