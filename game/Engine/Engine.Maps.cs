using System;
using System.Threading.Tasks;
using Transpose;
using Transpose.Core;

namespace Village;

/// <summary>The maps: their tilesets and pictures, what blocks on them, the doors between them.</summary>
public sealed partial class Engine
{
    /// <summary>What one row of quarters of a tile adds to a key: see TileKey.</summary>
    private const double RowOfKeys = 67108864;

    private Map? GetCurrentMap()
    {
        return MapOf(_currentMapId);
    }

    private Map? MapOf(string? mapId)
    {
        Rows<Map> maps = _scene.Maps;
        for (int i = 0; i < maps.Count; i++)
        {
            if (maps[i].Id == mapId)
            {
                return maps[i];
            }
        }

        return null;
    }

    // --- the pictures ---

    private Texture? LoadTexture(string? url, Action? onLoaded = null)
    {
        return Tiles.LoadTexture(_textureCache, url, onLoaded);
    }

    /// <summary>That picture of the village once it is there: the very one the maps are drawn with, asked for once.</summary>
    public void WhenPicture(string address, Action<Photo> then)
    {
        Texture? texture = null;
        texture = LoadTexture(address, () =>
        {
            if (texture != null && texture.Loaded && texture.Image != null)
            {
                then(texture.Image);
            }
        });
    }

    private void PrimeMapTextures()
    {
        for (int i = 0; i < _scene.Maps.Count; i++)
        {
            Map map = _scene.Maps[i];
            if (Js.Truthy(map.BaseTileTextureUrl))
            {
                LoadTexture(map.BaseTileTextureUrl);
            }

            Rows<Piece> decorations = map.Decorations ?? new Rows<Piece>();
            for (int n = 0; n < decorations.Count; n++)
            {
                if (Js.Truthy(decorations[n].TextureUrl))
                {
                    LoadTexture(decorations[n].TextureUrl);
                }
            }
        }

        for (int i = 0; i < _scene.Characters.Count; i++)
        {
            if (Js.Truthy(_scene.Characters[i].AvatarUrl))
            {
                LoadTexture(_scene.Characters[i].AvatarUrl);
            }
        }
    }

    /// <summary>
    /// Loads the definitions of each tileset the scene names. One that is not
    /// there is no error: every picture of it falls back to a plain shape.
    /// </summary>
    private async Task LoadTilesetsForScene()
    {
        _wallSets.Clear();
        Rows<WallSet> rawWallSets = _scene.BuildWallSets ?? new Rows<WallSet>();
        for (int i = 0; i < rawWallSets.Count; i++)
        {
            KnowWallSet(rawWallSets[i]);
        }

        Group<string> keys = new Group<string>();
        for (int i = 0; i < _scene.Maps.Count; i++)
        {
            if (Js.Truthy(_scene.Maps[i].TilesetKey))
            {
                keys.Add(_scene.Maps[i].TilesetKey);
            }
        }

        Rows<string> names = keys.Items();
        for (int i = 0; i < names.Count; i++)
        {
            if (_tilesets.Has(names[i]))
            {
                continue;
            }

            // Taken before the wait, or it could be fetched twice
            _tilesets.Set(names[i], new Tileset());
            await LoadTileset(names[i]);
            if (_destroyed)
            {
                return;
            }
        }
    }

    private void KnowWallSet(WallSet? raw)
    {
        if (raw == null || !Js.Truthy(raw.Key))
        {
            return;
        }

        WallSet wallSet = Js.Copy(raw);
        wallSet.TileSize = Math.Max(1, Js.NumberOr(raw.TileSize, 16));
        wallSet.Columns = Math.Max(1, Js.NumberOr(raw.Columns, 8));
        wallSet.Rows = Math.Max(1, Js.NumberOr(raw.Rows, 7));
        wallSet.OriginX = Math.Max(0, Js.NumberOr(raw.OriginX, 0));
        wallSet.OriginY = Math.Max(0, Js.NumberOr(raw.OriginY, 0));
        _wallSets.Set(raw.Key, wallSet);
        if (Js.Truthy(wallSet.ImageUrl))
        {
            LoadTexture(wallSet.ImageUrl, () => Draw());
        }
    }

