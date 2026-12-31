using System;
using System.Threading.Tasks;
using Transpose;

namespace Village;

/// <summary>
/// The first half of engine/village.js: what the page calls, and the loop.
/// The input is in Engine.Input.cs, how one walks in Engine.Walk.cs, the
/// tilesets, what blocks and the doors in Engine.Maps.cs.
/// </summary>
public sealed partial class Engine
{
    // One delegate each for as long as the engine runs, or removeEventListener would not find them
    private readonly Action _onResize, _onBlur;
    private readonly Action<KeyEvent> _onKeyDown, _onKeyUp;
    private readonly Action<PointerEvent> _onClick, _onPointerDown, _onPointerMove, _onPointerUp;
    private readonly Action<WheelEvent> _onWheel;
    private readonly Action<double> _onFrame;
    private Watcher? _resizeObserver, _visibilityObserver;
    private double _animationFrame;
    /// <summary>The last OnLocalMoved: a door waits for it, so that the page knows where one was before.</summary>
    private Task _moveReport = Task.CompletedTask;

    /// <summary>init() of engine/village.js: starts on the canvas of that id.</summary>
    public Engine(string canvasId, IEngineHost host, Scene scene, bool isMobile)
    {
        _canvas = EnginePage.CanvasOf(canvasId);
        _ctx = _canvas.Pen();
        _ctx.ImageSmoothingEnabled = false;
        _host = host;
        _scene = scene;
        _localAppearance = scene.Characters.Find(character => character.IsLocalPlayer) ?? new Character { AccentColor = "#4780d9" };
        _currentMapId = scene.StartingMapId;
        // Whether to draw the resting joystick. The stick itself works from any
        // touch, and any real touch turns this on
        _showTouchControls = isMobile;

        for (int i = 0; i < scene.Characters.Count; i++)
        {
            Character character = scene.Characters[i];
            if (character.IsLocalPlayer)
            {
                _localPlayerByMap.Set(character.MapId, CreatePlayerState(character.X, character.Y));
            }
        }

        _onResize = OnResize;
        _onKeyDown = OnKeyDown;
        _onKeyUp = OnKeyUp;
        _onBlur = OnBlur;
        _onClick = OnClick;
        _onPointerDown = OnPointerDown;
        _onPointerMove = OnPointerMove;
        _onPointerUp = OnPointerUp;
        _onWheel = OnWheel;
        _onFrame = Frame;

        EnginePage.Listen(EnginePage.Window(), "resize", _onResize);
        EnginePage.Listen(EnginePage.Window(), "keydown", _onKeyDown);
        EnginePage.Listen(EnginePage.Window(), "keyup", _onKeyUp);
        EnginePage.Listen(EnginePage.Window(), "blur", _onBlur);
        EnginePage.Listen(_canvas, "click", _onClick);
        EnginePage.ListenAs(_canvas, "pointerdown", _onPointerDown, true);
        EnginePage.ListenAs(_canvas, "pointermove", _onPointerMove, false);
        EnginePage.Listen(_canvas, "pointerup", _onPointerUp);
        EnginePage.Listen(_canvas, "pointercancel", _onPointerUp);
        EnginePage.ListenAs(_canvas, "wheel", _onWheel, false);

        // The resize event of the window does not fire when the page lays the
        // canvas out, so the element itself is watched too
        if (EnginePage.CanWatchSize())
        {
            _resizeObserver = EnginePage.WatchSize(() =>
            {
                if (!_destroyed)
                {
                    OnResize();
                }
            });
            _resizeObserver.Observe(_canvas);
        }

        // While nothing of the canvas shows, the loop goes on but does not draw
        if (EnginePage.CanWatchSight())
        {
            _visibilityObserver = EnginePage.WatchSight(entries => { _canvasVisible = Js.As<Sight>(entries.Last()).IsIntersecting; });
            _visibilityObserver.Observe(_canvas);
        }

        PrimeMapTextures();
        Loose(LoadTilesetsForScene());
        EnsureLocalPlayerPosition(_currentMapId);
        ResizeCanvas();
        UpdateCamera();

        _animationFrame = EnginePage.NextFrame(_onFrame);
        Draw();
        Loose(NotifySelection());
        _ = Tell("OnZoomChanged", () => _host.OnZoomChanged(65));
    }

    private void Frame(double timestamp)
    {
        if (_destroyed)
        {
            return;
        }

        double delta = _lastTimestamp == 0 ? 16 : Math.Min(40, timestamp - _lastTimestamp);
        _lastTimestamp = timestamp;
        UpdatePlayer(delta);
        UpdateRemotes(delta);
        if (_canvasVisible && !EnginePage.IsHidden())
        {
            UpdateZoom(delta);
            GlideCamera(delta);
            UpdateCamera();
            Draw();
        }

        _animationFrame = EnginePage.NextFrame(_onFrame);
    }

