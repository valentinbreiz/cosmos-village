namespace Village;

/// <summary>
/// The furniture, between the live server and the engine (makeFurniture of
/// furniture.js). The scene has the world as it was built. The live server keeps
/// what members changed since, and says it as short entries, [id, key, x, y].
/// Here those become what the engine draws, and what it is handed to turn the
/// furniture it shows into the furniture there is (applyBuildResult).
/// </summary>
public sealed class FurnitureKeeper
{
    private readonly Table<string, Furnishing> _catalog = new Table<string, Furnishing>();
    /// <summary>The pieces of each map by their id: as built, and as shown now.</summary>
    private readonly Table<string, Table<string, Piece>> _built = new Table<string, Table<string, Piece>>();
    private readonly Table<string, Table<string, Piece>> _shown = new Table<string, Table<string, Piece>>();

    public FurnitureKeeper(Scene scene)
    {
        Rows<Furnishing> catalog = scene.BuildCatalog ?? new Rows<Furnishing>();
        for (int i = 0; i < catalog.Count; i++)
        {
            _catalog.Set(catalog[i].Key, catalog[i]);
        }

        for (int i = 0; i < scene.Maps.Count; i++)
        {
            Map map = scene.Maps[i];
            Table<string, Piece> pieces = new Table<string, Piece>();
            Keep(pieces, map.GroundTiles);
            Keep(pieces, map.Decorations);
            _built.Set(map.Id, pieces);
            _shown.Set(map.Id, new Table<string, Piece>(pieces));
        }
    }

    private void Keep(Table<string, Piece> pieces, Rows<Piece>? items)
    {
        for (int i = 0; items != null && i < items.Count; i++)
        {
            Piece item = items[i];
            if (_catalog.Has(item.DefinitionKey) && (item.ZIndex == -10.0 || item.ZIndex == 0 || item.ZIndex == 5))
            {
                pieces.Set(item.Id, item);
            }
        }
    }

    /// <summary>How deep a piece is drawn, by its layer: scene.py's LAYERS.</summary>
    private static double Depth(string layer) => layer == "Floor" ? -10.0 : layer == "Surface" ? 5 : 0;

    /// <summary>What the engine draws of an entry, or null for one that makes no sense here.</summary>
    private Piece? Drawn(string mapId, object? said)
    {
        if (!Js.IsArray(said))
        {
            return null;
        }

        Rows<object> entry = Js.As<Rows<object>>(said);
        string key = Js.As<string>(entry[1]);
        Furnishing? item = _catalog.Get(key);
        if (!Js.IsString(entry[0]) || item == null || !Bases.IsPlace(entry[2]) || !Bases.IsPlace(entry[3]))
        {
            return null;
        }

        string id = Js.As<string>(entry[0]);
        double x = Js.As<double>(entry[2]), y = Js.As<double>(entry[3]);
        // One of the world's own, moved: the same but for its place
        Table<string, Piece>? built = _built.Get(mapId);
        Piece? before = built == null ? null : built.Get(id);
        if (before != null)
        {
            Piece moved = Js.Copy(before);
            moved.X = x;
            moved.Y = y;
            return moved;
        }

        return PieceMaker.Make(id, key, x, y, item.FootprintWidth, item.FootprintHeight, Depth(item.PlacementLayer), item.BlocksMovement);
    }

    private Rows<Piece> AllDrawn(string mapId, object? put)
    {
        Rows<Piece> drawn = new Rows<Piece>();
        if (!Js.IsArray(put))
        {
            return drawn;
        }

        Rows<object?> entries = Js.As<Rows<object?>>(put);
        for (int i = 0; i < entries.Count; i++)
        {
            Piece? piece = Drawn(mapId, entries[i]);
            if (piece != null)
            {
                drawn.Add(piece);
            }
        }

        return drawn;
    }

    private static BuildResult? Result(string map, Rows<string> removed, Rows<Piece> decorations)
    {
        if (removed.Count == 0 && decorations.Count == 0)
        {
            return null;
        }

        BuildResult result = new BuildResult();
        result.MapId = map;
        result.RemovedObjectIds = removed;
        result.Decorations = decorations;
        return result;
    }

