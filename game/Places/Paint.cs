using System;
using Transpose;

namespace Village;

/// <summary>What is painted in the village, the ground and the walls (paint.js): the rules. What was painted is kept by PaintKeeper.</summary>
public static class Paint
{
    /// <summary>Tiles as the server is told them: short rows, [x, y, how many, ...].</summary>
    public static Rows<double> RowsOf(Rows<Spot> tiles)
    {
        Rows<double> rows = new Rows<double>();
        Rows<Spot> sorted = tiles.Copy().Sort((a, b) => a.Y != b.Y ? a.Y - b.Y : a.X - b.X);
        for (int i = 0; i < sorted.Count; i++)
        {
            Spot tile = sorted[i];
            int last = rows.Count - 3;
            if (last >= 0 && rows[last + 1] == tile.Y && rows[last] + rows[last + 2] == tile.X)
            {
                rows[last + 2] = rows[last + 2] + 1;
            }
            else
            {
                rows.Add(tile.X);
                rows.Add(tile.Y);
                rows.Add(1);
            }
        }

        return rows;
    }

    private static bool Strokes(string? tool) => tool == "Paint" || tool == "Walls";

    /// <summary>
    /// Whether one may paint that tile, as far as the page knows. A parcel is its
    /// member's; everything else is of whoever the map says (`paintable`). True
    /// for any other tool.
    /// </summary>
    public static bool PaintFits(Map map, string tool, double x, double y)
    {
        if (!Strokes(tool))
        {
            return true;
        }

        Rows<Plot> plots = map.Plots ?? new Rows<Plot>();
        for (int i = 0; i < plots.Count; i++)
        {
            Plot plot = plots[i];
            if (plot.Claimable && x >= plot.X && y >= plot.Y && x < plot.X + plot.Width && y < plot.Y + plot.Height)
            {
                return Js.Truthy(plot.IsOwnedByLocalMember);
            }
        }

        return Js.Truthy(map.Paintable);
    }

    /// <summary>The land that shows as one's to paint, or null for any other tool.</summary>
    public static Rows<Box>? PaintAreas(Map map, string tool)
    {
        if (!Strokes(tool))
        {
            return null;
        }

        if (Js.Truthy(map.Paintable))
        {
            return Rows.Of(Box.Of(0, 0, map.Width, map.Height));
        }

        Rows<Box> own = new Rows<Box>();
        Rows<Plot> plots = map.Plots ?? new Rows<Plot>();
        for (int i = 0; i < plots.Count; i++)
        {
            if (plots[i].Claimable && plots[i].IsOwnedByLocalMember)
            {
                own.Add(plots[i]);
            }
        }

        return own;
    }
}

/// <summary>
/// What members painted (makePaint of paint.js). The scene has the world as it
/// was built. The live server keeps what was painted since, and says it by name:
/// which ground a tile has, which style of wall stands on it. Which picture that
/// makes is worked out here with the engine's own rules, so that a stroke looks
/// the same when it is drawn and once it is kept.
///
/// The engine shows a stroke before it is kept, and changes the tiles of the map
/// for it: the world as built is a copy here, what goes on the map another.
/// </summary>
public sealed class PaintKeeper
{
    /// <summary>How deep the engine draws them. A ground tile under that was set by hand: it is of no ground, and nothing joins it.</summary>
    private const double Ground = -100, Wall = 10;

    /// <summary>A map, its ground and walls as built, and what was painted over them, all by the number of the tile. "" for a wall that is gone.</summary>
    private sealed class Place
    {
        public readonly Map Map;
        public readonly Table<double, Rows<Piece>> Ground = new Table<double, Rows<Piece>>();
        public readonly Table<double, Piece> Standing = new Table<double, Piece>();
        public readonly Table<double, string> Painted = new Table<double, string>();
        public readonly Table<double, string> Walled = new Table<double, string>();
        public Place(Map map) { Map = map; }
    }

    private readonly Table<string, TerrainEntry> _index;
    /// <summary>The key of a tile -> the ground it is of.</summary>
    private readonly Table<string, string?> _terrain = new Table<string, string?>();
    private readonly Group<string> _styles = new Group<string>();
    private readonly Table<string, Place> _places = new Table<string, Place>();

