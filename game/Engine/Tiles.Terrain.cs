using System;

namespace Village;

/// <summary>The grounds one paints, and which tile each cell of them takes: where two meet, one of them has pictures for it.</summary>
public static partial class Tiles
{
    /// <summary>A cell beside another. The four in line come first: they weigh more in what the cell is said to be against.</summary>
    private sealed class Around
    {
        public readonly string Direction;
        public readonly double Dx, Dy, Votes;
        public Around(string direction, double dx, double dy, double votes) { Direction = direction; Dx = dx; Dy = dy; Votes = votes; }
    }

    private const int Cardinals = 4;
    private static readonly Rows<Around> s_around = Rows.Of(
        new Around("N", 0, -1.0, 2), new Around("E", 1, 0, 2), new Around("S", 0, 1, 2), new Around("W", -1.0, 0, 2),
        new Around("NE", 1, -1.0, 1), new Around("SE", 1, 1, 1), new Around("SW", -1.0, 1, 1), new Around("NW", -1.0, -1.0, 1));

    private static readonly Table<string, string> s_directions = Directions();
    private static readonly Table<string, string> s_roles = Roles();

    private static Table<string, string> Directions()
    {
        Table<string, string> to = new Table<string, string>();
        Alias(to, "N", Rows.Of("n", "north", "up"));
        Alias(to, "E", Rows.Of("e", "east", "right"));
        Alias(to, "S", Rows.Of("s", "south", "down"));
        Alias(to, "W", Rows.Of("w", "west", "left"));
        Alias(to, "NE", Rows.Of("ne", "northeast", "upright"));
        Alias(to, "SE", Rows.Of("se", "southeast", "downright"));
        Alias(to, "SW", Rows.Of("sw", "southwest", "downleft"));
        Alias(to, "NW", Rows.Of("nw", "northwest", "upleft"));
        return to;
    }

    private static Table<string, string> Roles()
    {
        Table<string, string> to = new Table<string, string>();
        Alias(to, "Base", Rows.Of("base", "variant"));
        Alias(to, "Edge", Rows.Of("edge"));
        Alias(to, "Corner", Rows.Of("corner", "outercorner"));
        Alias(to, "InnerCorner", Rows.Of("inner", "innercorner"));
        return to;
    }

    private static void Alias(Table<string, string> to, string name, Rows<string> words)
    {
        for (int i = 0; i < words.Count; i++)
        {
            to.Set(words[i], name);
        }
    }

    public static string NormalizeTerrainDirection(string value) => s_directions.Get(Js.Lower(Js.Trim(value))) ?? "None";

    public static string NormalizeTerrainRole(string value) => s_roles.Get(Js.Lower(Js.Trim(value))) ?? "Base";

    public static Rows<Terrain> NormalizeTerrainDefinitions(object? terrains)
    {
        Rows<Terrain> read = new Rows<Terrain>();
        if (!Js.IsArray(terrains))
        {
            return read;
        }

        Rows<object?> given = Js.As<Rows<object?>>(terrains);
        for (int i = 0; i < given.Count; i++)
        {
            object? one = given[i];
            if (one == null)
            {
                continue;
            }

            string key = StringValue(Either(one, "key", "Key"));
            if (key == "")
            {
                continue;
            }

            read.Add(new Terrain
            {
                Key = key,
                Name = Or(StringValue(Either(one, "name", "Name")), key),
                Priority = NumberValue(Either(one, "priority", "Priority"), 0),
            });
        }

        return read;
    }