    // --- what the page calls ---

    /// <summary>The buttons step through levels of 25%: the loop makes each step glide.</summary>
    [Name("zoomIn")]
    public void ZoomIn()
    {
        SetTargetZoom(Tiles.AdjustVillageZoom(_targetZoom, 1));
    }

    [Name("zoomOut")]
    public void ZoomOut()
    {
        SetTargetZoom(_targetZoom <= 0.5 ? Items.LeastZoom() : Tiles.AdjustVillageZoom(_targetZoom, -1.0));
    }

    [Name("zoomTo")]
    public void ZoomTo(double zoom)
    {
        SetTargetZoom(zoom);
    }

    [Name("targetZoom")]
    public double TargetZoom()
    {
        return _targetZoom;
    }

    [Name("resetZoom")]
    public void ResetZoom()
    {
        SetTargetZoom(1);
    }

    /// <summary>Draws a whole map with nobody on it, `px` pixels a tile. False while its pictures are not there.</summary>
    [Name("drawWhole")]
    public bool DrawWhole(Canvas ctx, string mapId, double px)
    {
        Map? map = MapOf(mapId);
        if (map == null)
        {
            return false;
        }

        // The JavaScript draws from a changed copy of its state: here the
        // state is put aside, and back whatever happens
        string? currentMapId = _currentMapId, selectedBuildingId = _selectedBuildingId;
        Table<string, Person> localPlayerByMap = _localPlayerByMap, remotes = _remotes;
        double renderCameraX = _renderCameraX, renderCameraY = _renderCameraY, viewportWidth = _viewportWidth, viewportHeight = _viewportHeight;
        StaticLayer? staticLayer = _staticLayer;
        if (staticLayer != null && (staticLayer.MapId != map.Id || staticLayer.Px != px))
        {
            // Out of the way: it is the one of where one stands
            _staticLayer = null;
        }

        try
        {
            _currentMapId = null;
            _localPlayerByMap = new Table<string, Person>();
            _localPlayerByMap.Set(Js.As<string>(null), Js.As<Person>(null));
            _remotes = new Table<string, Person>();
            _selectedBuildingId = null;
            _renderCameraX = 0;
            _renderCameraY = 0;
            _viewportWidth = map.Width * px;
            _viewportHeight = map.Height * px;

            bool drawn = ResolveSprite(map, map.BaseTileDefinitionKey) != null;
            StaticLayer? ground = drawn ? EnsureStaticLayer(map, px) : null;
            if (ground != null)
            {
                ctx.DrawTo(ground.Canvas, 0, 0, map.Width * px, map.Height * px);
            }
            else
            {
                DrawMapBase(ctx, map, px);
            }

            DrawInteriorBoundaryMask(ctx, map, px);
            DrawWorldSorted(ctx, map, px);
            return drawn;
        }
        finally
        {
            _currentMapId = currentMapId;
            _localPlayerByMap = localPlayerByMap;
            _remotes = remotes;
            _selectedBuildingId = selectedBuildingId;
            _renderCameraX = renderCameraX;
            _renderCameraY = renderCameraY;
            _viewportWidth = viewportWidth;
            _viewportHeight = viewportHeight;
            if (_staticLayer != staticLayer)
            {
                DropGround();
                _staticLayer = staticLayer;
            }
        }
    }

    [Name("walkable")]
    public bool Walkable(double x, double y)
    {
        Map? map = GetCurrentMap();
        return map != null && IsWalkableTile(map, x, y);
    }

    /// <summary>One step that way, as a key would. False when it is not taken.</summary>
    [Name("step")]
    public bool Step(string direction)
    {
        if (_destroyed || _build.Enabled)
        {
            return false;
        }

        _lastDirectionKey = direction;
        return QueueMovement(direction);
    }

    /// <summary>Puts the player there at once.</summary>
    [Name("put")]
    public void Put(double x, double y)
    {
        TeleportPlayer(Js.As<Person>(EnsureLocalPlayerPosition(_currentMapId)), x, y);
        ReportLocalPosition();
        Draw();
    }

