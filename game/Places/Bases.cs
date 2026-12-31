using System;
using Transpose;

namespace Village;

/// <summary>
/// What the pieces of furniture stand on (bases.js). A place, of a member or of
/// a piece, is by quarters of a tile, and a piece blocks its base alone: the
/// trunk of a tree, the feet of a table. The engine asks here what blocks, where
/// what one holds goes and whether it may, and at which depth a piece is drawn.
/// The live server decides by the same rules.
/// </summary>
public static class Bases
{
    private const double Quarters = 4;
    /// <summary>The box a member stands on, in tiles from their place: as far from each side, half a tile wide.</summary>
    private const double FeetIn = 0.25, FeetSize = 0.5;
    /// <summary>How far under their feet the place of a member ends: they are drawn at that depth.</summary>
    private const double Under = 1 - FeetIn - FeetSize;
    /// <summary>The depth of what moves and lies on the ground, the floating stones of the castle: under whoever walks there.</summary>
    private const double Flat = 2;

    /// <summary>What the catalog says of a piece, by its key.</summary>
    private static readonly Table<string?, Furnishing> s_pieces = new Table<string?, Furnishing>();

    /// <summary>To be called with the catalog of the scene, before the engine starts.</summary>
    public static void Know(Rows<Furnishing>? catalog)
    {
        s_pieces.Clear();
        if (catalog == null)
        {
            return;
        }

        for (int i = 0; i < catalog.Count; i++)
        {
            s_pieces.Set(catalog[i].Key, catalog[i]);
        }
    }

    private static bool Overlap(Box a, Box b)
    {
        return a.X < b.X + b.Width && a.X + a.Width > b.X && a.Y < b.Y + b.Height && a.Y + a.Height > b.Y;
    }

    private static bool Holds(Box rect, Box inner)
    {
        return inner.X >= rect.X && inner.Y >= rect.Y
            && inner.X + inner.Width <= rect.X + rect.Width && inner.Y + inner.Height <= rect.Y + rect.Height;
    }

    /// <summary>Whether that is a place: a number of tiles, by quarters.</summary>
    public static bool IsPlace(object? value) => Js.IsNumber(value) && Js.IsInteger(Js.As<double>(value) * 4);

    /// <summary>What is under the feet of a member at that place, in tiles.</summary>
    public static Box FeetAt(double x, double y) => Box.Of(x + FeetIn, y + FeetIn, FeetSize, FeetSize);

    /// <summary>The tile a member at that place is on: the one under the middle of their feet.</summary>
    public static Spot TileAt(double x, double y)
    {
        return Spot.Of(Math.Floor(x + FeetIn + (FeetSize / 2)), Math.Floor(y + FeetIn + (FeetSize / 2)));
    }

    /// <summary>The base of a piece of that key as the catalog has it, or null: none, or no piece.</summary>
    private static Rows<Rows<double>>? BaseOf(string? key)
    {
        Furnishing? piece = s_pieces.Get(key);
        return piece == null ? null : piece.Base;
    }

    /// <summary>What a piece of that key stands on there, as boxes in tiles: its base, or its whole ground when it has none.</summary>
    public static Rows<Box> BasesAt(string? key, double x, double y, double width, double height)
    {
        Rows<Rows<double>>? parts = BaseOf(key);
        Rows<Box> boxes = new Rows<Box>();
        if (parts == null)
        {
            boxes.Add(Box.Of(x, y, width, height));
            return boxes;
        }

        // A constant of the class is looked up at each use: here at each frame, for each piece
        double quarters = Quarters;
        for (int i = 0; i < parts.Count; i++)
        {
            Rows<double> part = parts[i];
            boxes.Add(Box.Of(x + (part[0] / quarters), y + (part[1] / quarters), part[2] / quarters, part[3] / quarters));
        }

        return boxes;
    }

    /// <summary>The same of a piece, a wall or a building of the map: Js.As&lt;Piece&gt;(building), which has no definitionKey.</summary>
    public static Rows<Box> BasesOf(Piece item) => BasesAt(item.DefinitionKey, item.X, item.Y, item.Width, item.Height);

    /// <summary>The boxes of a piece that blocks, or null for what has no base: a wall, a building.</summary>
    public static Rows<Box>? BlockedBy(Piece item) => BaseOf(item.DefinitionKey) != null ? BasesOf(item) : null;

