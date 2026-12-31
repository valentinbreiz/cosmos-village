using System;
using System.Threading.Tasks;
using Transpose;

namespace Village;

/// <summary>
/// The building tools of engine/village.js: what is under the pointer, whether
/// what one holds fits there, and the strokes of the ground and of walls. The
/// brushes of Valour are left out: the page never gives one, so a stroke is
/// always one tile wide.
/// </summary>
public sealed partial class Engine
{
    /// <summary>The depth of a painted ground.</summary>
    private const double PaintedGround = -100;
    /// <summary>How long the same tile is not sent again (ms): a click comes twice from some pointers.</summary>
    private const double SameSubmitMs = 350;

    private static bool IsStrokeBuildTool(string tool) => tool == "Paint" || tool == "Walls";

    // --- a click ---

    private async Task SubmitBuildSelection(Map map, double tileX, double tileY)
    {
        BuildState build = _build;
        if (build.Tool == "Pan")
        {
            return;
        }

        bool strokes = IsStrokeBuildTool(build.Tool);
        Spot at = Bases.HeldAt(build, strokes, tileX, tileY) ?? Houses.HousePlace(map, build.Definition, Math.Floor(tileX), Math.Floor(tileY));
        if (build.Tool == "Move" && build.MovingObject == null)
        {
            PickUp(map, at);
            return;
        }

        Piece? piece = build.Tool == "Erase" ? FindBuildObjectAt(map, at.X, at.Y) : null;
        Furnishing? definition = build.Definition;
        double targetX = at.X, targetY = at.Y;
        bool valid;
        if (piece != null)
        {
            targetX = piece.X;
            targetY = piece.Y;
            valid = IsEditableObject(map, piece);
        }
        else
        {
            valid = build.Tool != "Erase" && definition != null
                && IsValidBuildPlacement(map, targetX, targetY, AcrossOf(definition, strokes), DownOf(definition, strokes));
        }

        if (!valid)
        {
            return;
        }

        string submitKey = Js.Text(targetX) + "," + Js.Text(targetY) + "," + (piece == null ? "" : piece.Id) + "," + build.Tool;
        double now = Js.Now();
        if (build.Submitting || (submitKey == build.LastSubmitKey && now - build.LastSubmitAt <= SameSubmitMs))
        {
            return;
        }

        build.LastSubmitKey = submitKey;
        build.LastSubmitAt = now;
        build.Submitting = true;
        string? objectId = piece != null ? piece.Id : IdOf(build.MovingObject);
        await AskPage("OnBuildTileSelected", () => _host.OnBuildTileSelected(targetX, targetY, objectId));
        build.Submitting = false;
    }

    /// <summary>The tool that moves takes the piece under the pointer in hand, when one may and the catalog knows it.</summary>
    private void PickUp(Map map, Spot at)
    {
        Piece? selected = FindBuildObjectAt(map, at.X, at.Y);
        if (selected == null || selected.ZIndex <= PaintedGround)
        {
            return;
        }

        Furnishing? definition = InCatalog(selected.DefinitionKey);
        if (definition == null || !IsEditableObject(map, selected))
        {
            return;
        }

        _build.MovingObject = selected;
        _build.Definition = definition;
        Draw();
    }

    /// <summary>What the catalog says of that key, or null.</summary>
    private Furnishing? InCatalog(string? key)
    {
        Rows<Furnishing>? catalog = _scene.BuildCatalog;
        for (int i = 0; catalog != null && i < catalog.Count; i++)
        {
            if (catalog[i].Key == key)
            {
                return catalog[i];
            }
        }

        return null;
    }

    private static string? IdOf(Piece? piece) => piece == null ? null : piece.Id;

    private static double AcrossOf(Furnishing? definition, bool strokes) => strokes || definition == null ? 1 : definition.FootprintWidth ?? 1;

    private static double DownOf(Furnishing? definition, bool strokes) => strokes || definition == null ? 1 : definition.FootprintHeight ?? 1;