    /// <summary>What one may paint the ground with.</summary>
    public Rows<PaintGround> Grounds { get; }

    /// <summary>To be made once the rooms of the houses are among the maps (HouseKeeper).</summary>
    public PaintKeeper(Scene scene)
    {
        PaintBox? given = scene.Paint;
        Grounds = given == null ? new Rows<PaintGround>() : given.Grounds;
        Rows<TileDefinition> definitions = Tiles.NormalizeTileDefinitions(given == null ? null : given.Tiles);
        _index = Tiles.BuildTerrainIndex(Tiles.NormalizeTerrainDefinitions(given == null ? null : given.Terrains), definitions);
        for (int i = 0; i < definitions.Count; i++)
        {
            _terrain.Set(definitions[i].Key, definitions[i].TerrainKey);
        }

        Rows<WallSet> sets = scene.BuildWallSets ?? new Rows<WallSet>();
        for (int i = 0; i < sets.Count; i++)
        {
            _styles.Add(sets[i].Key);
        }

        for (int i = 0; i < scene.Maps.Count; i++)
        {
            _places.Set(scene.Maps[i].Id, Built(scene.Maps[i]));
        }
    }

    private static Place Built(Map map)
    {
        Place place = new Place(map);
        Rows<Piece> ground = (map.GroundTiles ?? new Rows<Piece>()).Copy().Sort((a, b) => a.ZIndex - b.ZIndex);
        for (int i = 0; i < ground.Count; i++)
        {
            Piece item = ground[i];
            if (item.ZIndex > Ground)
            {
                continue;
            }

            double at = (item.Y * map.Width) + item.X;
            Rows<Piece>? there = place.Ground.Get(at);
            if (there == null)
            {
                there = new Rows<Piece>();
                place.Ground.Set(at, there);
            }

            there.Add(Js.Copy(item));
        }

        Rows<Piece> decorations = map.Decorations ?? new Rows<Piece>();
        for (int i = 0; i < decorations.Count; i++)
        {
            Piece item = decorations[i];
            if (StyleOf(item) != null)
            {
                place.Standing.Set((item.Y * map.Width) + item.X, item);
            }
        }

        return place;
    }

    /// <summary>The style of a wall, or null for what is none.</summary>
    private static string? StyleOf(Piece item)
    {
        WallKey? wall = Walls.ParseKey(item.DefinitionKey);
        return wall == null ? null : wall.WallSetKey;
    }

    /// <summary>The tiles of such rows that are on a map, by their number on it. None when they are no such rows.</summary>
    private static Rows<double> TilesOf(object? told, Map map)
    {
        Rows<double> tiles = new Rows<double>();
        if (!Js.IsArray(told))
        {
            return tiles;
        }

        Rows<double> rows = Js.As<Rows<double>>(told);
        for (int i = 0; i < rows.Count; i++)
        {
            if (!Js.IsInteger(rows[i]))
            {
                return tiles;
            }
        }

        for (int i = 0; i + 2 < rows.Count; i += 3)
        {
            double x = rows[i], y = rows[i + 1], many = rows[i + 2];
            if (y < 0 || y >= map.Height)
            {
                continue;
            }

            double to = Math.Min(map.Width, x + many);
            for (double at = Math.Max(0, x); at < to; at++)
            {
                tiles.Add((y * map.Width) + at);
            }
        }

        return tiles;
    }