    /// <summary>The depth a piece that stands is drawn at: a member whose feet are under its base is in front of it.</summary>
    public static double DepthOf(Piece item)
    {
        if (item.ZIndex == Flat)
        {
            return item.Y - 1;
        }

        if (BaseOf(item.DefinitionKey) == null)
        {
            return item.Y + item.Height;
        }

        Rows<Box> boxes = BasesOf(item);
        double low = double.NegativeInfinity;
        for (int i = 0; i < boxes.Count; i++)
        {
            low = Math.Max(low, boxes[i].Y + boxes[i].Height);
        }

        return low + Under;
    }

    /// <summary>The desks and tables of a map that hold that piece.</summary>
    public static Rows<Piece> HoldersOf(Map map, Box item)
    {
        Rows<Piece> holders = new Rows<Piece>();
        Rows<Piece> decorations = map.Decorations ?? new Rows<Piece>();
        for (int i = 0; i < decorations.Count; i++)
        {
            Piece other = decorations[i];
            if (other.ZIndex != 0)
            {
                continue;
            }

            Furnishing? kind = s_pieces.Get(other.DefinitionKey);
            if (kind != null && kind.SupportsItems && Holds(other, item))
            {
                holders.Add(other);
            }
        }

        return holders;
    }

    /// <summary>
    /// Where what one holds goes when the pointer is there, in tiles: a piece by
    /// quarters, held by the middle of its base. The pointer itself for a tool
    /// that picks a piece, and null for what goes by tiles, a house or a stroke.
    /// </summary>
    public static Spot? HeldAt(BuildState build, bool strokes, double x, double y)
    {
        if (strokes || (build.Definition != null && build.Definition.House != null))
        {
            return null;
        }

        Spot? middle = MiddleHeld(build);
        return middle == null ? Spot.Of(x, y) : Spot.Of(Near(x - middle.X), Near(y - middle.Y));
    }

    /// <summary>The middle of the base of the piece one holds, from the place of that piece. Null when one holds none, or a house.</summary>
    public static Spot? MiddleHeld(BuildState build)
    {
        Furnishing? definition = build.Definition;
        if (definition == null || definition.House != null || !(build.Tool == "Furnish" || (build.Tool == "Move" && build.MovingObject != null)))
        {
            return null;
        }

        Rows<Box> boxes = BasesAt(definition.Key, 0, 0, definition.FootprintWidth ?? 1, definition.FootprintHeight ?? 1);
        double left = double.PositiveInfinity, top = double.PositiveInfinity;
        double right = double.NegativeInfinity, bottom = double.NegativeInfinity;
        for (int i = 0; i < boxes.Count; i++)
        {
            Box box = boxes[i];
            left = Math.Min(left, box.X);
            top = Math.Min(top, box.Y);
            right = Math.Max(right, box.X + box.Width);
            bottom = Math.Max(bottom, box.Y + box.Height);
        }

        return Spot.Of((left + right) / 2, (top + bottom) / 2);
    }

    private static double Near(double value) => Js.Round(value * Quarters) / Quarters;