    /// <summary>
    /// invokeDotNet() of the JavaScript, for what the page takes its time over:
    /// the page is asked at once, and whoever waits goes on in a later turn, never
    /// in this one. A page that fails does not stop the engine: it is said on the
    /// console, and this never throws.
    /// </summary>
    private async Task AskPage(string name, Func<Task> call)
    {
        if (_destroyed)
        {
            return;
        }

        try
        {
            await call();
        }
        catch (Exception error)
        {
            if (!_destroyed)
            {
                Js.Warn("Village " + name + " failed", error);
            }
        }
    }

    // --- a stroke ---

    /// <summary>A tile as a key: "x,y".</summary>
    private static string CellKey(double x, double y) => Js.Text(x) + "," + Js.Text(y);

    private void AddBuildStrokeCell(Map map, double tileX, double tileY)
    {
        BuildState build = _build;
        if (build.Stroke == null || (build.Tool == "Paint" && build.Definition == null) || (build.Tool == "Walls" && build.WallSet == null))
        {
            return;
        }

        if (IsValidBuildPlacement(map, tileX, tileY, 1, 1))
        {
            build.Stroke.Cells.Set(CellKey(tileX, tileY), Spot.Of(tileX, tileY));
        }
    }

    private void ReplaceBuildStrokeArea(Map map, Spot start, Spot end)
    {
        if (_build.Stroke == null || start == null || end == null)
        {
            return;
        }

        _build.Stroke.Cells.Clear();
        double minX = Math.Max(0, Math.Min(start.X, end.X));
        double maxX = Math.Min(map.Width - 1, Math.Max(start.X, end.X));
        double minY = Math.Max(0, Math.Min(start.Y, end.Y));
        double maxY = Math.Min(map.Height - 1, Math.Max(start.Y, end.Y));
        Rows<Spot> cells = Walls.BuildRectangleCells(Spot.Of(minX, minY), Spot.Of(maxX, maxY), _build.Tool == "Walls");
        for (int i = 0; i < cells.Count; i++)
        {
            AddBuildStrokeCell(map, cells[i].X, cells[i].Y);
        }
    }

    /// <summary>Every tile from one to the other: the pointer leaves some out when it goes fast.</summary>
    private void AddBuildStrokeLine(Map map, Spot? start, Spot end)
    {
        if (start == null)
        {
            AddBuildStrokeCell(map, end.X, end.Y);
            return;
        }

        double x = start.X;
        double y = start.Y;
        double dx = Math.Abs(end.X - start.X);
        double dy = Math.Abs(end.Y - start.Y);
        double stepX = start.X < end.X ? 1.0 : -1.0;
        double stepY = start.Y < end.Y ? 1.0 : -1.0;
        double error = dx - dy;

        while (true)
        {
            AddBuildStrokeCell(map, x, y);
            if (x == end.X && y == end.Y)
            {
                break;
            }

            double twiceError = error * 2;
            if (twiceError > -dy)
            {
                error -= dy;
                x += stepX;
            }

            if (twiceError < dx)
            {
                error += dx;
                y += stepY;
            }
        }
    }

    private async Task SubmitBuildStroke(Stroke stroke)
    {
        BuildState build = _build;
        Rows<Spot> cells = stroke.Cells.Values();
        if (cells.Count == 0 || build.Submitting)
        {
            return;
        }

        bool isWallStroke = build.Tool == "Walls";
        double? optimisticToken = isWallStroke ? null : stroke.OptimisticToken ?? ApplyOptimisticTerrainStroke(stroke);
        build.Submitting = true;
        if (isWallStroke)
        {
            await AskPage("OnBuildWallStrokeSelected", () => _host.OnBuildWallStrokeSelected(cells, stroke.SelectionKey));
        }
        else
        {
            await AskPage("OnBuildTerrainStrokeSelected", () => _host.OnBuildTerrainStrokeSelected(cells, stroke.SelectionKey));
        }

        // Kept, it came back with the ground of the map. If not, it is not there
        build.Submitting = false;
        if (optimisticToken != null && build.OptimisticRollback != null && build.OptimisticRollback.Token == optimisticToken)
        {
            RestoreOptimisticTerrain();
            Draw();
        }
    }

    // --- a stroke of the ground, shown before the server said yes ---

