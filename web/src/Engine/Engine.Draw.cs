using System;
using Transpose;

namespace Village;

/// <summary>The drawing of engine/village.js: one picture of the screen, the ground, and in which order what stands on it is drawn.</summary>
public sealed partial class Engine
{
    /// <summary>
    /// Safari rejects canvases above ~16.7 million pixels; past that the static
    /// layer silently fails, so those maps fall back to per-frame tile drawing.
    /// </summary>
    private const double MaxStaticLayerPixels = 12000000;

    private void Draw()
    {
        Map? map = GetCurrentMap();
        if (map == null)
        {
            return;
        }

        EnsureCanvasSize();

        // Nothing under this moves the camera or the window: they are read once
        Canvas ctx = _ctx;
        double px = TilePixelSize();
        double cameraX = _renderCameraX, cameraY = _renderCameraY, width = _viewportWidth, height = _viewportHeight;
        bool building = _build.Enabled;
        ctx.ClearRect(0, 0, width, height);

        StaticLayer? layer = EnsureStaticLayer(map, Woods.FloorSize(map, px));
        if (layer != null)
        {
            // The whole static world is one pre-composited bitmap; blit only the
            // window the camera can see. The player-centred camera may extend past
            // a map edge, so the source rectangle must be clamped into the layer
            // and the remainder letterboxed. While a zoom glide is in flight the
            // layer may still be composed at the previous scale, in which case the
            // blit stretches it by the ratio rather than recomposing the whole map
            // every frame.
            ctx.FillStyle = map.MapKind == "Interior" ? "#101a20" : map.BackgroundColor;
            ctx.FillRect(0, 0, width, height);
            double f = px / layer.Px;
            double dx = Math.Max(0, -cameraX);
            double dy = Math.Max(0, -cameraY);
            double sx = Math.Max(0, cameraX);
            double sy = Math.Max(0, cameraY);
            double sw = Math.Min(width - dx, (map.Width * px) - sx);
            double sh = Math.Min(height - dy, (map.Height * px) - sy);
            if (sw > 0 && sh > 0)
            {
                ctx.DrawImage(layer.Canvas, sx / f, sy / f, sw / f, sh / f, dx, dy, sw, sh);
            }
        }
        else
        {
            DrawMapBase(ctx, map, px);
            DrawGroundTiles(ctx, map, px);
        }

        DrawInteriorBoundaryMask(ctx, map, px);
        DrawPlots(ctx, Js.As<Rows<Plot>>(map.Plots), _selectedPlotId, px);
        Parcels.DrawParcels(ctx, map, px, cameraX, cameraY, width, height, building);
        DrawPortalHints(ctx, map, px);
        Weather.DrawWet(ctx, map, px, cameraX, cameraY, width, height, building, Js.Now());
        Club.DrawFloor(ctx, map, px, cameraX, cameraY, Js.Now());
        DrawWorldSorted(ctx, map, px);

        Person? player = EnsureLocalPlayerPosition(_currentMapId);
        Rows<Person> others = _remotes.Values();
        Rows<Person> people = new Rows<Person>();
        if (player != null)
        {
            people.Add(player);
        }

        people.AddAll(others);
        Club.DrawLights(ctx, map, px, cameraX, cameraY, width, height, people, Js.Now());
        // The hall knows the player by their id, which where they stand does not say
        Rows<Person> hall = Rows.Of(PlayerAs(player, _localAppearance.UserId));
        hall.AddAll(others);
        Cinema.DrawHall(ctx, map, px, cameraX, cameraY, width, height, hall, Js.Now());
        Tileset? tileset = _tilesets.Get(map.TilesetKey);
        Weather.DrawSky(ctx, map, px, cameraX, cameraY, width, height, people, tileset == null ? null : tileset.Lamps, Js.Now());
        Castle.DrawMist(ctx, map, px, cameraX, cameraY, width, height, building, Js.Now());
        Castle.DrawMoonlight(ctx, map, px, cameraX, cameraY, width, height, Js.Now());
        Items.DrawRisen(ctx);
        DrawBuildOverlay(ctx, map, px);
        Ghosts.DrawGhosts(ctx, address => LoadTexture(address), map, px, cameraX, cameraY, width, height, () => GetBottomHudInset(), Js.Now());
        DrawBubbles(ctx, px);
        DrawTouchStick(ctx);
    }