    /// <summary>The ground of a map as it is drawn: what was painted, and the tiles beside it that meet it.</summary>
    private Rows<Piece> GroundOf(Place place)
    {
        Rows<Piece> drawn = new Rows<Piece>();
        Rows<double> tiled = place.Ground.Keys();
        if (place.Painted.Count == 0)
        {
            for (int i = 0; i < tiled.Count; i++)
            {
                AddAll(drawn, place.Ground.Get(tiled[i]));
            }

            return drawn;
        }

        double width = place.Map.Width, height = place.Map.Height;
        Rows<string> grid = GridOf(place, tiled);
        Group<double> near = Near(place, width, height);
        for (int i = 0; i < tiled.Count; i++)
        {
            if (!near.Has(tiled[i]))
            {
                AddAll(drawn, place.Ground.Get(tiled[i]));
            }
        }

        Rows<double> again = near.Items();
        for (int i = 0; i < again.Count; i++)
        {
            double at = again[i], x = at % width, y = Math.Floor(at / width);
            Rows<Piece> items = place.Ground.Get(at) ?? new Rows<Piece>();
            bool painted = place.Painted.Has(at);
            // None where there was none: the grass outdoors is no tile
            TileDefinition? tile = painted || items.Count > 0 ? Tiles.ResolveTerrainCell(grid, width, height, x, y, _index) : null;
            if (tile == null)
            {
                AddAll(drawn, items);
            }
            else if (painted)
            {
                drawn.Add(PieceMaker.Make("p" + Js.Text(x) + "." + Js.Text(y), tile.Key, x, y, 1, 1, Ground, false));
            }
            else
            {
                Piece first = Js.Copy(items[0]);
                first.Kind = tile.Key;
                first.DefinitionKey = tile.Key;
                drawn.Add(first);
                AddAll(drawn, items.From(1));
            }
        }

        return drawn;
    }

    private static void AddAll(Rows<Piece> to, Rows<Piece>? items)
    {
        for (int i = 0; items != null && i < items.Count; i++)
        {
            to.Add(items[i]);
        }
    }

    /// <summary>Which ground each tile of a map has now, "" for none.</summary>
    private Rows<string> GridOf(Place place, Rows<double> tiled)
    {
        Map map = place.Map;
        Rows<string> grid = new Rows<string>(Js.Int(map.Width * map.Height)).Fill(map.MapKind == "Outdoor" ? "grass" : "");
        for (int i = 0; i < tiled.Count; i++)
        {
            Rows<Piece> items = place.Ground.Get(tiled[i]) ?? new Rows<Piece>();
            Piece first = items[0];
            grid[Js.Int(tiled[i])] = first.ZIndex == Ground ? _terrain.Get(first.DefinitionKey) ?? "" : "";
        }

        Rows<double> painted = place.Painted.Keys();
        for (int i = 0; i < painted.Count; i++)
        {
            grid[Js.Int(painted[i])] = place.Painted.Get(painted[i]) ?? "";
        }

        return grid;
    }

    /// <summary>What was painted, and the eight tiles around each.</summary>
    private static Group<double> Near(Place place, double width, double height)
    {
        Group<double> near = new Group<double>();
        Rows<double> painted = place.Painted.Keys();
        for (int i = 0; i < painted.Count; i++)
        {
            double x = painted[i] % width, y = Math.Floor(painted[i] / width);
            for (double row = y - 1; row <= y + 1; row++)
            {
                for (double column = x - 1; column <= x + 1; column++)
                {
                    if (column >= 0 && column < width && row >= 0 && row < height)
                    {
                        near.Add((row * width) + column);
                    }
                }
            }
        }

        return near;
    }

    /// <summary>The walls of a map: each drawn by which others are around it.</summary>
    private static Rows<Piece> WallsOf(Place place)
    {
        double width = place.Map.Width;
        Table<double, string?> now = new Table<double, string?>();
        place.Standing.Each((item, at) => now.Set(at, StyleOf(item)));
        place.Walled.Each((style, at) =>
        {
            if (style != "")
            {
                now.Set(at, style);
            }
            else
            {
                now.Drop(at);
            }
        });
        Func<double, double, bool> has = (x, y) => x >= 0 && x < width && now.Has((y * width) + x);
        Rows<Piece> drawn = new Rows<Piece>();
        Rows<double> tiles = now.Keys();
        for (int i = 0; i < tiles.Count; i++)
        {
            double at = tiles[i], x = at % width, y = Math.Floor(at / width);
            string? key = Walls.MakeKey(now.Get(at), Walls.ResolveWallFrame(Walls.GetNeighborMask(has, x, y)));
            Piece? was = place.Standing.Get(at);
            string id = was != null ? was.Id : "w" + Js.Text(x) + "." + Js.Text(y);
            drawn.Add(PieceMaker.Make(id, key, x, y, 1, 1, Wall, true));
        }

        return drawn;
    }