    /// <summary>
    /// Lays a stroke on the map as it will be once kept, the tiles beside it
    /// that meet it too. What tells it from another, to take it back, or null
    /// when there is nothing to show.
    /// </summary>
    private double? ApplyOptimisticTerrainStroke(Stroke stroke)
    {
        Map? map = GetCurrentMap();
        Tileset? tileset = map != null && Js.Truthy(map.TilesetKey) ? _tilesets.Get(map.TilesetKey) : null;
        if (map == null || tileset == null || tileset.TerrainIndex == null || !tileset.TerrainIndex.Has(stroke.SelectionKey))
        {
            return null;
        }

        Rows<Spot> cells = stroke.Cells.Values();
        if (cells.Count == 0)
        {
            return null;
        }

        Rollback? rollback = _build.OptimisticRollback;
        if (rollback != null && rollback.MapId != map.Id)
        {
            RestoreOptimisticTerrain();
            rollback = null;
        }

        if (rollback == null)
        {
            rollback = GroundBefore(map, tileset);
            _build.OptimisticRollback = rollback;
        }

        Rows<Piece> ground = map.GroundTiles ?? new Rows<Piece>();
        map.GroundTiles = ground;

        Rows<Spot> newCells = new Rows<Spot>();
        for (int i = 0; i < cells.Count; i++)
        {
            Spot cell = cells[i];
            string key = CellKey(cell.X, cell.Y);
            if (rollback.PaintedCells.Has(key))
            {
                continue;
            }

            rollback.PaintedCells.Add(key);
            rollback.TerrainGrid[Js.Int((cell.Y * map.Width) + cell.X)] = stroke.SelectionKey;
            newCells.Add(cell);
        }

        if (newCells.Count == 0)
        {
            return rollback.Token;
        }

        Table<string, Spot> affected = Around(map, newCells);
        Table<string, Piece> byPosition = GroundByPosition(map);
        Rows<string> keys = affected.Keys();
        for (int i = 0; i < keys.Count; i++)
        {
            ShowTerrain(map, tileset, rollback, ground, byPosition, keys[i], Js.As<Spot>(affected.Get(keys[i])));
        }

        DropGround();
        Draw();
        return rollback.Token;
    }

    /// <summary>The ground as it is now, to go back to, and which terrain each of its tiles is of.</summary>
    private Rollback GroundBefore(Map map, Tileset tileset)
    {
        Rows<Piece> original = map.GroundTiles == null ? new Rows<Piece>() : map.GroundTiles.Map(item => Js.Copy(item));
        Rows<string> terrainGrid = new Rows<string>(Js.Int(map.Width * map.Height)).Fill(map.MapKind == "Outdoor" ? "grass" : "");
        Group<string> known = new Group<string>();
        for (int i = 0; i < original.Count; i++)
        {
            Piece item = original[i];
            if (item.ZIndex > PaintedGround || item.X < 0 || item.Y < 0 || item.X >= map.Width || item.Y >= map.Height)
            {
                continue;
            }

            string key = CellKey(item.X, item.Y);
            if (known.Has(key))
            {
                continue;
            }

            known.Add(key);
            // One set by hand, under the painted ones, is of no terrain
            TileDefinition? definition = item.ZIndex == PaintedGround ? tileset.Definitions.Get(item.DefinitionKey) : null;
            terrainGrid[Js.Int((item.Y * map.Width) + item.X)] = definition == null ? "" : definition.TerrainKey ?? "";
        }

        Rollback rollback = new Rollback();
        rollback.Token = _build.NextOptimisticId++;
        rollback.MapId = map.Id;
        rollback.GroundTiles = original;
        rollback.TerrainGrid = terrainGrid;
        return rollback;
    }

    /// <summary>The painted tiles of a map by their place: of several, the lowest.</summary>
    private static Table<string, Piece> GroundByPosition(Map map)
    {
        Table<string, Piece> byPosition = new Table<string, Piece>();
        Rows<Piece> ground = GroundInOrder(map);
        for (int i = 0; i < ground.Count; i++)
        {
            Piece item = ground[i];
            if (item.ZIndex > PaintedGround)
            {
                continue;
            }

            string key = CellKey(item.X, item.Y);
            if (!byPosition.Has(key))
            {
                byPosition.Set(key, item);
            }
        }

        return byPosition;
    }

