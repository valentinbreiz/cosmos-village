using System;

namespace Village;

/// <summary>
/// What a game without a pointer asks beside the rest: in build mode what a stick points at (game/Play/Aim), and the camera that
/// follows it; and which way one goes (game/Play/Around). The page calls nothing of this.
/// </summary>
public sealed partial class Engine
{
    /// <summary>The number the stick has as a pointer: no mouse nor finger has it.</summary>
    private const double StickPointer = -1;
    /// <summary>How near the edge of what is seen one points before the camera moves, in tiles, and how slowly it gets there (ms).</summary>
    private const double Edge = 3, GlideMs = 90;

    /// <summary>The piece the tool that moves has in hand, or null.</summary>
    public Piece? Carried => _build.MovingObject;

    /// <summary>The way the player goes now, or would if nothing were there, or null.</summary>
    public string? Way => GetActiveDirectionKey();

    /// <summary>The middle of the base of what is in hand, from its place, or null for what goes by whole tiles.</summary>
    public Spot? MiddleHeld() => Bases.MiddleHeld(_build);

    /// <summary>One points there, in tiles. A stroke that was begun goes on to it.</summary>
    public void PointAt(double x, double y)
    {
        if (!_build.Enabled)
        {
            return;
        }

        _build.Aim = Spot.Of(x, y);
        HoverOver(x, y);
        if (_build.PointerId == StickPointer && IsStrokeBuildTool(_build.Tool))
        {
            ContinueStroke();
        }

        Follow(x, y);
    }

    /// <summary>The button is down there. `area`: for a whole rectangle, with a tool that paints.</summary>
    public void PointDown(bool area)
    {
        if (_build.Enabled && !_build.Submitting && _build.PointerId == null && _build.Aim != null)
        {
            BeginStroke(StickPointer, area);
        }
    }

    /// <summary>And up again: what was painted, or the tile that was chosen, is asked for.</summary>
    public void PointUp()
    {
        Map? map = GetCurrentMap();
        Spot? aim = _build.Aim;
        if (_build.PointerId != StickPointer || map == null || aim == null)
        {
            return;
        }

        Stroke? stroke = EndStroke();
        if (stroke != null)
        {
            Loose(SubmitBuildStroke(stroke));
        }
        else if (!IsStrokeBuildTool(_build.Tool))
        {
            Loose(SubmitBuildSelection(map, aim.X, aim.Y));
        }
    }

    /// <summary>One looks around: the camera goes that much further, in tiles, and no further than the map.</summary>
    public void LookFurther(double across, double down)
    {
        Map? map = GetCurrentMap();
        Person? player = EnsureLocalPlayerPosition(_currentMapId);
        if (_build.Enabled && map != null && player != null)
        {
            Spot goal = Goal();
            goal.X = Tiles.Clamp(goal.X + across, -player.TileX, map.Width - 1 - player.TileX);
            goal.Y = Tiles.Clamp(goal.Y + down, -player.TileY, map.Height - 1 - player.TileY);
        }
    }

    private Spot Goal()
    {
        Spot? offset = _build.CameraOffset;
        return _build.CameraGoal ??= Spot.Of(offset?.X ?? 0, offset?.Y ?? 0);
    }

    /// <summary>The camera goes as far as it must for that place not to be at the edge.</summary>
    private void Follow(double x, double y)
    {
        Person? player = EnsureLocalPlayerPosition(_currentMapId);
        if (player == null)
        {
            return;
        }

        double px = TilePixelSize();
        Spot goal = Goal();
        goal.X += Beyond(x - player.TileX - 0.5 - goal.X, _viewportWidth / px / 2);
        goal.Y += Beyond(y - player.TileY - 0.5 - goal.Y, _viewportHeight / px / 2);
    }

    /// <summary>How far that is out of what is seen around the middle, but for its edge.</summary>
    private static double Beyond(double far, double seen)
    {
        double room = seen - Math.Min(Edge, seen / 2);
        return far > room ? far - room : far < -room ? far + room : 0;
    }

    private void GlideCamera(double deltaMs)
    {
        Spot? goal = _build.CameraGoal, offset = _build.CameraOffset;
        if (!_build.Enabled || goal == null)
        {
            return;
        }

        offset ??= _build.CameraOffset = Spot.Of(0, 0);
        double rate = 1 - Math.Exp(-deltaMs / GlideMs);
        offset.X = Math.Abs(goal.X - offset.X) < 0.01 ? goal.X : offset.X + ((goal.X - offset.X) * rate);
        offset.Y = Math.Abs(goal.Y - offset.Y) < 0.01 ? goal.Y : offset.Y + ((goal.Y - offset.Y) * rate);
    }

    /// <summary>The tile a stick points at when there is nothing there to pick: nothing else would say where one is.</summary>
    private void DrawAim(Canvas ctx, double px)
    {
        Spot? aim = _build.Aim;
        if (aim == null)
        {
            return;
        }

        double left = (Math.Floor(aim.X) * px) - _renderCameraX, top = (Math.Floor(aim.Y) * px) - _renderCameraY;
        ctx.FillStyle = "rgba(255, 255, 255, 0.16)";
        ctx.StrokeStyle = "#ffffff";
        ctx.LineWidth = 3;
        ctx.FillRect(left, top, px, px);
        ctx.StrokeRect(left + 1.5, top + 1.5, px - 3, px - 3);
    }
}