    /// <summary>
    /// { ...player, userId } of JavaScript. Field by field: Js.Copy of an object
    /// of C# forgets the fields that still have the value of their type, which
    /// Transpose keeps on the prototype.
    /// </summary>
    private static Person PlayerAs(Person? player, string userId)
    {
        Person copy = new Person();
        copy.UserId = userId;
        if (player == null)
        {
            return copy;
        }

        copy.Name = player.Name;
        copy.AvatarUrl = player.AvatarUrl;
        copy.AccentColor = player.AccentColor;
        copy.TileX = player.TileX;
        copy.TileY = player.TileY;
        copy.RenderX = player.RenderX;
        copy.RenderY = player.RenderY;
        copy.Facing = player.Facing;
        copy.BuildingId = player.BuildingId;
        copy.StartX = player.StartX;
        copy.StartY = player.StartY;
        copy.TargetX = player.TargetX;
        copy.TargetY = player.TargetY;
        copy.ProgressMs = player.ProgressMs;
        copy.StepMs = player.StepMs;
        copy.Moving = player.Moving;
        return copy;
    }

    // --- the ground, kept on one picture ---

    /// <summary>
    /// The offscreen composite of everything on this map that never moves: the
    /// base tile fill and the ground layer. Rebuilt when the map or scale
    /// changes, and invalidated whenever a texture or tileset arrives late, so a
    /// frame is never more than one blit behind the freshest art.
    /// </summary>
    private StaticLayer? EnsureStaticLayer(Map map, double px)
    {
        StaticLayer? cached = _staticLayer;
        if (cached != null && cached.MapId == map.Id)
        {
            if (cached.Px == px)
            {
                return cached;
            }

            // Mid-glide the scale changes every frame; recomposing a whole map per
            // frame would undo the point of the cache, so the stale layer is
            // served for a scaled blit until the zoom settles.
            if (_zoom != _targetZoom)
            {
                return cached;
            }
        }

        double width = map.Width * px;
        double height = map.Height * px;
        if (width < 1 || height < 1 || width * height > MaxStaticLayerPixels)
        {
            _staticLayer = null;
            return null;
        }

        Surface canvas = Surface.Make(width, height);
        Canvas ctx = canvas.Pen();
        ctx.ImageSmoothingEnabled = false;

        // A texture that finishes loading after this compose must trigger a
        // rebuild, or the layer would keep the fallback art forever. The identity
        // guard matters: LoadTexture fires callbacks for already-loaded textures
        // too (via microtask), and rebuilding on those would recompose forever.
        Action invalidate = () =>
        {
            if (_staticLayer != null && _staticLayer.Canvas == canvas)
            {
                _staticLayer = null;
                Draw();
            }
        };

        ctx.FillStyle = map.BackgroundColor;
        ctx.FillRect(0, 0, width, height);

        Texture? texture = Js.Truthy(map.BaseTileTextureUrl) ? TextureForCompose(map.BaseTileTextureUrl, invalidate) : null;
        if (texture != null && texture.Loaded)
        {
            Photo image = Js.As<Photo>(texture.Image);
            for (double y = 0; y < map.Height; y++)
            {
                for (double x = 0; x < map.Width; x++)
                {
                    ctx.DrawTo(image, x * px, y * px, px, px);
                }
            }
        }

        Sprite? tile = ResolveStaticSprite(map, map.BaseTileDefinitionKey, invalidate);
        if (tile != null)
        {
            for (double y = 0; y < map.Height; y++)
            {
                for (double x = 0; x < map.Width; x++)
                {
                    ctx.DrawImage(tile.Image, tile.Sx, tile.Sy, tile.Sw, tile.Sh, x * px, y * px, px, px);
                }
            }
        }

        Woods.DrawFloor(ctx, map, px, key => ResolveStaticSprite(map, key, invalidate));

        Rows<Piece> ground = GroundInOrder(map);
        for (int i = 0; i < ground.Count; i++)
        {
            Piece item = ground[i];
            Sprite? sprite = ResolveStaticSprite(map, item.DefinitionKey, invalidate);
            if (sprite != null)
            {
                double w = sprite.TilesWide * px;
                double h = sprite.TilesHigh * px;
                ctx.DrawImage(sprite.Image, sprite.Sx, sprite.Sy, sprite.Sw, sprite.Sh,
                    item.X * px, ((item.Y + item.Height) * px) - h, w, h);
            }
        }

        StaticLayer layer = new StaticLayer(map.Id, px, canvas);
        _staticLayer = layer;
        return layer;
    }