    [Name("setBuildMode")]
    public void SetBuildMode(BuildConfig? config)
    {
        _build.Enabled = config != null && config.Enabled;
        if (!_build.Enabled)
        {
            _build.CameraOffset = Spot.Of(0, 0);
            _build.CameraGoal = _build.Aim = null;
        }

        _build.Pan = null;
        _build.PanKey = false;
        _build.Tool = config?.Tool ?? "Furnish";
        _build.Definition = config?.Definition;
        _build.WallSet = config?.WallSet;
        _build.MovingObject = config?.Moving;
        _build.SelectionKey = config?.SelectionKey ?? "";
        _build.PointerId = null;
        _build.LastDragTile = null;
        _build.Stroke = null;
        _keys.Clear();
        _touch.Direction = null;
        _lastDirectionKey = null;
        if (!_build.Enabled)
        {
            RestoreOptimisticTerrain();
            _build.HoverX = null;
            _build.HoverY = null;
        }

        EnginePage.Toggle(_canvas, "build-mode", _build.Enabled);
        Draw();
    }

    [Name("setSelection")]
    public void SetSelection(string? buildingId, string? plotId)
    {
        Map? map = GetCurrentMap();
        _selectedBuildingId = buildingId == null ? null : map?.Buildings?.Find(building => building.Id == buildingId)?.Id;
        _selectedPlotId = plotId == null ? null : map?.Plots?.Find(plot => plot.Id == plotId)?.Id;
        Draw();
    }

    /// <summary>What changed of the furniture of a map. An empty result makes the engine forget where one could stand.</summary>
    [Name("applyBuildResult")]
    public void ApplyBuildResult(BuildResult? result)
    {
        RestoreOptimisticTerrain();
        Map? map = Js.Truthy(result?.MapId) ? MapOf(result?.MapId) : GetCurrentMap();
        if (map == null || result == null)
        {
            return;
        }

        Group<string> removed = new Group<string>(result.RemovedObjectIds);
        map.GroundTiles = (map.GroundTiles ?? new Rows<Piece>()).Where(item => !removed.Has(item.Id));
        map.Decorations = (map.Decorations ?? new Rows<Piece>()).Where(item => !removed.Has(item.Id));
        Rows<Piece> changed = result.Decorations;
        Piece? moving = _build.MovingObject;
        if (moving != null && changed.Any(item => item.Id == moving.Id))
        {
            _build.MovingObject = null;
            _build.Definition = null;
        }

        for (int i = 0; i < changed.Count; i++)
        {
            Piece piece = changed[i];
            map.GroundTiles = map.GroundTiles.Where(item => item.Id != piece.Id);
            map.Decorations = map.Decorations.Where(item => item.Id != piece.Id);
            Rows<Piece> target = piece.ZIndex < 0 ? map.GroundTiles : map.Decorations;
            target.Add(piece);
        }

        _collisionByMap.Drop(map.Id);
        DropGround();
        Draw();
    }

    [Name("rollbackBuildPreview")]
    public void RollbackBuildPreview()
    {
        RestoreOptimisticTerrain();
        Draw();
    }

    /// <summary>Takes the player to another map: to where a door there leads, or to its spawn.</summary>
    [Name("setMap")]
    public Task SetMap(string mapId)
    {
        Portal? exit = GetCurrentMap()?.Portals?.Find(portal => portal.TargetMapId == mapId);
        // Handed over as it is: to wait for it here would tell the page one turn later than the JavaScript
        return TransitionToMap(mapId, exit != null ? Spot.Of(exit.TargetX, exit.TargetY) : null);
    }

    /// <summary>
    /// Replaces who else is there. A place arrives as a target: each eases
    /// toward theirs in the loop, so what the network tells reads as a walk.
    /// `presences`: plain { userId, name, avatarUrl, buildingId, x, y, facing } of JavaScript.
    /// </summary>
    [Name("setPresences")]
    public void SetPresences(Rows<Presence>? presences)
    {
        Group<string> seen = new Group<string>();
        Rows<Presence> all = presences ?? new Rows<Presence>();
        for (int i = 0; i < all.Count; i++)
        {
            Presence told = all[i];
            seen.Add(told.UserId);
            Person? existing = _remotes.Get(told.UserId);
            if (existing == null)
            {
                Person person = new Person();
                person.UserId = told.UserId;
                person.Name = told.Name ?? "";
                person.AvatarUrl = told.AvatarUrl ?? "";
                person.BuildingId = told.BuildingId;
                person.TileX = told.X;
                person.TileY = told.Y;
                person.RenderX = told.X;
                person.RenderY = told.Y;
                person.Facing = told.Facing ?? 0;
                _remotes.Set(told.UserId, person);
                if (Js.Truthy(told.AvatarUrl))
                {
                    LoadTexture(told.AvatarUrl);
                }

                continue;
            }

            // Who they are only comes when they join: never the blanks that a
            // move alone carries
            if (Js.Truthy(told.Name))
            {
                existing.Name = Js.As<string>(told.Name);
            }

            if (Js.Truthy(told.AvatarUrl) && existing.AvatarUrl != told.AvatarUrl)
            {
                existing.AvatarUrl = Js.As<string>(told.AvatarUrl);
                LoadTexture(told.AvatarUrl);
            }

            existing.TileX = told.X;
            existing.TileY = told.Y;
            existing.Facing = told.Facing ?? existing.Facing;
            existing.BuildingId = told.BuildingId;
        }

        Rows<string> ids = _remotes.Keys();
        for (int i = 0; i < ids.Count; i++)
        {
            if (!seen.Has(ids[i]))
            {
                _remotes.Drop(ids[i]);
            }
        }

        Draw();
    }