    /// <summary>
    /// Whether what one holds, a piece or a wall, may go there as far as the page
    /// knows, or null for another tool. `people`: who is on the map, the player
    /// too. `editable`: whether one may furnish that box of the map.
    /// </summary>
    public static bool? PieceFits(Map map, BuildState build, double x, double y, double width, double height, Rows<Person> people, Func<Box, bool> editable)
    {
        if (build.Tool == "Paint" || build.Tool == "Erase")
        {
            return null;
        }

        Furnishing? definition = build.Definition;
        bool wall = build.Tool == "Walls";
        string layer = wall || definition == null ? "Furniture" : definition.PlacementLayer ?? "Furniture";
        Rows<Box> boxes = wall ? Rows.Of(Box.Of(x, y, width, height)) : BasesAt(definition == null ? null : definition.Key, x, y, width, height);
        for (int i = 0; i < boxes.Count; i++)
        {
            Box box = boxes[i];
            if (box.X < 0 || box.Y < 0 || box.X + box.Width > map.Width || box.Y + box.Height > map.Height)
            {
                return false;
            }
        }

        for (int i = 0; i < boxes.Count; i++)
        {
            if (!editable(boxes[i]))
            {
                return false;
            }
        }

        if (IsForSale(map, boxes))
        {
            return false;
        }

        Spot? spawn = map.SpawnTile;
        if (spawn != null && On(boxes, Box.Of(spawn.X, spawn.Y, 1, 1)))
        {
            return false;
        }

        // What goes on a desk is where the desk may be
        if (layer != "Surface" && (IsInWorld(map, boxes) || IsOnWorld(map, boxes)))
        {
            return false;
        }

        if ((wall || (definition != null && definition.BlocksMovement)) && IsOnSomebody(people, boxes))
        {
            return false;
        }

        string? moving = build.MovingObject == null ? null : build.MovingObject.Id;
        if (layer == "Floor")
        {
            return !IsOnRug(map, boxes, moving);
        }

        Rows<Piece> decorations = map.Decorations ?? new Rows<Piece>();
        for (int i = 0; i < decorations.Count; i++)
        {
            Piece item = decorations[i];
            // One paints over a wall to change its style
            if (item.Id == moving || (wall && IsWall(item)))
            {
                continue;
            }

            // What stands is in the way of what stands, what is on a desk of what is on it too
            if ((item.ZIndex == 5) == (layer == "Surface") && Meet(boxes, BasesOf(item)))
            {
                return false;
            }
        }

        return layer != "Surface" || HoldersOf(map, Box.Of(x, y, width, height)).Count > 0;
    }

    private static bool On(Rows<Box> boxes, Box box)
    {
        for (int i = 0; i < boxes.Count; i++)
        {
            if (Overlap(boxes[i], box))
            {
                return true;
            }
        }

        return false;
    }

    private static bool Meet(Rows<Box> boxes, Rows<Box> others)
    {
        for (int i = 0; i < others.Count; i++)
        {
            if (On(boxes, others[i]))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsWall(Piece item) => Js.Starts(Js.TextOf(item.DefinitionKey), "wall:");

    private static bool IsForSale(Map map, Rows<Box> boxes)
    {
        Rows<Plot> plots = map.Plots ?? new Rows<Plot>();
        for (int i = 0; i < plots.Count; i++)
        {
            if (plots[i].ForSale && On(boxes, plots[i]))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>On a building, or in the thicket.</summary>
    private static bool IsInWorld(Map map, Rows<Box> boxes)
    {
        Rows<Building> buildings = map.Buildings ?? new Rows<Building>();
        for (int i = 0; i < buildings.Count; i++)
        {
            if (On(boxes, buildings[i]))
            {
                return true;
            }
        }

        for (int i = 0; i < boxes.Count; i++)
        {
            Box box = boxes[i];
            if (Woods.InThicket(map, box.X, box.Y, box.Width, box.Height))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>On what the world has that is no furniture: the red carpet of the cinema, and its stage, where no rug goes under it either.</summary>
    private static bool IsOnWorld(Map map, Rows<Box> boxes)
    {
        Rows<Piece> ground = map.GroundTiles ?? new Rows<Piece>();
        for (int i = 0; i < ground.Count; i++)
        {
            Piece item = ground[i];
            if (item.ZIndex > -100.0 && item.ZIndex < -10.0 && On(boxes, item))
            {
                return true;
            }
        }

        Rows<Piece> decorations = map.Decorations ?? new Rows<Piece>();
        for (int i = 0; i < decorations.Count; i++)
        {
            Piece item = decorations[i];
            if (!s_pieces.Has(item.DefinitionKey) && !IsWall(item) && On(boxes, item))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsOnSomebody(Rows<Person> people, Rows<Box> boxes)
    {
        for (int i = 0; i < people.Count; i++)
        {
            if (On(boxes, FeetAt(people[i].TileX, people[i].TileY)))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsOnRug(Map map, Rows<Box> boxes, string? moving)
    {
        Rows<Piece> ground = map.GroundTiles ?? new Rows<Piece>();
        for (int i = 0; i < ground.Count; i++)
        {
            Piece item = ground[i];
            if (item.ZIndex == -10.0 && item.Id != moving && On(boxes, item))
            {
                return true;
            }
        }

        return false;
    }
}