    /// <summary>Those tiles and the eight around each, on the map.</summary>
    private static Table<string, Spot> Around(Map map, Rows<Spot> cells)
    {
        Table<string, Spot> around = new Table<string, Spot>();
        for (int i = 0; i < cells.Count; i++)
        {
            Spot cell = cells[i];
            double right = Math.Min(map.Width - 1, cell.X + 1), bottom = Math.Min(map.Height - 1, cell.Y + 1);
            for (double y = Math.Max(0, cell.Y - 1); y <= bottom; y++)
            {
                for (double x = Math.Max(0, cell.X - 1); x <= right; x++)
                {
                    around.Set(CellKey(x, y), Spot.Of(x, y));
                }
            }
        }

        return around;
    }

    /// <summary>Gives one tile the picture it has among its neighbours. One that was not painted and has no tile stays without.</summary>
    private void ShowTerrain(Map map, Tileset tileset, Rollback rollback, Rows<Piece> ground, Table<string, Piece> byPosition, string key, Spot position)
    {
        bool isTarget = rollback.PaintedCells.Has(key);
        Piece? item = byPosition.Get(key);
        if (!isTarget && item == null)
        {
            return;
        }

        TileDefinition? resolved = Tiles.ResolveTerrainCell(rollback.TerrainGrid, map.Width, map.Height, position.X, position.Y, tileset.TerrainIndex);
        if (resolved == null)
        {
            return;
        }

        if (item == null)
        {
            item = new Piece
            {
                Id = "optimistic-terrain-" + Js.Text(_build.NextOptimisticId++),
                Kind = resolved.Key,
                DefinitionKey = resolved.Key,
                X = position.X,
                Y = position.Y,
                Width = 1,
                Height = 1,
                ZIndex = PaintedGround,
                BlocksMovement = false,
                Rotation = 0,
                OwnerMemberId = _scene.LocalMemberId,
                IsOwnedByLocalMember = true,
            };
            ground.Add(item);
            byPosition.Set(key, item);
        }
        else
        {
            item.Kind = resolved.Key;
            item.DefinitionKey = resolved.Key;
        }

        if (isTarget)
        {
            item.ZIndex = PaintedGround;
            item.BlocksMovement = false;
            item.OwnerMemberId = _scene.LocalMemberId;
            item.IsOwnedByLocalMember = true;
        }
    }

    /// <summary>Puts the ground back as it was before the strokes that were shown.</summary>
    private void RestoreOptimisticTerrain()
    {
        Rollback? rollback = _build.OptimisticRollback;
        if (rollback == null)
        {
            return;
        }

        Map? map = _scene.Maps.Find(item => item.Id == rollback.MapId);
        if (map != null)
        {
            map.GroundTiles = rollback.GroundTiles;
            _collisionByMap.Drop(map.Id);
        }

        _build.OptimisticRollback = null;
        DropGround();
    }

    // --- the pointer ---

    private void UpdateBuildHover(PointerEvent pointer)
    {
        Bounds rect = EnginePage.BoundsOf(_canvas);
        double px = TilePixelSize();
        HoverOver((pointer.ClientX - rect.Left + _renderCameraX) / px, (pointer.ClientY - rect.Top + _renderCameraY) / px);
    }

    /// <summary>One points there, in tiles.</summary>
    private void HoverOver(double x, double y)
    {
        Spot at = Bases.HeldAt(_build, IsStrokeBuildTool(_build.Tool), x, y)
            ?? Houses.HousePlace(Js.As<Map>(GetCurrentMap()), _build.Definition, Math.Floor(x), Math.Floor(y));
        _build.HoverX = at.X;
        _build.HoverY = at.Y;
        Draw();
    }

    // --- whether it fits ---

