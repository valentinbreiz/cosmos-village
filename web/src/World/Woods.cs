using System;
using Transpose;

namespace Village;

/// <summary>
/// The forest around the village (forest.js), as the engine draws it. The
/// build hands it over with the map: the ground of each tile, what stands,
/// where nobody walks, and a square of wood that is repeated past the edge of
/// the map for as far as one sees. So there is no edge to see, however far one
/// zooms out. For a map without a forest, a room, nothing changes.
/// </summary>
public static class Woods
{
    /// <summary>The artwork's own pixels to a tile.</summary>
    private const double Tile = 16;
    /// <summary>What stands is looked up by squares of the map, this many tiles wide.</summary>
    private const double Square = 8;
    // How far a picture reaches from the first tile of its ground: up, to the
    // right and downward. The tree house is the largest, eleven rows by nine
    private const double Up = 11, Right = 9, Down = 3;

    /// <summary>What was worked out of a forest.</summary>
    private sealed class Worked
    {
        public readonly Table<string, Rows<Piece>> Squares = new Table<string, Rows<Piece>>(), Repeated = new Table<string, Rows<Piece>>();
        public readonly Group<string> Shut = new Group<string>();
        public Surface? Floor;
    }

    private static readonly Notes<Forest, Worked> s_known = new Notes<Forest, Worked>();

    [Template("({ id: \"forest\", kind: {key}, definitionKey: {key}, x: {x}, y: {y}, width: {width}, height: {height}, zIndex: 1, rotation: 0, color: \"#2f6f45\", textureUrl: null, blocksMovement: false, ownerMemberId: null, isOwnedByLocalMember: false })")]
    private static extern Piece Rooted(string key, double x, double y, double width, double height);

    /// <summary>One letter of a row of the ground, as text.</summary>
    [Template("{row}[{x}]")] private static extern string Mark(string row, int x);

    private static Piece StandingThere(string key, double x, double y, object sizes)
    {
        Rows<double> size = WorldPage.Field<Rows<double>>(sizes, key);
        double width = size[0], height = size[1];
        return Rooted(key, x, y, width, height);
    }

    private static string At(double x, double y) => Js.Text(x) + "," + Js.Text(y);

    private static Worked WorkedOf(Forest forest)
    {
        Worked? made = s_known.Get(forest);
        if (made != null)
        {
            return made;
        }

        made = new Worked();
        for (int i = 0; i < forest.Standing.Count; i++)
        {
            Rows<object> one = forest.Standing[i];
            double x = Js.As<double>(one[1]), y = Js.As<double>(one[2]);
            string at = At(Math.Floor(x / Square), Math.Floor(y / Square));
            Rows<Piece>? there = made.Squares.Get(at);
            if (there == null)
            {
                there = new Rows<Piece>();
                made.Squares.Set(at, there);
            }

            there.Add(StandingThere(Js.As<string>(one[0]), x, y, forest.Sizes));
        }

        for (int i = 0; i < forest.Shut.Count; i++)
        {
            Rows<double> row = forest.Shut[i];
            double x = row[0], y = row[1], many = row[2];
            for (double dx = 0; dx < many; dx++)
            {
                made.Shut.Add(At(x + dx, y));
            }
        }

        s_known.Set(forest, made);
        return made;
    }

    /// <summary>One of the squares that are repeated: its trees, but for those where the plan of the map has its own.</summary>
    private static Rows<Piece> RepeatedAt(Forest forest, Worked made, double column, double row)
    {
        string at = At(column, row);
        Rows<Piece>? trees = made.Repeated.Get(at);
        if (trees != null)
        {
            return trees;
        }

        trees = new Rows<Piece>();
        Rows<double> size = forest.Beyond.Size, from = forest.Beyond.From;
        for (int i = 0; i < forest.Beyond.Trees.Count; i++)
        {
            Rows<object> one = forest.Beyond.Trees[i];
            double x = Js.As<double>(one[1]) + (column * size[0]), y = Js.As<double>(one[2]) + (row * size[1]);
            if (x < from[0] || y < from[1] || x >= from[2] || y >= from[3])
            {
                trees.Add(StandingThere(Js.As<string>(one[0]), x, y, forest.Sizes));
            }
        }

        made.Repeated.Set(at, trees);
        return trees;
    }