    /// <summary>What lies on the ground, the lowest first.</summary>
    private static Rows<Piece> GroundInOrder(Map map)
    {
        Rows<Piece>? ground = map.GroundTiles;
        return ground == null ? new Rows<Piece>() : ground.Copy().Sort((a, b) => a.ZIndex - b.ZIndex);
    }

    /// <summary>
    /// Fetches a texture for the static layer, subscribing the rebuild callback
    /// ONLY while the texture is still in flight. Subscribing unconditionally would
    /// fire on every already-loaded cache hit and recompose the layer in a loop.
    /// </summary>
    private Texture? TextureForCompose(string? url, Action invalidate)
    {
        Texture? texture = LoadTexture(url);
        if (texture != null && !texture.Loaded && !texture.Failed)
        {
            LoadTexture(url, invalidate);
        }

        return texture;
    }

    /// <summary>
    /// ResolveSprite, but wired to invalidate the static layer when its sheet
    /// finishes loading rather than only repainting the live canvas.
    /// </summary>
    private Sprite? ResolveStaticSprite(Map map, string? key, Action invalidate)
    {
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

        Texture? texture = TextureForCompose(tileset.ImageUrl, invalidate);
        if (texture == null || !texture.Loaded)
        {
            return null;
        }

        double size = tileset.TileSize, wide = Math.Max(1, definition.Width), high = Math.Max(1, definition.Height);
        return new Sprite(Js.As<Photo>(texture.Image), definition.X * size, definition.Y * size, wide * size, high * size, wide, high);
    }

    // --- the ground, tile by tile ---

    private void DrawMapBase(Canvas ctx, Map map, double px)
    {
        double cameraX = _renderCameraX, cameraY = _renderCameraY, width = _viewportWidth, height = _viewportHeight;
        ctx.FillStyle = map.MapKind == "Interior" ? "#101a20" : map.BackgroundColor;
        ctx.FillRect(0, 0, width, height);

        Texture? texture = Js.Truthy(map.BaseTileTextureUrl) ? LoadTexture(map.BaseTileTextureUrl) : null;
        Sprite? sprite = ResolveSprite(map, map.BaseTileDefinitionKey);
        Photo? image = texture != null && texture.Loaded ? texture.Image : null;
        if (sprite == null && image == null)
        {
            return;
        }

        // Only the tiles the camera can see; a large map off-screen is not free.
        double minX = Math.Max(0, Math.Floor(cameraX / px));
        double minY = Math.Max(0, Math.Floor(cameraY / px));
        double maxX = Math.Min(map.Width, Math.Ceiling((cameraX + width) / px));
        double maxY = Math.Min(map.Height, Math.Ceiling((cameraY + height) / px));

        for (double y = minY; y < maxY; y++)
        {
            for (double x = minX; x < maxX; x++)
            {
                if (sprite != null)
                {
                    ctx.DrawImage(sprite.Image, sprite.Sx, sprite.Sy, sprite.Sw, sprite.Sh, (x * px) - cameraX, (y * px) - cameraY, px, px);
                }
                else if (image != null)
                {
                    ctx.DrawTo(image, (x * px) - cameraX, (y * px) - cameraY, px, px);
                }
            }
        }
    }