    /// <summary>
    /// Whether what one holds may go there, as far as the page knows. The
    /// village's own rules come first: Bases.PieceFits says nothing of Paint and
    /// Erase alone, so FitsByTiles, which is Valour's, is only there for a tool
    /// it would not know.
    /// </summary>
    private bool IsValidBuildPlacement(Map map, double x, double y, double width, double height)
    {
        BuildState build = _build;
        if (!Paint.PaintFits(map, build.Tool, x, y))
        {
            return false;
        }

        Rows<Person> others = _remotes.Values();
        bool? house = Houses.HouseFits(map, build.Definition, x, y, others);
        if (house != null)
        {
            return house == true;
        }

        Rows<Person> people = others.Copy();
        Person? local = _localPlayerByMap.Get(map.Id);
        if (local != null)
        {
            people.Add(local);
        }

        bool? fits = Bases.PieceFits(map, build, x, y, width, height, people, box => IsEditableBuildBounds(map, box.X, box.Y, box.Width, box.Height));
        if (fits != null)
        {
            return fits == true;
        }

        if (!IsEditableBuildBounds(map, x, y, width, height) || IsOnPlotForSale(map, x, y, width, height))
        {
            return false;
        }

        return build.Tool == "Paint" || build.Tool == "Erase" || FitsByTiles(map, x, y, width, height, people);
    }