    /// <summary>
    /// The engine: what stands on a map, for it to draw what shows: the
    /// furniture as it has it, and of the forest what is near the window, which
    /// goes from (left, top) to (right, bottom), in tiles.
    /// </summary>
    public static Rows<Piece> Standing(Map map, double left, double top, double right, double bottom)
    {
        Rows<Piece> items = map.Decorations ?? new Rows<Piece>();
        Forest? forest = map.Forest;
        if (forest == null)
        {
            return items;
        }

        Worked made = WorkedOf(forest);
        Rows<Piece> near = items.Copy();
        double x0 = left - Right, y0 = top - Down, x1 = right + 1, y1 = bottom + Up;
        double lastRow = Math.Floor(y1 / Square), lastColumn = Math.Floor(x1 / Square);
        for (double row = Math.Floor(y0 / Square); row <= lastRow; row++)
        {
            for (double column = Math.Floor(x0 / Square); column <= lastColumn; column++)
            {
                Rows<Piece>? there = made.Squares.Get(At(column, row));
                if (there != null)
                {
                    near.AddAll(there);
                }
            }
        }

        Rows<double> from = forest.Beyond.From;
        if (x0 < from[0] || y0 < from[1] || x1 >= from[2] || y1 >= from[3])
        {
            double wide = forest.Beyond.Size[0], high = forest.Beyond.Size[1];
            lastRow = Math.Floor(y1 / high);
            lastColumn = Math.Floor(x1 / wide);
            for (double row = Math.Floor(y0 / high); row <= lastRow; row++)
            {
                for (double column = Math.Floor(x0 / wide); column <= lastColumn; column++)
                {
                    Rows<Piece> trees = RepeatedAt(forest, made, column, row);
                    for (int i = 0; i < trees.Count; i++)
                    {
                        Piece tree = trees[i];
                        if (tree.X >= x0 && tree.X <= x1 && tree.Y >= y0 && tree.Y <= y1)
                        {
                            near.Add(tree);
                        }
                    }
                }
            }
        }

        return near;
    }

    /// <summary>
    /// The engine: how large a tile of the ground is painted, on the picture it
    /// keeps of it. With the forest it is in the artwork's own pixels: it takes
    /// a tenth of what the screen would, looks the same, and is not painted
    /// again at each zoom.
    /// </summary>
    public static double FloorSize(Map map, double px) => map.Forest != null ? Tile : px;

    /// <summary>
    /// The engine, painting that picture: the ground of the forest, over the
    /// grass and under what members paint. `sprite`: where a picture is on the
    /// atlas, or null while it is not there yet. Kept, since it never changes:
    /// the engine paints its own again whenever somebody lays a rug.
    /// </summary>
    public static void DrawFloor(Canvas ctx, Map map, double px, Func<string, Sprite?> sprite)
    {
        Forest? forest = map.Forest;
        if (forest == null)
        {
            return;
        }

        Worked made = WorkedOf(forest);
        if (made.Floor == null)
        {
            Table<string, Sprite>? pictures = Pictures(forest, sprite);
            if (pictures == null)
            {
                return;
            }

            made.Floor = PaintFloor(map, forest, pictures);
        }

        ctx.DrawTo(made.Floor, 0, 0, map.Width * px, map.Height * px);
    }

    /// <summary>The picture of each mark of the ground, or null while one is missing. All of them are asked for, so that they load.</summary>
    private static Table<string, Sprite>? Pictures(Forest forest, Func<string, Sprite?> sprite)
    {
        Table<string, Sprite> pictures = new Table<string, Sprite>();
        Rows<string> marks = Js.Keys(forest.Floor.Keys);
        bool whole = true;
        for (int i = 0; i < marks.Count; i++)
        {
            Sprite? picture = sprite(WorldPage.Field<string>(forest.Floor.Keys, marks[i]));
            if (picture == null)
            {
                whole = false;
            }
            else
            {
                pictures.Set(marks[i], picture);
            }
        }

        return whole ? pictures : null;
    }

    private static Surface PaintFloor(Map map, Forest forest, Table<string, Sprite> pictures)
    {
        Surface canvas = Surface.Make(map.Width * Tile, map.Height * Tile);
        Canvas paint = canvas.Pen();
        for (int layer = 0; layer < forest.Floor.Layers.Count; layer++)
        {
            Rows<string> rows = forest.Floor.Layers[layer];
            for (int y = 0; y < rows.Count; y++)
            {
                string row = rows[y];
                for (int x = 0; x < row.Length; x++)
                {
                    string mark = Mark(row, x);
                    Sprite? picture = mark == "." ? null : pictures.Get(mark);
                    if (picture != null)
                    {
                        paint.DrawImage(picture.Image, picture.Sx, picture.Sy, Tile, Tile, x * Tile, y * Tile, Tile, Tile);
                    }
                }
            }
        }

        return canvas;
    }

    /// <summary>Whether a box of the map, in tiles, is on the thicket, on the water or on a stone: no piece stands there (Bases).</summary>
    public static bool InThicket(Map map, double x, double y, double width, double height)
    {
        if (map.Forest == null)
        {
            return false;
        }

        Group<string> shut = WorkedOf(map.Forest).Shut;
        for (double row = Math.Floor(y); row < y + height; row++)
        {
            for (double column = Math.Floor(x); column < x + width; column++)
            {
                if (shut.Has(At(column, row)))
                {
                    return true;
                }
            }
        }

        return false;
    }
}