    /// <summary>
    /// The tiles by the ground they are of. A ground that only tiles name is
    /// made here, so that a tileset half written still works.
    /// </summary>
    public static Table<string, TerrainEntry> BuildTerrainIndex(Rows<Terrain> terrains, Rows<TileDefinition> definitions)
    {
        Table<string, TerrainEntry> index = new Table<string, TerrainEntry>();
        for (int i = 0; i < terrains.Count; i++)
        {
            EnsureEntry(index, terrains[i].Key).Terrain = terrains[i];
        }

        for (int i = 0; i < definitions.Count; i++)
        {
            TileDefinition definition = definitions[i];
            string terrainKey = definition.TerrainKey ?? "";
            if (terrainKey == "")
            {
                continue;
            }

            TerrainEntry entry = EnsureEntry(index, terrainKey);
            if (definition.TerrainRole == "Base")
            {
                entry.BaseTiles.Add(definition);
                continue;
            }

            string direction = definition.TerrainDirection ?? "";
            bool isEdge = definition.TerrainRole == "Edge";
            if (!IsDirectionOf(isEdge, direction))
            {
                continue;
            }

            string against = definition.TerrainAgainst ?? "";
            TerrainSet? set = entry.Transitions.Get(against);
            if (set == null)
            {
                set = new TerrainSet();
                entry.Transitions.Set(against, set);
            }

            Table<string, Rows<TileDefinition>> bucket = isEdge ? set.Edges : definition.TerrainRole == "Corner" ? set.Corners : set.Inners;
            Rows<TileDefinition>? existing = bucket.Get(direction);
            if (existing != null)
            {
                existing.Add(definition);
            }
            else
            {
                bucket.Set(direction, Rows.Of(definition));
            }
        }

        return index;
    }

    private static TerrainEntry EnsureEntry(Table<string, TerrainEntry> index, string key)
    {
        TerrainEntry? entry = index.Get(key);
        if (entry == null)
        {
            entry = new TerrainEntry();
            entry.Terrain = new Terrain { Key = key, Name = key, Priority = 0 };
            index.Set(key, entry);
        }

        return entry;
    }

    /// <summary>An edge lies in line, a corner across.</summary>
    private static bool IsDirectionOf(bool edge, string direction)
    {
        for (int i = edge ? 0 : Cardinals; i < (edge ? Cardinals : s_around.Count); i++)
        {
            if (s_around[i].Direction == direction)
            {
                return true;
            }
        }

        return false;
    }

    private static TerrainSet? GetTransitionSet(TerrainEntry entry, string against) => entry.Transitions.Get(against) ?? entry.Transitions.Get("");

    /// <summary>
    /// Whether it is this ground that draws where it meets that one: one of the
    /// two does, or both would fringe into each other. The one that has pictures
    /// for it wins. When both do, those made for that very pair, then the higher
    /// priority, then the key.
    /// </summary>
    private static bool BlendsToward(Table<string, TerrainEntry> index, TerrainEntry entry, string neighborKey)
    {
        string own = entry.Terrain.Key;
        if (neighborKey == "" || neighborKey == own)
        {
            return false;
        }

        if (GetTransitionSet(entry, neighborKey) == null)
        {
            return false;
        }

        TerrainEntry? neighbor = index.Get(neighborKey);
        if (neighbor == null || GetTransitionSet(neighbor, own) == null)
        {
            return true;
        }

        bool selfSpecific = entry.Transitions.Has(neighborKey);
        if (selfSpecific != neighbor.Transitions.Has(own))
        {
            return selfSpecific;
        }

        if (neighbor.Terrain.Priority != entry.Terrain.Priority)
        {
            return entry.Terrain.Priority > neighbor.Terrain.Priority;
        }

        return Js.Before(own, neighbor.Terrain.Key);
    }

    /// <summary>A number of each cell, always the same: painting again must not move every tuft of grass.</summary>
    private static double HashCell(double x, double y)
    {
        int hash = Js.Imul(Js.Int(x), 374761393) + Js.Imul(Js.Int(y), 668265263);
        hash = Js.Imul(hash ^ (hash >>> 13), 1274126177);
        return Js.Unsigned(hash ^ (hash >>> 16));
    }

    private static TileDefinition? PickWeighted(Rows<TileDefinition>? tiles, double x, double y)
    {
        if (tiles == null || tiles.Count == 0)
        {
            return null;
        }

        if (tiles.Count == 1)
        {
            return tiles[0];
        }

        double totalWeight = 0;
        for (int i = 0; i < tiles.Count; i++)
        {
            totalWeight += tiles[i].TerrainWeight;
        }

        double remaining = HashCell(x, y) % totalWeight;
        for (int i = 0; i < tiles.Count; i++)
        {
            remaining -= tiles[i].TerrainWeight;
            if (remaining < 0)
            {
                return tiles[i];
            }
        }

        return tiles.Last();
    }