    private static bool IsOnPlotForSale(Map map, double x, double y, double width, double height)
    {
        Rows<Plot>? plots = map.Plots;
        for (int i = 0; plots != null && i < plots.Count; i++)
        {
            Plot plot = plots[i];
            if (plot.ForSale && RectanglesOverlap(x, y, width, height, plot.X, plot.Y, plot.Width, plot.Height))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The end of isValidBuildPlacement: a piece or a wall by whole tiles, for when Bases.PieceFits says nothing.</summary>
    private bool FitsByTiles(Map map, double x, double y, double width, double height, Rows<Person> people)
    {
        BuildState build = _build;
        if (x < 0 || y < 0 || x + width > map.Width || y + height > map.Height)
        {
            return false;
        }

        if (RectanglesOverlap(x, y, width, height, map.SpawnTile == null ? -1.0 : map.SpawnTile.X, map.SpawnTile == null ? -1.0 : map.SpawnTile.Y, 1, 1))
        {
            return false;
        }

        for (int i = 0; map.Buildings != null && i < map.Buildings.Count; i++)
        {
            Building item = map.Buildings[i];
            if (RectanglesOverlap(x, y, width, height, item.X, item.Y, item.Width, item.Height))
            {
                return false;
            }
        }

        bool walls = build.Tool == "Walls";
        string? layer = build.Definition == null ? null : build.Definition.PlacementLayer;
        if (walls || (layer != "Floor" && layer != "Surface" && build.Definition != null && build.Definition.BlocksMovement))
        {
            for (int i = 0; i < people.Count; i++)
            {
                if (RectanglesOverlap(x, y, width, height, people[i].TileX, people[i].TileY, 1, 1))
                {
                    return false;
                }
            }
        }

        string? movingId = IdOf(build.MovingObject);
        if (!walls && layer == "Floor")
        {
            for (int i = 0; map.GroundTiles != null && i < map.GroundTiles.Count; i++)
            {
                Piece item = map.GroundTiles[i];
                if (item.ZIndex == -10.0 && item.Id != movingId && RectanglesOverlap(x, y, width, height, item.X, item.Y, item.Width, item.Height))
                {
                    return false;
                }
            }

            return true;
        }

        bool supported = layer != "Surface";
        for (int i = 0; map.Decorations != null && i < map.Decorations.Count; i++)
        {
            Piece item = map.Decorations[i];
            if (item.Id == movingId || !RectanglesOverlap(x, y, width, height, item.X, item.Y, item.Width, item.Height)
                || (walls && Walls.ParseKey(item.DefinitionKey) != null))
            {
                continue;
            }

            Furnishing? under = InCatalog(item.DefinitionKey);
            if (layer == "Surface" && item.ZIndex == 0 && under != null && under.SupportsItems
                && x >= item.X && y >= item.Y && x + width <= item.X + item.Width && y + height <= item.Y + item.Height)
            {
                supported = true;
                continue;
            }

            return false;
        }

        return supported;
    }

    private static bool IsEditableBuildBounds(Map map, double x, double y, double width, double height)
    {
        Rows<Plot>? plots = map.Plots;
        if (map.CanEdit)
        {
            if (x < 0 || y < 0 || x + width > map.Width || y + height > map.Height)
            {
                return false;
            }

            for (int i = 0; plots != null && i < plots.Count; i++)
            {
                Plot plot = plots[i];
                if (plot.Kept == true && RectanglesOverlap(x, y, width, height, plot.X, plot.Y, plot.Width, plot.Height))
                {
                    return false;
                }
            }

            return true;
        }

        for (int i = 0; plots != null && i < plots.Count; i++)
        {
            Plot plot = plots[i];
            if (plot.CanEdit && x >= plot.X && y >= plot.Y && x + width <= plot.X + plot.Width && y + height <= plot.Y + plot.Height)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether all that a piece or a building stands on is where one may furnish.</summary>
    private static bool IsEditableObject(Map map, Piece piece)
    {
        Rows<Box> boxes = Bases.BasesOf(piece);
        for (int i = 0; i < boxes.Count; i++)
        {
            Box box = boxes[i];
            if (!IsEditableBuildBounds(map, box.X, box.Y, box.Width, box.Height))
            {
                return false;
            }
        }

        return true;
    }

    private static bool RectanglesOverlap(double ax, double ay, double aw, double ah, double bx, double by, double bw, double bh)
    {
        return ax < bx + bw && ax + aw > bx && ay < by + bh && ay + ah > by;
    }

    // --- what is under the pointer ---

    /// <summary>
    /// What is at that place: a building, a piece, or a tile of the ground. What a
    /// piece stands on comes before what its picture covers. A building is given as
    /// a Piece: it has no DefinitionKey and no ZIndex.
    /// </summary>
    private Piece? FindBuildObjectAt(Map map, double tileX, double tileY)
    {
        // The last one is drawn over the others
        Rows<Building> buildings = map.Buildings ?? new Rows<Building>();
        for (int i = 1; i <= buildings.Count; i++)
        {
            Building building = buildings[Js.Int(buildings.Count - i)];
            Sprite? sprite = ResolveSprite(map, building.SpriteKey);
            Box bounds = sprite != null
                ? Tiles.GetBottomAnchoredSpriteBounds(building.X, building.Y, building.Height, sprite.TilesWide, sprite.TilesHigh)
                : building;
            if (RectContains(bounds, tileX, tileY))
            {
                return Js.As<Piece>(building);
            }
        }

        return Foremost(map.Decorations, item => IsOnBaseOf(item, tileX, tileY), item => GetDecorationDepth(item, map))
            ?? Foremost(map.Decorations, item => IsOnPictureOf(map, item, tileX, tileY), item => GetDecorationDepth(item, map))
            ?? Foremost(map.GroundTiles, item => RectContains(item, tileX, tileY), item => item.ZIndex);
    }

    /// <summary>
    /// Of those it is about, the one in front of the others, the first of them where two are as far. The JavaScript puts
    /// all of them in order first: here at each picture, and a 3DS shows half as many for it.
    /// </summary>
    private static Piece? Foremost(Rows<Piece>? pieces, Func<Piece, bool> isIt, Func<Piece, double> depthOf)
    {
        Piece? best = null;
        double most = 0;
        for (int i = 0; pieces != null && i < pieces.Count; i++)
        {
            if (isIt(pieces[i]))
            {
                double depth = depthOf(pieces[i]);
                if (best == null || depth > most)
                {
                    best = pieces[i];
                    most = depth;
                }
            }
        }

        return best;
    }

    private static bool IsOnBaseOf(Piece item, double x, double y)
    {
        Rows<Box> boxes = Bases.BasesOf(item);
        for (int i = 0; i < boxes.Count; i++)
        {
            if (RectContains(boxes[i], x, y))
            {
                return true;
            }
        }

        return false;
    }

    private bool IsOnPictureOf(Map map, Piece item, double x, double y)
    {
        Sprite? sprite = ResolveSprite(map, item.DefinitionKey);
        return RectContains(sprite != null ? GetDecorationSpriteBounds(item, sprite, map) : item, x, y);
    }
}
