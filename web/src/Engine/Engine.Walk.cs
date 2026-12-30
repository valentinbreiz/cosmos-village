using System;
using Transpose;

namespace Village;

/// <summary>How the player and the others move, and what the camera and the zoom make of it.</summary>
public sealed partial class Engine
{
    // --- the zoom ---

    private void SetTargetZoom(double zoom)
    {
        if (_destroyed || !Js.IsFinite(zoom))
        {
            return;
        }

        _targetZoom = Tiles.Clamp(zoom, Items.LeastZoom(), 2);
    }

    /// <summary>Eases the zoom toward its target, at each frame. Only the scale changes: the canvas keeps its size.</summary>
    private void UpdateZoom(double deltaMs)
    {
        if (_zoom == _targetZoom)
        {
            return;
        }

        double rate = 1 - Math.Exp(-deltaMs / 90);
        double next = _zoom + ((_targetZoom - _zoom) * rate);
        if (Math.Abs(next - _targetZoom) < 0.002)
        {
            next = _targetZoom;
        }

        _zoom = next;
        Bounds rect = EnginePage.BoundsOf(_canvas);
        Map? map = GetCurrentMap();
        if (rect.Width >= 1)
        {
            _currentScale = Tiles.GetVillageRenderScale(rect.Width, map?.MapKind) * _zoom;
        }

        // The page shows whole percents: it is told ten times a second while
        // the zoom glides, and always where it stops
        double percent = Js.Round(_zoom * 100);
        bool settled = _zoom == _targetZoom;
        double now = Js.Now();
        if (percent != _lastReportedZoomPercent && (settled || now - _lastZoomReportAt > 100))
        {
            _lastReportedZoomPercent = percent;
            _lastZoomReportAt = now;
            _ = Tell("OnZoomChanged", () => _host.OnZoomChanged(percent));
        }
    }

    // --- the canvas ---

    /// <summary>How many pixels of the page a tile of this map takes.</summary>
    private double TilePixelSize()
    {
        Map? map = GetCurrentMap();
        return (map != null && map.TileSize > 0 ? map.TileSize : 32) * _currentScale;
    }

    /// <summary>
    /// Measures again when the canvas no longer has the size it is shown at.
    /// Neither the resize event nor the observer can be relied on while the
    /// page moves things around, so each drawing checks.
    /// </summary>
    private void EnsureCanvasSize()
    {
        Bounds rect = EnginePage.BoundsOf(_canvas);
        if (rect.Width < 1 || rect.Height < 1)
        {
            return;
        }

        double ratio = Math.Max(1, EnginePage.PixelRatio());
        double targetWidth = Math.Max(1, Math.Floor(rect.Width * ratio));
        double targetHeight = Math.Max(1, Math.Floor(rect.Height * ratio));
        if (_canvas.Width != targetWidth || _canvas.Height != targetHeight)
        {
            ResizeCanvas();
            UpdateCamera();
        }
    }

    private void ResizeCanvas()
    {
        Bounds rect = EnginePage.BoundsOf(_canvas);
        if (rect.Width < 1 || rect.Height < 1)
        {
            return;
        }

        // A room is drawn larger than the outdoors: at the same zoom it would
        // fit in the window, and the camera would never move
        Map? map = GetCurrentMap();
        _currentScale = Tiles.GetVillageRenderScale(rect.Width, map?.MapKind) * _zoom;
        _viewportWidth = Math.Max(1, Math.Floor(rect.Width));
        _viewportHeight = Math.Max(1, Math.Floor(rect.Height));
        _devicePixelRatio = Math.Max(1, EnginePage.PixelRatio());
        _canvas.Width = Math.Max(1, Math.Floor(_viewportWidth * _devicePixelRatio));
        _canvas.Height = Math.Max(1, Math.Floor(_viewportHeight * _devicePixelRatio));
        // A canvas forgets both when its size is set
        _ctx.SetTransform(_devicePixelRatio, 0, 0, _devicePixelRatio, 0, 0);
        _ctx.ImageSmoothingEnabled = false;
    }

