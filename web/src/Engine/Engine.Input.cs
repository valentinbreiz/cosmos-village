using System;
using System.Threading.Tasks;
using Transpose;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>The input of the engine: keys, a mouse, fingers, the wheel.</summary>
public sealed partial class Engine
{
    /// <summary>How far a finger goes before it steers rather than taps, in pixels.</summary>
    private const double TouchDeadzone = 18;

    private BottomHud? _bottomHudElements;

    private void OnResize()
    {
        ResizeCanvas();
        UpdateCamera();
        Draw();
    }

    // --- the keys ---

    private void OnKeyDown(Dom.KeyboardEvent e)
    {
        _sprints = e.shiftKey;
        if (e.code == "Space" && _build.Enabled && AcceptsInput(e))
        {
            e.preventDefault();
            _build.PanKey = true;
            return;
        }

        if (e.key == "Escape" && _build.Enabled && AcceptsInput(e))
        {
            _build.MovingObject = null;
            if (_build.Tool == "Move")
            {
                _build.Definition = null;
            }

            Draw();
            return;
        }

        string? direction = NormalizeMovementKey(e.key);
        if (direction == null || _build.Enabled || !AcceptsInput(e))
        {
            return;
        }

        e.preventDefault();
        bool isNewPress = !_keys.Has(direction);
        _keys.Add(direction);
        _lastDirectionKey = direction;
        if (isNewPress)
        {
            QueueMovement(GetActiveDirectionKey());
        }
    }

    /// <summary>Asks nothing of AcceptsInput: a key released after the focus moved away must still clear, or the player walks forever.</summary>
    private void OnKeyUp(Dom.KeyboardEvent e)
    {
        _sprints = e.shiftKey;
        if (e.code == "Space")
        {
            _build.PanKey = false;
        }

        string? direction = NormalizeMovementKey(e.key);
        if (direction == null)
        {
            return;
        }

        _keys.Drop(direction);
        if (_lastDirectionKey == direction)
        {
            _lastDirectionKey = GetActiveDirectionKey();
        }
    }

    /// <summary>normalizeMovementKey of engine/VillageHandheldControls.js: a key as a way, or null.</summary>
    private static string? NormalizeMovementKey(string key)
    {
        string lowered = EnginePage.Lower(key);
        if (lowered == "up" || lowered == "w" || lowered == "arrowup")
        {
            return "up";
        }

        if (lowered == "down" || lowered == "s" || lowered == "arrowdown")
        {
            return "down";
        }

        if (lowered == "left" || lowered == "a" || lowered == "arrowleft")
        {
            return "left";
        }

        return lowered == "right" || lowered == "d" || lowered == "arrowright" ? "right" : null;
    }

    /// <summary>
    /// The keys are heard from the whole window: not those one writes with
    /// elsewhere, nor any while the canvas does not show.
    /// </summary>
    private bool AcceptsInput(Dom.KeyboardEvent e)
    {
        return !_destroyed && !Tiles.IsTextInput(e.target) && EnginePage.IsShown(_canvas);
    }

    /// <summary>The way one goes now, or null. A finger wins over the keys.</summary>
    private string? GetActiveDirectionKey()
    {
        return _touch.Direction ?? Stride.WayOfKeys(_keys, _lastDirectionKey);
    }

    private void OnBlur()
    {
        _sprints = false;
        _build.Pan = null;
        _build.PanKey = false;
        RestoreOptimisticTerrain();
        _keys.Clear();
        _lastDirectionKey = null;
        _touch.Active = false;
        _touch.Direction = null;
        _pointers.Clear();
        _pinch.Active = false;
        _build.PointerId = null;
        _build.LastDragTile = null;
        _build.Stroke = null;
    }

    /// <summary>Each tick of the wheel multiplies the target of the zoom, which the loop glides to.</summary>
    private void OnWheel(Dom.WheelEvent e)
    {
        e.preventDefault();
        // A mouse that counts in lines goes about as far as a trackpad that counts in pixels
        double pixels = e.deltaMode == 1 ? e.deltaY * 33 : e.deltaY;
        SetTargetZoom(_targetZoom * Math.Exp(-pixels * 0.0012));
    }

    // --- the clicks ---

    /// <summary>A click right after a pointerup that did its work already, in the same place.</summary>
    [Name("isHandledPointerClick")]
    public static bool IsHandledPointerClick(Dom.PointerEvent e, HandledPointer? handled, double now)
    {
        return e.type == "click" && handled != null && now - handled.At < 500 &&
            Math.Abs(e.clientX - handled.X) < 1 && Math.Abs(e.clientY - handled.Y) < 1;
    }