    /// <summary>A change made by somebody, { map, put, gone } as the live server says it: what to hand the engine, or null when there is nothing to.</summary>
    public BuildResult? Change(object? change)
    {
        string? map = change == null ? null : Js.Field<string>(change, "map");
        Table<string, Piece>? pieces = map == null ? null : _shown.Get(map);
        if (change == null || map == null || pieces == null)
        {
            return null;
        }

        object? gone = Js.Field<object>(change, "gone");
        Rows<string> removed = Js.IsArray(gone) ? Js.As<Rows<string>>(gone).Where(id => pieces.Drop(id)) : new Rows<string>();
        Rows<Piece> decorations = AllDrawn(map, Js.Field<object>(change, "put"));
        for (int i = 0; i < decorations.Count; i++)
        {
            pieces.Set(decorations[i].Id, decorations[i]);
        }

        return Result(map, removed, decorations);
    }

    /// <summary>
    /// All that was changed since the world was built, { map id: { put, gone } }: a
    /// list of what to hand the engine. Whatever is shown, this makes it right: a
    /// connection that comes back has missed what was changed meanwhile.
    /// </summary>
    public Rows<BuildResult> All(object? maps)
    {
        Rows<BuildResult> results = new Rows<BuildResult>();
        Rows<string> ids = _shown.Keys();
        for (int i = 0; i < ids.Count; i++)
        {
            string map = ids[i];
            Table<string, Piece> pieces = _shown.Get(map) ?? new Table<string, Piece>();
            object? told = maps == null ? null : Js.Field<object>(maps, map);
            Table<string, Piece> wanted = Wanted(map, told);
            Rows<string> removed = pieces.Keys().Where(id => !wanted.Has(id));
            Rows<Piece> decorations = wanted.Values().Where(piece => !IsShown(pieces.Get(piece.Id), piece));
            _shown.Set(map, wanted);
            BuildResult? result = Result(map, removed, decorations);
            if (result != null)
            {
                results.Add(result);
            }
        }

        return results;
    }

    private Table<string, Piece> Wanted(string map, object? told)
    {
        Table<string, Piece> wanted = new Table<string, Piece>(_built.Get(map) ?? new Table<string, Piece>());
        if (told == null)
        {
            return wanted;
        }

        object? gone = Js.Field<object>(told, "gone");
        Rows<string> ids = Js.IsArray(gone) ? Js.As<Rows<string>>(gone) : new Rows<string>();
        for (int i = 0; i < ids.Count; i++)
        {
            wanted.Drop(ids[i]);
        }

        Rows<Piece> put = AllDrawn(map, Js.Field<object>(told, "put"));
        for (int i = 0; i < put.Count; i++)
        {
            wanted.Set(put[i].Id, put[i]);
        }

        return wanted;
    }

    private static bool IsShown(Piece? now, Piece piece)
    {
        return now != null && now.DefinitionKey == piece.DefinitionKey && now.X == piece.X && now.Y == piece.Y;
    }

    /// <summary>Whether that is a piece of furniture on that map, and not its ground, a wall or a house.</summary>
    public bool Has(string map, string id)
    {
        Table<string, Piece>? pieces = _shown.Get(map);
        return pieces != null && pieces.Has(id);
    }

    /// <summary>That piece as it is shown now, or null: another object once it was moved.</summary>
    public Piece? PieceOf(string map, string id)
    {
        Table<string, Piece>? pieces = _shown.Get(map);
        return pieces == null ? null : pieces.Get(id);
    }

    /// <summary>All of a map, as they are shown now.</summary>
    public Rows<Piece> Of(string map)
    {
        Table<string, Piece>? pieces = _shown.Get(map);
        return pieces == null ? new Rows<Piece>() : pieces.Values();
    }

    /// <summary>How many pieces a map shows.</summary>
    public int Count(string map)
    {
        Table<string, Piece>? pieces = _shown.Get(map);
        return pieces == null ? 0 : pieces.Count;
    }
}