    private void DrawGroundTiles(Canvas ctx, Map map, double px)
    {
        Rows<Piece> ground = GroundInOrder(map);
        for (int i = 0; i < ground.Count; i++)
        {
            Piece item = ground[i];
            if (!IsVisible(px, item.X, item.Y, item.Width, item.Height))
            {
                continue;
            }

            Sprite? sprite = ResolveSprite(map, item.DefinitionKey);
            if (sprite != null)
            {
                DrawSpriteAtBase(ctx, px, sprite, item.X, item.Y, item.Height);
            }
        }
    }

    private void DrawPlots(Canvas ctx, Rows<Plot> plots, string? selectedPlotId, double px)
    {
        double cameraX = _renderCameraX, cameraY = _renderCameraY;
        for (int i = 0; i < plots.Count; i++)
        {
            Plot plot = plots[i];
            double x = (plot.X * px) - cameraX;
            double y = (plot.Y * px) - cameraY;
            double width = plot.Width * px;
            double height = plot.Height * px;

            bool selected = plot.Id == selectedPlotId;
            ctx.FillStyle = plot.ForSale
                ? "rgba(255, 213, 105, 0.08)"
                : plot.IsOwnedByLocalMember ? "rgba(104, 218, 178, 0.07)" : plot.FillColor;
            ctx.FillRect(x, y, width, height);
            ctx.StrokeStyle = selected
                ? "#ffe8a3"
                : plot.ForSale
                    ? "rgba(255, 211, 101, 0.72)"
                    : plot.IsOwnedByLocalMember ? "rgba(104, 218, 178, 0.58)" : plot.BorderColor;
            ctx.LineWidth = selected ? 3 : 1.5;
            ctx.SetLineDash(Rows.Of(8.0, 6.0));
            ctx.StrokeRect(x + 1, y + 1, width - 2, height - 2);
            ctx.SetLineDash(new Rows<double>());
        }
    }

    // --- what stands ---