    private async Task LoadTileset(string key)
    {
        try
        {
            Reply response = await EnginePage.FetchTileset(key).ToTask();
            if (!response.Ok)
            {
                return;
            }

            TilesetFile parsed = await response.Json().ToTask();
            string? image = Js.Truthy(parsed.Image) ? EnginePage.AddressOf(Js.As<string>(parsed.Image)) : null;
            if (_destroyed)
            {
                return;
            }

            if (!Tiles.IsCanonicalManifest(parsed))
            {
                Js.Error("Tileset " + key + " is not a supported canonical Valour tileset.");
                return;
            }

            Rows<TileDefinition> definitions = Tiles.NormalizeTileDefinitions(parsed.Definitions);
            Tileset tileset = new Tileset();
            tileset.Definitions = Tiles.CreateDefinitionMap(definitions);
            tileset.TerrainIndex = Tiles.BuildTerrainIndex(Tiles.NormalizeTerrainDefinitions(parsed.Terrains), definitions);
            tileset.ImageUrl = image;
            tileset.Frames = parsed.Frames;
            tileset.Sway = parsed.Sway;
            tileset.Lamps = parsed.Lamps;
            tileset.Panes = parsed.Panes;
            tileset.TileSize = parsed.TileSize > 0 ? parsed.TileSize : 16;
            _tilesets.Set(key, tileset);
            // Whatever was worked out while the file was on its way did without it
            _collisionByMap.Clear();
            _staticLayer = null;
            if (image != null)
            {
                LoadTexture(image, () => Draw());
            }

            Draw();
        }
        catch (Exception)
        {
            // The empty tileset stays in its place: plain shapes stand in
        }
    }

    /// <summary>The picture of that key on its sheet, or null when there is none or its sheet is not there yet.</summary>
    private Sprite? ResolveSprite(Map map, string? key)
    {
        WallKey? wall = Walls.ParseKey(key);
        if (wall != null)
        {
            WallSet? wallSet = _wallSets.Get(wall.WallSetKey);
            if (wallSet == null || !Js.Truthy(wallSet.ImageUrl))
            {
                return null;
            }

            Texture? sheet = LoadTexture(wallSet.ImageUrl);
            if (sheet == null || !sheet.Loaded)
            {
                return null;
            }

            double side = wallSet.TileSize, frame = wall.Frame;
            return new Sprite(Js.As<Photo>(sheet.Image),
                wallSet.OriginX + (frame % wallSet.Columns * side),
                wallSet.OriginY + (Math.Floor(frame / wallSet.Columns) * side),
                side, side, 1, 1);
        }

        TileDefinition? definition = ResolveDefinition(map, key);
        if (definition == null)
        {
            return null;
        }

        Tileset tileset = Js.As<Tileset>(_tilesets.Get(map.TilesetKey));
        if (!Js.Truthy(tileset.ImageUrl))
        {
            return null;
        }

        Texture? texture = LoadTexture(tileset.ImageUrl);
        if (texture == null || !texture.Loaded)
        {
            return null;
        }

        double size = tileset.TileSize, wide = Math.Max(1, definition.Width), high = Math.Max(1, definition.Height);
        return new Sprite(Js.As<Photo>(texture.Image), definition.X * size, definition.Y * size, wide * size, high * size, wide, high);
    }

    private TileDefinition? ResolveDefinition(Map map, string? key)
    {
        if (!Js.Truthy(key) || map == null || !Js.Truthy(map.TilesetKey))
        {
            return null;
        }

        Tileset? tileset = _tilesets.Get(map.TilesetKey);
        return tileset == null ? null : tileset.Definitions.Get(Js.As<string>(key));
    }

    // --- what blocks ---