    /// <summary>The camera on the player. In a room it stops at the walls, or the room is in the middle when it fits.</summary>
    private void UpdateCamera()
    {
        Map? map = GetCurrentMap();
        Person? player = EnsureLocalPlayerPosition(_currentMapId);
        if (map == null || player == null)
        {
            _cameraX = 0;
            _cameraY = 0;
            _renderCameraX = 0;
            _renderCameraY = 0;
            return;
        }

        double px = TilePixelSize();
        Spot camera = Tiles.GetPlayerCenteredCamera(player.RenderX, player.RenderY, px, _viewportWidth, _viewportHeight);
        if (!_build.Enabled && map.MapKind == "Interior")
        {
            double width = map.Width * px, height = map.Height * px;
            camera.X = width <= _viewportWidth
                ? (width - _viewportWidth) / 2
                : Tiles.Clamp(camera.X, -px / 2, width - _viewportWidth + (px / 2));
            camera.Y = height <= _viewportHeight - 100
                ? ((height - _viewportHeight) / 2) - 20
                : Tiles.Clamp(camera.Y, -100.0, height - _viewportHeight + 80);
        }

        if (!_build.Enabled)
        {
            Cinema.FrameHall(map, px, camera, _viewportWidth, _viewportHeight,
                Seats.SeatedAt(_localAppearance.UserId, map.Id, player.RenderX, player.RenderY), player);
        }

        Spot? offset = _build.Enabled ? _build.CameraOffset : null;
        _cameraX = camera.X + (offset == null ? 0 : offset.X * px);
        _cameraY = camera.Y + (offset == null ? 0 : offset.Y * px);
        _renderCameraX = Js.Round(_cameraX);
        _renderCameraY = Js.Round(_cameraY);
    }

    // --- the player ---

    private static Person CreatePlayerState(double x, double y)
    {
        Person player = new Person();
        TeleportPlayer(player, Js.Round(x), Js.Round(y));
        return player;
    }

    private static void TeleportPlayer(Person player, double x, double y)
    {
        player.TileX = x;
        player.TileY = y;
        player.RenderX = x;
        player.RenderY = y;
        player.StartX = x;
        player.StartY = y;
        player.TargetX = x;
        player.TargetY = y;
        player.ProgressMs = 0;
        player.Moving = false;
    }

    /// <summary>The player on that map: where they were, or at its spawn the first time. Null when there is no such map.</summary>
    private Person? EnsureLocalPlayerPosition(string? mapId)
    {
        string id = Js.As<string>(mapId);
        if (_localPlayerByMap.Has(id))
        {
            return _localPlayerByMap.Get(id);
        }

        Map? map = MapOf(mapId);
        if (map == null)
        {
            return null;
        }

        Person spawn = map.SpawnTile != null
            ? CreatePlayerState(map.SpawnTile.X, map.SpawnTile.Y)
            : CreatePlayerState(Math.Floor(map.Width / 2), Tiles.Clamp(map.Height - 2, 0, map.Height - 1));
        _localPlayerByMap.Set(id, spawn);
        return spawn;
    }

    private void UpdatePlayer(double deltaMs)
    {
        if (_transitioning)
        {
            return;
        }

        Person? player = EnsureLocalPlayerPosition(_currentMapId);
        if (player == null)
        {
            return;
        }

        if (player.Moving)
        {
            player.ProgressMs += deltaMs;
            double part = Tiles.Clamp(player.ProgressMs / player.StepMs, 0, 1);
            player.RenderX = Lerp(player.StartX, player.TargetX, part);
            player.RenderY = Lerp(player.StartY, player.TargetY, part);
            if (part >= 1)
            {
                EndStep(player);
            }

            return;
        }

        if (_build.Enabled || (_keys.Count == 0 && _touch.Direction == null))
        {
            return;
        }

        QueueMovement(GetActiveDirectionKey());
    }