    /// <summary>Shows what a member just said above them, over the last few things they said.</summary>
    [Name("pushBubble")]
    public void PushBubble(string userId, string text, string? messageId)
    {
        if (!Js.Truthy(text))
        {
            return;
        }

        ChatBubbles.Enqueue(_bubbles, userId, text, Js.Now(), messageId);
        Draw();
    }

    [Name("dispose")]
    public void Dispose()
    {
        _destroyed = true;
        EnginePage.Unlisten(EnginePage.Window(), "resize", _onResize);
        EnginePage.Unlisten(EnginePage.Window(), "keydown", _onKeyDown);
        EnginePage.Unlisten(EnginePage.Window(), "keyup", _onKeyUp);
        EnginePage.Unlisten(EnginePage.Window(), "blur", _onBlur);
        EnginePage.Unlisten(_canvas, "click", _onClick);
        EnginePage.Unlisten(_canvas, "pointerdown", _onPointerDown);
        EnginePage.Unlisten(_canvas, "pointermove", _onPointerMove);
        EnginePage.Unlisten(_canvas, "pointerup", _onPointerUp);
        EnginePage.Unlisten(_canvas, "pointercancel", _onPointerUp);
        EnginePage.Unlisten(_canvas, "wheel", _onWheel);
        _resizeObserver?.Disconnect();
        _resizeObserver = null;
        _visibilityObserver?.Disconnect();
        _visibilityObserver = null;
        if (_animationFrame != 0)
        {
            EnginePage.ForgetFrame(_animationFrame);
            _animationFrame = 0;
        }

        _keys.Clear();
    }

    // --- what the engine tells the page ---

    /// <summary>
    /// invokeDotNet() of the JavaScript: the page is told at once, and whoever
    /// waits goes on in a later turn of the promises, never in this one. What
    /// fails there is written on the console and does not stop the engine.
    /// </summary>
    private async Task Tell(string name, Action call)
    {
        if (_destroyed)
        {
            return;
        }

        try
        {
            call();
        }
        catch (Exception error)
        {
            Complain(name, error);
        }
    }

    /// <summary>The same of OnMapChanged: whether the player may be there. A page that fails says no.</summary>
    private async Task<bool> TellMapChanged(string mapId, double x, double y)
    {
        if (_destroyed)
        {
            return true;
        }

        try
        {
            return _host.OnMapChanged(mapId, x, y);
        }
        catch (Exception error)
        {
            Complain("OnMapChanged", error);
            return false;
        }
    }

    /// <summary>Writes on the console that the page failed. One turn later, as the JavaScript hears of it: an engine closed meanwhile says nothing.</summary>
    private async void Complain(string name, Exception error)
    {
        await Task.CompletedTask;
        if (!_destroyed)
        {
            Js.Warn("Village " + name + " failed", error);
        }
    }

    /// <summary>`void promise` of JavaScript: nobody waits for it, and what fails in it is still written on the console.</summary>
    private static async void Loose(Task task)
    {
        await task;
    }

    private async Task NotifySelection()
    {
        Map? map = GetCurrentMap();
        if (map == null)
        {
            return;
        }

        await Tell("OnBuildingSelected", () => _host.OnBuildingSelected(_selectedBuildingId, map.Id));
        await Tell("OnPlotSelected", () => _host.OnPlotSelected(_selectedPlotId, map.Id));
    }
}

/// <summary>Somebody on the map, as the page tells it to the engine.</summary>
[ObjectLiteral]
public sealed class Presence
{
    [Name("userId")] public string UserId = "";
    [Name("name")] public string? Name;
    [Name("avatarUrl")] public string? AvatarUrl;
    [Name("buildingId")] public string? BuildingId;
    [Name("x")] public double X;
    [Name("y")] public double Y;
    [Name("facing")] public double? Facing;
}