    /// <summary>Whether a member may stand there: nothing that blocks is under their feet.</summary>
    private bool IsWalkableTile(Map map, double tileX, double tileY)
    {
        Box feet = Bases.FeetAt(tileX, tileY);
        Marks blocked = GetCollisionSet(map);
        if (feet.X < 0 || feet.Y < 0 || feet.X + feet.Width > map.Width || feet.Y + feet.Height > map.Height)
        {
            return false;
        }

        double bottom = (feet.Y + feet.Height) * 4, right = (feet.X + feet.Width) * 4;
        for (double y = feet.Y * 4; y < bottom; y++)
        {
            for (double x = feet.X * 4; x < right; x++)
            {
                if (blocked.Has(TileKey(x, y)))
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>For a console, that has a tenth of a second for it while a place opens and none at the first step.</summary>
    public void KnowBlocked()
    {
        Map? map = GetCurrentMap();
        if (map != null)
        {
            GetCollisionSet(map);
        }
    }

    /// <summary>
    /// The quarters of a tile of a map that nobody walks on. It is worked out of
    /// what stands there (furniture, buildings, what the map declares), not of
    /// a list somebody would have to keep right by hand.
    /// </summary>
    private Marks GetCollisionSet(Map map)
    {
        Marks? cached = _collisionByMap.Get(map.Id);
        if (cached != null)
        {
            return cached;
        }

        Marks blocked = new Marks();
        AddRects(blocked, map.BlockedTiles);

        Rows<Piece> decorations = map.Decorations ?? new Rows<Piece>();
        for (int i = 0; i < decorations.Count; i++)
        {
            if (decorations[i].BlocksMovement)
            {
                AddDecoration(blocked, map, decorations[i]);
            }
        }

        Rows<Building> buildings = map.Buildings ?? new Rows<Building>();
        for (int i = 0; i < buildings.Count; i++)
        {
            AddRects(blocked, buildings[i].CollisionRects);
            Rows<Spot> entrances = GetBuildingEntrances(buildings[i]);
            for (int n = 0; n < entrances.Count; n++)
            {
                Free(blocked, entrances[n]);
            }
        }

        // A door wins over what it stands in, or nobody would ever go in
        Rows<Portal> portals = map.Portals ?? new Rows<Portal>();
        for (int i = 0; i < portals.Count; i++)
        {
            Free(blocked, portals[i]);
        }

        _collisionByMap.Set(map.Id, blocked);
        return blocked;
    }

    private void AddDecoration(Marks blocked, Map map, Piece decoration)
    {
        TileDefinition? definition = ResolveDefinition(map, decoration.DefinitionKey);
        if (decoration.DefinitionKey != null && Js.Starts(Js.Lower(decoration.DefinitionKey), "buildings."))
        {
            if (definition == null || definition.Collision == null)
            {
                AddRect(blocked, decoration);
                return;
            }

            Rows<Spot> cells = Tiles.GetBottomAnchoredCollisionCells(decoration.X, decoration.Y, decoration.Height, definition);
            for (int i = 0; i < cells.Count; i++)
            {
                if (RectContains(decoration, cells[i].X, cells[i].Y))
                {
                    AddRect(blocked, Box.Of(cells[i].X, cells[i].Y, 1, 1));
                }
            }

            return;
        }

        Rows<Box>? bases = Bases.BlockedBy(decoration);
        if (bases != null)
        {
            AddRects(blocked, bases);
        }
        else if (definition != null && definition.Collision != null && definition.Collision.Any(blocks => blocks))
        {
            Rows<Spot> cells = Tiles.GetBottomAnchoredCollisionCells(decoration.X, decoration.Y, decoration.Height, definition);
            for (int i = 0; i < cells.Count; i++)
            {
                AddRect(blocked, Box.Of(cells[i].X, cells[i].Y, 1, 1));
            }
        }
        else
        {
            AddRect(blocked, decoration);
        }
    }

    private static void AddRects(Marks blocked, Rows<Box>? rects)
    {
        if (rects == null)
        {
            return;
        }

        for (int i = 0; i < rects.Count; i++)
        {
            AddRect(blocked, rects[i]);
        }
    }

    private static void AddRect(Marks blocked, Box? rect)
    {
        if (rect == null)
        {
            return;
        }

        double bottom = (rect.Y + rect.Height) * 4, right = (rect.X + rect.Width) * 4;
        for (double y = rect.Y * 4; y < bottom; y++)
        {
            for (double x = rect.X * 4; x < right; x++)
            {
                blocked.Add(TileKey(x, y));
            }
        }
    }

    /// <summary>Clears the sixteen quarters of a tile.</summary>
    private static void Free(Marks blocked, Spot tile)
    {
        for (int n = 0; n < 16; n++)
        {
            blocked.Drop(TileKey((tile.X * 4) + (n % 4), (tile.Y * 4) + (n >> 2)));
        }
    }

    /// <summary>
    /// The text "x,y" of the JavaScript as one number, for a place in quarters
    /// of a tile. Two places never share one while x is within 2^25 of 0 and y
    /// too, on either side of it: x and a row of 2^26 fit exactly in the 53
    /// bits of a double. Places between two quarters have their own as well,
    /// down to 1/8192 of a quarter on a map of 1024 tiles.
    /// </summary>
    private static double TileKey(double x, double y)
    {
        return x + (y * RowOfKeys);
    }

    private static bool RectContains(Box rect, double x, double y)
    {
        return x >= rect.X && x < rect.X + rect.Width && y >= rect.Y && y < rect.Y + rect.Height;
    }

    // --- the doors ---

    private static Spot GetBuildingEntrance(Building building)
    {
        return building.EntranceTile ?? GetBuildingEntrances(building)[0];
    }

    /// <summary>The tiles one enters a building by. One that names none has its door in the middle of its foot.</summary>
    private static Rows<Spot> GetBuildingEntrances(Building building)
    {
        Rows<Spot>? entrances = building.EntranceTiles;
        if (entrances != null && Js.IsArray(entrances) && entrances.Count > 0)
        {
            return entrances;
        }

        return Rows.Of(building.EntranceTile ??
            Spot.Of(building.X + Math.Floor(building.Width / 2), building.Y + building.Height - 1));
    }

    /// <summary>The player is on another tile: is it a door?</summary>
    private async Task CheckPortalTransition()
    {
        Map? map = GetCurrentMap();
        Person? player = EnsureLocalPlayerPosition(_currentMapId);
        if (map == null || player == null)
        {
            return;
        }

        Spot on = Bases.TileAt(player.TileX, player.TileY);
        Building? entered = map.Buildings?.Find(building => Js.Truthy(building.InteriorMapId) &&
            GetBuildingEntrances(building).Any(entrance => entrance.X == on.X && entrance.Y == on.Y));
        Portal? portal = entered != null ? null : map.Portals?.Find(item => item.X == on.X && item.Y == on.Y);
        string? targetMapId = entered != null ? entered.InteriorMapId : portal?.TargetMapId;
        if (!Js.Truthy(targetMapId) || MapOf(targetMapId) == null)
        {
            return;
        }

        await TransitionToMap(Js.As<string>(targetMapId), portal != null ? Spot.Of(portal.TargetX, portal.TargetY) : null);
    }

    /// <summary>
    /// Takes the player to another map. The page is asked once they are there:
    /// when it says no they are put back, where they were.
    /// </summary>
    private async Task TransitionToMap(string mapId, Spot? destination)
    {
        if (_transitioning || _currentMapId == mapId)
        {
            return;
        }

        Map? targetMap = MapOf(mapId);
        if (targetMap == null)
        {
            return;
        }

        _transitioning = true;
        _keys.Clear();
        _touch.Direction = null;
        string previousMapId = Js.As<string>(_currentMapId);
        Person previousPlayer = Js.As<Person>(EnsureLocalPlayerPosition(previousMapId));
        try
        {
            await _moveReport;
            Person player = Js.As<Person>(EnsureLocalPlayerPosition(mapId));
            Spot arrival = destination ?? targetMap.SpawnTile ?? Spot.Of(player.TileX, player.TileY);
            TeleportPlayer(player, arrival.X, arrival.Y);
            _zoomByMap.Set(previousMapId, _targetZoom);
            _targetZoom = _zoomByMap.Has(mapId) ? _zoomByMap.Get(mapId) : targetMap.MapKind == "Interior" ? 0.5 : 0.65;
            _zoom = _targetZoom;
            _currentMapId = mapId;
            _build.Enabled = false;
            await Tell("OnZoomChanged", () => _host.OnZoomChanged(Js.Round(_zoom * 100)));
            _selectedBuildingId = null;
            _selectedPlotId = null;
            _build.CameraOffset = Spot.Of(0, 0);
            ResizeCanvas();
            UpdateCamera();
            if (!await TellMapChanged(mapId, player.TileX, player.TileY))
            {
                _currentMapId = previousMapId;
                await TellMapChanged(previousMapId, previousPlayer.TileX, previousPlayer.TileY);
            }

            await Tell("OnBuildingSelected", () => _host.OnBuildingSelected(null, Js.As<string>(_currentMapId)));
            await Tell("OnPlotSelected", () => _host.OnPlotSelected(null, Js.As<string>(_currentMapId)));
        }
        finally
        {
            _transitioning = false;
            EnginePage.Focus(_canvas);
            ResizeCanvas();
            UpdateCamera();
            Draw();
        }
    }
}