    /// <summary>A step ended. While a key is held the next one starts in the same frame, with what is left of this one's time.</summary>
    private void EndStep(Person player)
    {
        double left = player.ProgressMs - player.StepMs;
        Spot from = Bases.TileAt(player.TileX, player.TileY), onto = Bases.TileAt(player.TargetX, player.TargetY);
        player.Moving = false;
        player.TileX = player.TargetX;
        player.TileY = player.TargetY;
        player.RenderX = player.TileX;
        player.RenderY = player.TileY;
        ReportLocalPosition();
        if (from.X != onto.X || from.Y != onto.Y)
        {
            Loose(CheckPortalTransition());
        }

        string? held = _build.Enabled ? null : GetActiveDirectionKey();
        if (held != null && !player.Moving)
        {
            QueueMovement(held);
        }

        if (player.Moving)
        {
            player.ProgressMs = Math.Min(left, player.StepMs);
            player.RenderX = Lerp(player.StartX, player.TargetX, player.ProgressMs / player.StepMs);
            player.RenderY = Lerp(player.StartY, player.TargetY, player.ProgressMs / player.StepMs);
        }
    }

    /// <summary>Starts a step that way. False when one is being taken, or when what is there blocks.</summary>
    private bool QueueMovement(string? directionKey)
    {
        Person? player = EnsureLocalPlayerPosition(_currentMapId);
        Map? map = GetCurrentMap();
        if (directionKey == null || player == null || map == null || player.Moving || _transitioning)
        {
            return false;
        }

        Spot? next = Stride.StepFrom(directionKey, player.TileX, player.TileY, (x, y) => IsWalkableTile(map, x, y));
        if (next == null)
        {
            return false;
        }

        player.StepMs = Stride.StepMs(_stepDurationMs, Spot.Of(player.TileX, player.TileY), next,
            _touch.Direction != null ? _touch.Far : _sprints);
        player.StartX = player.TileX;
        player.StartY = player.TileY;
        player.TargetX = next.X;
        player.TargetY = next.Y;
        player.ProgressMs = 0;
        player.Moving = true;
        return true;
    }

    private void ReportLocalPosition()
    {
        Person? player = EnsureLocalPlayerPosition(_currentMapId);
        if (player == null)
        {
            return;
        }

        // Which building one is in goes by the map alone. To count the tile of
        // the door as inside would tell the server so before one is there
        string? buildingId = GetCurrentMap()?.ParentBuildingId;
        _moveReport = Tell("OnLocalMoved", () => _host.OnLocalMoved(player.TileX, player.TileY,
            FacingFromDirection(_lastDirectionKey), buildingId, Js.As<string>(_currentMapId)));
    }

    private static double FacingFromDirection(string? directionKey)
    {
        return directionKey == "up" ? 3 : directionKey == "left" ? 1 : directionKey == "right" ? 2 : 0;
    }

    private static Spot? DirectionToVector(string? directionKey)
    {
        return directionKey == "up" ? Spot.Of(0, -1.0)
            : directionKey == "down" ? Spot.Of(0, 1)
            : directionKey == "left" ? Spot.Of(-1.0, 0)
            : directionKey == "right" ? Spot.Of(1, 0) : null;
    }

    // --- the others ---

    /// <summary>
    /// Eases each toward where the page last said they are, about as fast as
    /// the player walks: their places come at the pace of steps, not of frames.
    /// </summary>
    private void UpdateRemotes(double deltaMs)
    {
        double rate = deltaMs / _stepDurationMs;
        Rows<Person> remotes = _remotes.Values();
        for (int i = 0; i < remotes.Count; i++)
        {
            Person remote = remotes[i];
            double dx = remote.TileX - remote.RenderX;
            double dy = remote.TileY - remote.RenderY;
            // There, or so far that it was a door or a late arrival, no walk
            if ((Math.Abs(dx) < 0.01 && Math.Abs(dy) < 0.01) || Math.Abs(dx) > 3 || Math.Abs(dy) > 3)
            {
                remote.RenderX = remote.TileX;
                remote.RenderY = remote.TileY;
                continue;
            }

            double far = Js.Hypot(dx, dy);
            double part = Math.Min(1, rate / 3.5 * Math.Max(1, 1.5 * far) / far);
            remote.RenderX += dx * part;
            remote.RenderY += dy * part;
        }
    }

    private static double Lerp(double a, double b, double t)
    {
        return a + ((b - a) * t);
    }

    private static double EaseInOutQuad(double t)
    {
        return t < 0.5 ? 2 * t * t : 1 - (Math.Pow((-2.0 * t) + 2, 2) / 2);
    }
}