    private async void OnClick(Dom.PointerEvent e)
    {
        if (IsHandledPointerClick(e, _build.HandledPointerUp, Js.Now()))
        {
            return;
        }

        Map? map = GetCurrentMap();
        if (map == null)
        {
            return;
        }

        Bounds rect = EnginePage.BoundsOf(_canvas);
        double px = TilePixelSize();
        // The camera the frame was drawn with, rounded: or a click is up to a
        // pixel beside what one sees
        double worldX = e.clientX - rect.Left + _renderCameraX;
        double worldY = e.clientY - rect.Top + _renderCameraY;
        double tileX = Math.Floor(worldX / px);
        double tileY = Math.Floor(worldY / px);

        if (_build.Enabled)
        {
            if (!IsStrokeBuildTool(_build.Tool))
            {
                await SubmitBuildSelection(map, worldX / px, worldY / px);
            }

            return;
        }

        Building? building = Js.As<Rows<Building>>(map.Buildings).Find(item => BuildingContainsTile(map, item, tileX, tileY));
        _selectedBuildingId = building != null ? building.Id : null;
        Plot? plot = building != null ? null : map.Plots?.Find(item =>
            tileX >= item.X &&
            tileX < item.X + item.Width &&
            tileY >= item.Y &&
            tileY < item.Y + item.Height);
        _selectedPlotId = plot != null ? plot.Id : null;
        // NotifySelection, written out: C# goes on from a task in a task one turn
        // later than JavaScript from a promise in a promise, and the page would
        // be told in another order when two things happen at once
        await Tell("OnBuildingSelected", () => _host.OnBuildingSelected(_selectedBuildingId, map.Id));
        await Tell("OnPlotSelected", () => _host.OnPlotSelected(_selectedPlotId, map.Id));
        await Task.CompletedTask;
        string? objectId = building != null ? null : FindBuildObjectAt(map, worldX / px, worldY / px)?.Id;
        await Tell("OnObjectSelected", () => _host.OnObjectSelected(objectId, map.Id,
            e.clientX - rect.Left, e.clientY - rect.Top, worldX / px, worldY / px, px));
        Draw();
    }

    // --- the pointers ---

    /// <summary>The joystick springs up where the finger lands: it works in either hand and covers nothing one looks at.</summary>
    private void OnPointerDown(Dom.PointerEvent e)
    {
        if (_build.Enabled && (_build.Tool == "Pan" || _build.PanKey || e.button == 1))
        {
            _build.Pan = new Pan();
            _build.Pan.PointerId = e.pointerId;
            _build.Pan.X = e.clientX;
            _build.Pan.Y = e.clientY;
            _build.CameraOffset ??= Spot.Of(0, 0);
            TryCapture(e.pointerId);
            return;
        }

        if (_build.Enabled)
        {
            BeginBuildPointer(e);
            return;
        }

        if (Js.As<string>(e.pointerType) == "mouse")
        {
            return;
        }

        _showTouchControls = true;
        _pointers.Set(e.pointerId, Spot.Of(e.clientX, e.clientY));
        TryCapture(e.pointerId);

        // A second finger makes a pinch of it: one steers no more, and letting
        // go is not a tap
        if (_pointers.Count == 2)
        {
            _pinch.Active = true;
            _pinch.StartDistance = PinchDistance();
            _pinch.StartZoom = _targetZoom;
            _touch.Active = false;
            _touch.Direction = null;
            _touch.Moved = true;
            return;
        }

        if (_pinch.Active)
        {
            return;
        }

        _touch.Active = true;
        _touch.PointerId = e.pointerId;
        _touch.OriginX = e.clientX;
        _touch.OriginY = e.clientY;
        _touch.Dx = 0;
        _touch.Dy = 0;
        _touch.Moved = false;
        _touch.Direction = null;

        // A finger on the resting joystick takes hold of it there, as of a pad
        // that does not move
        Bounds rect = EnginePage.BoundsOf(_canvas);
        Spot anchor = GetTouchStickAnchor();
        double anchorX = rect.Left + anchor.X;
        double anchorY = rect.Top + anchor.Y;
        if (Js.Hypot(e.clientX - anchorX, e.clientY - anchorY) <= 58)
        {
            _touch.OriginX = anchorX;
            _touch.OriginY = anchorY;
        }
    }