    /// <summary>
    /// Fills `foreign`, in the order of s_around, with the cells around that one
    /// whose ground it blends toward, and gives the ground there is most of, or
    /// "". A cell off the map or without a ground counts for nothing: the edge
    /// of a map, or a tile set by hand, grows no fringe.
    /// </summary>
    private static string GetTerrainNeighborhood(Rows<string> grid, double width, double height, double x, double y, Table<string, TerrainEntry> index, TerrainEntry entry, Rows<bool> foreign)
    {
        Table<string, double?> againstVotes = new Table<string, double?>();
        for (int i = 0; i < s_around.Count; i++)
        {
            Around offset = s_around[i];
            double nx = x + offset.Dx, ny = y + offset.Dy;
            foreign.Add(false);
            if (nx < 0 || ny < 0 || nx >= width || ny >= height)
            {
                continue;
            }

            string neighborKey = grid[Js.Place((ny * width) + nx)] ?? "";
            if (!BlendsToward(index, entry, neighborKey))
            {
                continue;
            }

            foreign[i] = true;
            againstVotes.Set(neighborKey, (againstVotes.Get(neighborKey) ?? 0) + offset.Votes);
        }

        string dominantAgainst = "";
        double bestVotes = 0;
        Rows<string> keys = againstVotes.Keys();
        for (int i = 0; i < keys.Count; i++)
        {
            double votes = againstVotes.Get(keys[i]) ?? 0;
            if (votes > bestVotes || (votes == bestVotes && Js.Before(keys[i], dominantAgainst)))
            {
                bestVotes = votes;
                dominantAgainst = keys[i];
            }
        }

        return dominantAgainst;
    }

    /// <summary>
    /// The tile of one cell, by which of the eight around it are of another
    /// ground: an edge, a corner, or an inner corner. What a ground has no
    /// picture for falls back, down to its plain tile: a hard seam, not a hole.
    /// </summary>
    public static TileDefinition? ResolveTerrainCell(Rows<string> grid, double width, double height, double x, double y, Table<string, TerrainEntry> index)
    {
        if (x < 0 || y < 0 || x >= width || y >= height)
        {
            return null;
        }

        string terrainKey = grid[Js.Place((y * width) + x)] ?? "";
        TerrainEntry? entry = terrainKey == "" ? null : index.Get(terrainKey);
        if (entry == null)
        {
            return null;
        }

        TileDefinition? plain = PickWeighted(entry.BaseTiles, x, y);
        Rows<bool> foreign = new Rows<bool>();
        string dominantAgainst = GetTerrainNeighborhood(grid, width, height, x, y, index, entry, foreign);
        TerrainSet? set = dominantAgainst == "" ? null : GetTransitionSet(entry, dominantAgainst);
        if (set == null)
        {
            return plain;
        }

        Rows<string> foreignCardinals = new Rows<string>();
        for (int i = 0; i < Cardinals; i++)
        {
            if (foreign[i])
            {
                foreignCardinals.Add(s_around[i].Direction);
            }
        }

        if (foreignCardinals.Count == 0)
        {
            for (int i = Cardinals; i < s_around.Count; i++)
            {
                TileDefinition? inner = foreign[i] ? PickWeighted(set.Inners.Get(s_around[i].Direction), x, y) : null;
                if (inner != null)
                {
                    return inner;
                }
            }

            return plain;
        }

        if (foreignCardinals.Count == 2)
        {
            string pair = foreignCardinals[0] + foreignCardinals[1];
            string cornerDirection = pair == "ES" ? "SE" : pair == "NE" || pair == "SW" || pair == "NW" ? pair : "";
            TileDefinition? corner = cornerDirection != "" ? PickWeighted(set.Corners.Get(cornerDirection), x, y) : null;
            if (corner != null)
            {
                return corner;
            }
        }

        // One side wants its edge. Whatever has no picture of its own, a strip
        // one tile wide or a corner without art, takes that of its first side
        for (int i = 0; i < foreignCardinals.Count; i++)
        {
            TileDefinition? edge = PickWeighted(set.Edges.Get(foreignCardinals[i]), x, y);
            if (edge != null)
            {
                return edge;
            }
        }

        return plain;
    }
}