    /// <summary>
    /// Everything that stands up off the ground is drawn in one pass ordered by the
    /// bottom of its footprint, so a member walking in front of a tree overlaps it
    /// and a member behind it is hidden by the canopy. Drawing objects and characters
    /// in separate passes makes that impossible no matter how each pass is ordered.
    /// </summary>
    private void DrawWorldSorted(Canvas ctx, Map map, double px)
    {
        double cameraX = _renderCameraX, cameraY = _renderCameraY, width = _viewportWidth, height = _viewportHeight;
        // Null while a whole map is drawn, with nobody on it: no map has that id
        string mapId = Js.As<string>(_currentMapId);
        Rows<Drawable> drawables = new Rows<Drawable>();

        Rows<Piece> standing = Woods.Standing(map, cameraX / px, cameraY / px, (cameraX + width) / px, (cameraY + height) / px);
        for (int i = 0; i < standing.Count; i++)
        {
            Piece item = standing[i];
            if (IsDecorationVisible(map, item, px))
            {
                drawables.Add(new Drawable(GetDecorationDepth(item, map), () => DrawDecoration(ctx, item, map, px)));
            }
        }

        Rows<Building>? buildings = map.Buildings;
        for (int i = 0; buildings != null && i < buildings.Count; i++)
        {
            Building building = buildings[i];
            if (IsBuildingVisible(map, building, px))
            {
                drawables.Add(new Drawable(building.FrontY ?? building.Y + building.Height,
                    () => DrawBuilding(ctx, building, map, px, building.Id == _selectedBuildingId)));
            }
        }

        Person? player = EnsureLocalPlayerPosition(mapId);

        Rows<Person> remotes = _remotes.Values();
        for (int i = 0; i < remotes.Count; i++)
        {
            Person remote = remotes[i];
            if (Seats.DrawSeated(drawables, remote.UserId, mapId, remote.RenderX, remote.RenderY, false,
                (x, y) => DrawCharacter(ctx, px, x, y, remote.UserId, remote.Name, remote.AvatarUrl, remote.AccentColor, false),
                (x, y) => DrawCharacterName(ctx, px, ((x + 0.5) * px) - cameraX, ((y + 0.71) * px) - cameraY, remote.Name)))
            {
                continue;
            }

            drawables.Add(new Drawable(remote.RenderY + 1,
                () => DrawCharacter(ctx, px, remote.RenderX, remote.RenderY, remote.UserId, remote.Name, remote.AvatarUrl, remote.AccentColor, false)));
        }

        Rows<Character> characters = _scene.Characters;
        for (int i = 0; characters != null && i < characters.Count; i++)
        {
            Character character = characters[i];
            if (character.IsLocalPlayer || character.MapId != mapId)
            {
                continue;
            }

            drawables.Add(new Drawable(character.Y + 1,
                () => DrawCharacter(ctx, px, character.X, character.Y, character.UserId, character.Name, character.AvatarUrl, character.AccentColor, false)));
        }

        Character me = _localAppearance;
        if (player != null && !Seats.DrawSeated(drawables, me.UserId, mapId, player.RenderX, player.RenderY, player.Moving,
            (x, y) => DrawCharacter(ctx, px, x, y, me.UserId, me.Name, me.AvatarUrl, me.AccentColor, true),
            (x, y) => DrawCharacterName(ctx, px, ((x + 0.5) * px) - cameraX, ((y + 0.71) * px) - cameraY, me.Name)))
        {
            drawables.Add(new Drawable(player.RenderY + 1,
                () => DrawCharacter(ctx, px, player.RenderX, player.RenderY, me.UserId, me.Name, me.AvatarUrl, me.AccentColor, true)));
        }

        Items.LayThings(drawables, ctx, mapId, px, cameraX, cameraY, width, height, player, map.MapKind != "Interior");
        Animals.LayAnimals(drawables, ctx, mapId, px, cameraX, cameraY, width, height);
        drawables.Sort((a, b) => a.Sort - b.Sort);
        for (int i = 0; i < drawables.Count; i++)
        {
            drawables[i].Draw();
        }
    }

    /// <summary>
    /// Anything fully outside the viewport is skipped. A 512x512 map is a quarter of
    /// a million tiles; drawing the ones nobody can see is the difference between a
    /// smooth pan and a stuttering one.
    /// </summary>
    private bool IsVisible(double px, double tileX, double tileY, double tilesWide, double tilesHigh)
    {
        double left = (tileX * px) - _renderCameraX;
        double top = (tileY * px) - _renderCameraY;
        return left + (tilesWide * px) >= 0 && top + (tilesHigh * px) >= 0 && left <= _viewportWidth && top <= _viewportHeight;
    }

    // --- on the floor of a room, and the doors ---