    /// <summary>Takes in what is told of some tiles of a map: { ground, walls }, each { a name: rows of tiles }.</summary>
    private void Take(Place place, object told)
    {
        object? ground = Js.Field<object>(told, "ground");
        Rows<string> keys = ground == null ? new Rows<string>() : Js.Keys(ground);
        for (int i = 0; ground != null && i < keys.Count; i++)
        {
            string key = keys[i];
            bool isGround = _index.Has(key);
            Rows<double> tiles = TilesOf(Js.Field<object>(ground, key), place.Map);
            for (int n = 0; n < tiles.Count; n++)
            {
                if (isGround)
                {
                    place.Painted.Set(tiles[n], key);
                }
                else
                {
                    place.Painted.Drop(tiles[n]);
                }
            }
        }

        object? walls = Js.Field<object>(told, "walls");
        keys = walls == null ? new Rows<string>() : Js.Keys(walls);
        for (int i = 0; walls != null && i < keys.Count; i++)
        {
            string key = keys[i];
            Rows<double> tiles = TilesOf(Js.Field<object>(walls, key), place.Map);
            for (int n = 0; n < tiles.Count; n++)
            {
                if (key != "" ? _styles.Has(key) : place.Standing.Has(tiles[n]))
                {
                    place.Walled.Set(tiles[n], key);
                }
                else if (key == "")
                {
                    // None now, and none was built
                    place.Walled.Drop(tiles[n]);
                }
            }
        }
    }

    /// <summary>Somebody painted: { map, ground, walls } as the live server says it. The map it is of, or null for one there is not.</summary>
    public string? Change(object? change)
    {
        string? map = change == null ? null : Js.Field<string>(change, "map");
        Place? place = map == null ? null : _places.Get(map);
        if (change == null || place == null)
        {
            return null;
        }

        Take(place, change);
        return map;
    }

    /// <summary>
    /// All that was painted since the world was built, { map id: { ground, walls } }:
    /// the maps that have some, or had until now. Whatever is shown, this makes it right.
    /// </summary>
    public Rows<string> All(object? maps)
    {
        Rows<string> changed = new Rows<string>();
        Rows<string> ids = _places.Keys();
        for (int i = 0; i < ids.Count; i++)
        {
            Place? place = _places.Get(ids[i]);
            if (place == null)
            {
                continue;
            }

            int had = place.Painted.Count + place.Walled.Count;
            place.Painted.Clear();
            place.Walled.Clear();
            object? told = maps == null ? null : Js.Field<object>(maps, ids[i]);
            if (told != null && Js.Truthy(told))
            {
                Take(place, told);
            }

            if (had + place.Painted.Count + place.Walled.Count > 0)
            {
                changed.Add(ids[i]);
            }
        }

        return changed;
    }

    /// <summary>Puts on a map of the scene what it now shows. The rugs and the furniture stay as they are.</summary>
    public void Lay(string id)
    {
        Place? place = _places.Get(id);
        if (place == null)
        {
            throw new ArgumentException("No such map: " + id);
        }

        Map map = place.Map;
        Rows<Piece> ground = GroundOf(place).Map(item => Js.Copy(item));
        AddAll(ground, (map.GroundTiles ?? new Rows<Piece>()).Where(item => item.ZIndex > Ground));
        map.GroundTiles = ground;
        Rows<Piece> decorations = (map.Decorations ?? new Rows<Piece>()).Where(item => StyleOf(item) == null);
        AddAll(decorations, WallsOf(place));
        map.Decorations = decorations;
    }

    /// <summary>How many tiles are not as they were built.</summary>
    public int Count
    {
        get
        {
            int sum = 0;
            _places.Each((place, id) => sum += place.Painted.Count + place.Walled.Count);
            return sum;
        }
    }

    /// <summary>The tile of the wall that has that id, or null for anything else.</summary>
    public Spot? WallAt(string mapId, string id)
    {
        Place? place = _places.Get(mapId);
        Rows<Piece>? decorations = place == null ? null : place.Map.Decorations;
        for (int i = 0; decorations != null && i < decorations.Count; i++)
        {
            Piece item = decorations[i];
            if (item.Id == id && StyleOf(item) != null)
            {
                return Spot.Of(item.X, item.Y);
            }
        }

        return null;
    }
}