    private void BeginBuildPointer(Dom.PointerEvent e)
    {
        if (e.button != 0 || _build.Submitting || _build.PointerId != null)
        {
            return;
        }

        UpdateBuildHover(e);
        _build.PointerId = e.pointerId;
        _build.LastDragTile = HoveredTile();
        TryCapture(e.pointerId);
        Spot? first = _build.LastDragTile;
        if (!IsStrokeBuildTool(_build.Tool) || first == null)
        {
            return;
        }

        Map? map = GetCurrentMap();
        if (map == null)
        {
            return;
        }

        Stroke stroke = new Stroke();
        stroke.SelectionKey = _build.SelectionKey;
        stroke.Area = e.shiftKey;
        stroke.Origin = Spot.Of(first.X, first.Y);
        _build.Stroke = stroke;
        AddBuildStrokeCell(map, first.X, first.Y);
        if (_build.Tool == "Paint")
        {
            stroke.OptimisticToken = ApplyOptimisticTerrainStroke(stroke);
        }
    }

    /// <summary>Where the pointer is in build mode, or null.</summary>
    private Spot? HoveredTile()
    {
        return _build.HoverX == null || _build.HoverY == null ? null : Spot.Of(_build.HoverX ?? 0, _build.HoverY ?? 0);
    }

    private void OnPointerMove(Dom.PointerEvent e)
    {
        Pan? pan = _build.Pan;
        if (pan != null && pan.PointerId == e.pointerId)
        {
            e.preventDefault();
            double px = TilePixelSize();
            Spot offset = Js.As<Spot>(_build.CameraOffset);
            offset.X += (pan.X - e.clientX) / px;
            offset.Y += (pan.Y - e.clientY) / px;
            pan.X = e.clientX;
            pan.Y = e.clientY;
            UpdateCamera();
            Draw();
            return;
        }

        if (_build.Enabled)
        {
            UpdateBuildHover(e);
            if (e.pointerId == _build.PointerId && IsStrokeBuildTool(_build.Tool))
            {
                ContinueStroke();
            }

            e.preventDefault();
            return;
        }

        Spot? tracked = _pointers.Get(e.pointerId);
        if (tracked != null)
        {
            tracked.X = e.clientX;
            tracked.Y = e.clientY;
        }

        // Two fingers set the target of the zoom by how far apart they are
        if (_pinch.Active)
        {
            if (tracked == null || _pointers.Count < 2)
            {
                return;
            }

            e.preventDefault();
            SetTargetZoom(_pinch.StartZoom * (PinchDistance() / _pinch.StartDistance));
            return;
        }

        if (!_touch.Active || e.pointerId != _touch.PointerId)
        {
            return;
        }

        e.preventDefault();
        _touch.Dx = e.clientX - _touch.OriginX;
        _touch.Dy = e.clientY - _touch.OriginY;
        if (Js.Hypot(_touch.Dx, _touch.Dy) < TouchDeadzone)
        {
            _touch.Direction = null;
            return;
        }

        _touch.Moved = true;
        string next = Stride.WayOfFinger(_touch.Dx, _touch.Dy);
        _touch.Far = Stride.IsFar(_touch.Dx, _touch.Dy);
        if (next != _touch.Direction)
        {
            _touch.Direction = next;
            QueueMovement(next);
        }
    }

    /// <summary>The pointer moved while a stroke of the ground or of walls is drawn.</summary>
    private void ContinueStroke()
    {
        Spot? next = HoveredTile();
        Map? map = GetCurrentMap();
        Stroke? stroke = _build.Stroke;
        if (next == null || map == null || stroke == null)
        {
            return;
        }

        Spot? last = _build.LastDragTile;
        if (stroke.Area)
        {
            if (last == null || last.X != next.X || last.Y != next.Y)
            {
                ReplaceBuildStrokeArea(map, stroke.Origin, next);
                if (_build.Tool == "Paint")
                {
                    RestoreOptimisticTerrain();
                    stroke.OptimisticToken = ApplyOptimisticTerrainStroke(stroke);
                }
            }
        }
        else
        {
            AddBuildStrokeLine(map, last, next);
            if (_build.Tool == "Paint")
            {
                stroke.OptimisticToken = ApplyOptimisticTerrainStroke(stroke);
            }
        }

        _build.LastDragTile = next;
    }