    /// <summary>Hides what the outer walls of a room leave past themselves.</summary>
    private void DrawInteriorBoundaryMask(Canvas ctx, Map map, double px)
    {
        if (map.MapKind != "Interior")
        {
            return;
        }

        ctx.FillStyle = "#101a20";
        Rows<Piece>? decorations = map.Decorations;
        if (decorations == null)
        {
            return;
        }

        double cameraX = _renderCameraX, cameraY = _renderCameraY, right = map.Width - 1, bottom = map.Height - 1;
        for (int i = 0; i < decorations.Count; i++)
        {
            Piece item = decorations[i];
            bool atLeft = item.X == 0, atRight = item.X == right, atBottom = item.Y == bottom;
            // Most are not at an edge, and reading the key of a wall costs more than this
            if (!atLeft && !atRight && !atBottom)
            {
                continue;
            }

            WallKey? wall = Walls.ParseKey(item.DefinitionKey);
            WallSet? wallSet = wall == null ? null : _wallSets.Get(wall.WallSetKey);
            if (wallSet == null || wallSet.Layout != "RoomBuilder")
            {
                continue;
            }

            double x = (item.X * px) - cameraX, y = (item.Y * px) - cameraY;
            if (atLeft)
            {
                ctx.FillRect(x, y, 5.0 / 16 * px, px);
            }

            if (atRight)
            {
                ctx.FillRect(x + (11.0 / 16 * px), y, 5.0 / 16 * px, px);
            }

            if (atBottom)
            {
                ctx.FillRect(x, y + (11.0 / 16 * px), px, 5.0 / 16 * px);
            }
        }
    }

    private void DrawPortalHints(Canvas ctx, Map map, double px)
    {
        Rows<Portal>? portals = map.Portals;
        for (int i = 0; portals != null && i < portals.Count; i++)
        {
            Portal portal = portals[i];
            DrawDoorTile(ctx, portal.X, portal.Y, px, portal.Color ?? "#fff2a8");
        }
    }

    private void DrawDoorTile(Canvas ctx, double tileX, double tileY, double px, string color)
    {
        double x = (tileX * px) - _renderCameraX;
        double y = (tileY * px) - _renderCameraY;
        ctx.FillStyle = color;
        ctx.GlobalAlpha = 0.55;
        RoundRect(ctx, x + (0.14 * px), y + (0.14 * px), 0.72 * px, 0.72 * px, 0.16 * px, true, false);
        ctx.GlobalAlpha = 1;
    }

    private static void RoundRect(Canvas ctx, double x, double y, double width, double height, double radius, bool fill, bool stroke)
    {
        double r = Math.Min(radius, Math.Min(width / 2, height / 2));
        ctx.BeginPath();
        ctx.MoveTo(x + r, y);
        ctx.ArcTo(x + width, y, x + width, y + height, r);
        ctx.ArcTo(x + width, y + height, x, y + height, r);
        ctx.ArcTo(x, y + height, x, y, r);
        ctx.ArcTo(x, y, x + width, y, r);
        ctx.ClosePath();
        if (fill)
        {
            ctx.Fill();
        }

        if (stroke)
        {
            ctx.Stroke();
        }
    }

    /// <summary>What this half of the engine asks of JavaScript that Js.cs has no word for. Each is one expression.</summary>
    private static class DrawJs
    {
        /// <summary>The text, or the other one when it is empty or missing: a || b.</summary>
        [Template("({text} || {otherwise})")] public static extern string Or(string? text, string otherwise);
        /// <summary>
        /// What the windows of a piece are lit by: id + x + y, as the JavaScript
        /// adds them. The piece in hand has no id: that makes a number of it.
        /// </summary>
        [Template("({id} + {x} + {y})")] public static extern string PaneId(string id, double x, double y);
        /// <summary>The piece in hand, as a plain object with those keys alone.</summary>
        [Template("({ definitionKey: {key}, x: {x}, y: {y}, width: {width}, height: {height}, zIndex: {zIndex} })")]
        public static extern Piece InHand(string key, double x, double y, double width, double height, double zIndex);
        /// <summary>A canvas off the page, by the way that costs least where there is one.</summary>
        [Template("(typeof OffscreenCanvas !== \"undefined\" ? new OffscreenCanvas({width}, {height}) : document.createElement(\"canvas\"))")]
        public static extern Surface Offscreen(double width, double height);
        /// <summary>What a tileset has for the picture of that key, or null: book?.[key].</summary>
        [Template("{book}?.[{key}]")] public static extern T? For<T>(object? book, string key);
        [Template("{text}.split(/\\s+/)")] public static extern Rows<string> Words(string text);
    }
}