    private void OnPointerUp(Dom.PointerEvent e)
    {
        if (_build.Pan != null && _build.Pan.PointerId == e.pointerId)
        {
            _build.Pan = null;
            _build.HandledPointerUp = HandledAt(e);
            TryRelease(e.pointerId);
            return;
        }

        if (_build.Enabled)
        {
            EndBuildPointer(e);
            return;
        }

        _pointers.Drop(e.pointerId);
        TryRelease(e.pointerId);

        if (_pinch.Active)
        {
            // The finger that stays does not steer again: where it landed says
            // nothing any more
            if (_pointers.Count < 2)
            {
                _pinch.Active = false;
            }

            return;
        }

        if (!_touch.Active || e.pointerId != _touch.PointerId)
        {
            return;
        }

        bool wasTap = !_touch.Moved;
        _touch.Active = false;
        _touch.PointerId = null;
        _touch.Direction = null;

        // A tap is a click: it is for whatever is under it
        if (wasTap)
        {
            OnClick(e);
        }
    }

    private void EndBuildPointer(Dom.PointerEvent e)
    {
        if (e.pointerId != _build.PointerId)
        {
            return;
        }

        Stroke? stroke = _build.Stroke;
        _build.PointerId = null;
        _build.LastDragTile = null;
        _build.Stroke = null;
        TryRelease(e.pointerId);
        if (stroke != null)
        {
            if (e.type == "pointercancel")
            {
                RestoreOptimisticTerrain();
                Draw();
            }
            else
            {
                Loose(SubmitBuildStroke(stroke));
            }
        }
        else if (e.type != "pointercancel" && !IsStrokeBuildTool(_build.Tool))
        {
            OnClick(e);
            _build.HandledPointerUp = HandledAt(e);
        }

        if (Js.As<string>(e.pointerType) == "touch")
        {
            _build.HoverX = null;
            _build.HoverY = null;
            Draw();
        }
    }

    private static HandledPointer HandledAt(Dom.PointerEvent e)
    {
        HandledPointer handled = new HandledPointer();
        handled.X = e.clientX;
        handled.Y = e.clientY;
        handled.At = Js.Now();
        return handled;
    }

    /// <summary>How far apart the first two fingers are, one pixel at least.</summary>
    private double PinchDistance()
    {
        Rows<Spot> fingers = _pointers.Values();
        Spot a = fingers[0], b = fingers[1];
        return Math.Max(1, Js.Hypot(a.X - b.X, a.Y - b.Y));
    }

    /// <summary>A pointer that a script made cannot be captured: one steers all the same.</summary>
    private void TryCapture(double pointerId)
    {
        try
        {
            EnginePage.Capture(_canvas, pointerId);
        }
        catch (Exception)
        {
        }
    }

    private void TryRelease(double pointerId)
    {
        try
        {
            EnginePage.Release(_canvas, pointerId);
        }
        catch (Exception)
        {
        }
    }

    /// <summary>The tile under a pointer, the nearest one of the map when it is outside.</summary>
    private Spot PointerTile(Dom.PointerEvent e, Map map)
    {
        Bounds rect = EnginePage.BoundsOf(_canvas);
        double px = TilePixelSize();
        return Spot.Of(
            Tiles.Clamp(Math.Floor((e.clientX - rect.Left + _renderCameraX) / px), 0, map.Width - 1),
            Tiles.Clamp(Math.Floor((e.clientY - rect.Top + _renderCameraY) / px), 0, map.Height - 1));
    }

    // --- the resting joystick ---

    /// <summary>Where it is on the canvas: at the bottom left, over whatever covers the foot of it.</summary>
    private Spot GetTouchStickAnchor()
    {
        double bottomInset = GetBottomHudInset();
        return Spot.Of(84, _viewportHeight - bottomInset - 84);
    }

    /// <summary>How much of the canvas, from its foot, the page covers with a line to write or a hint.</summary>
    private double GetBottomHudInset()
    {
        object? host = EnginePage.ParentOf(_canvas);
        if (host == null)
        {
            return 0;
        }

        BottomHud? elements = _bottomHudElements;
        if (elements == null || elements.Host != host || IsGone(elements.List[0]) || IsGone(elements.List[1]))
        {
            elements = new BottomHud(host, Rows.Of(
                EnginePage.Find(host, ":scope > .village-chat-composer"),
                EnginePage.Find(host, ":scope > .village-movement-hint")));
            _bottomHudElements = elements;
        }

        double canvasBottom = EnginePage.BoundsOf(_canvas).Bottom;
        double bottom = 0;
        for (int i = 0; i < elements.List.Count; i++)
        {
            HudPiece? element = elements.List[i];
            if (element != null)
            {
                bottom = Math.Max(bottom, canvasBottom - element.GetBounds().Top);
            }
        }

        return Tiles.Clamp(bottom, 0, _viewportHeight * 0.4);
    }

    private static bool IsGone(HudPiece? element)
    {
        return element != null && !element.IsConnected;
    }
}
