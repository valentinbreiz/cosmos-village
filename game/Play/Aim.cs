using System;

namespace Village;

/// <summary>
/// Where one points on the map with a stick, in place of a pointer, in build
/// mode or with a piece one carries: from tile to tile, a piece in hand by its
/// own place. The engine does with it what it does with a mouse.
/// </summary>
public sealed class Aim
{
    /// <summary>A step of a piece that is put with care, in tiles: the server's own. And how far the camera goes at each step.</summary>
    private const double Quarter = 0.25, Look = 2;

    private readonly Engine _engine;
    private readonly Func<Map> _where;
    private readonly Func<LivePlace> _here;
    /// <summary>The map one points on, or "" when one has not since build mode opened. There, a tile, or the place of the piece in hand.</summary>
    private string _map = "";
    private double _x, _y;
    private string _tool = Builder.Look;

    /// <summary>`where`: the map one stands on. `here`: where on it.</summary>
    public Aim(Engine engine, Func<Map> where, Func<LivePlace> here)
    {
        _engine = engine;
        _where = where;
        _here = here;
    }

    /// <summary>The stick is for the map now, not for the panel.</summary>
    public bool IsOn { get; private set; }

    /// <summary>One points with that tool, and that in hand: where one did last, or before one's feet.</summary>
    internal void Begin(string tool, BuildChoice? item)
    {
        Map map = _where();
        if (_map != map.Id)
        {
            LivePlace here = _here();
            _map = map.Id;
            GoTo(Math.Floor(here.X), Math.Floor(here.Y) + 1);
        }

        // A house goes nowhere but on one's own parcel
        Plot? own = item != null && item.IsHouse ? Houses.OwnOn(map) : null;
        if (own != null && !Houses.Within(own, _x, _y))
        {
            GoTo(own.X + Math.Floor(own.Width / 2), own.Y + Math.Floor(own.Height / 2));
        }

        IsOn = true;
        _tool = tool;
        Point();
    }

    /// <summary>One has that piece in hand, which the engine has too: it stays where it stands until one moves.</summary>
    internal void Carry(Piece piece)
    {
        _map = _where().Id;
        _tool = Builder.Shift;
        IsOn = true;
        GoTo(piece.X, piece.Y);
        Point();
    }

    internal void End() => IsOn = false;

    /// <summary>Build mode closed: the next time, from where one is.</summary>
    internal void Forget()
    {
        IsOn = false;
        _map = "";
    }

    private void GoTo(double x, double y)
    {
        Map map = _where();
        _x = Math.Max(0, Math.Min(x, map.Width - 1));
        _y = Math.Max(0, Math.Min(y, map.Height - 1));
    }

    private void Point()
    {
        if (_tool == Builder.Look)
        {
            return;
        }

        Spot? middle = _engine.MiddleHeld();
        if (middle == null)
        {
            _engine.PointAt(Math.Floor(_x) + 0.5, Math.Floor(_y) + 0.5);
        }
        else
        {
            _engine.PointAt(_x + middle.X, _y + middle.Y);
        }
    }

    /// <summary>A step that way: -1, 0 or 1 across, and down. `slow`: a piece goes by quarters of a tile.</summary>
    public void Move(int across, int down, bool slow)
    {
        if (!IsOn || (across == 0 && down == 0))
        {
            return;
        }

        if (_tool == Builder.Look)
        {
            _engine.LookFurther(across * Look, down * Look);
            return;
        }

        double step = slow && _engine.MiddleHeld() != null ? Quarter : 1;
        GoTo(_x + (across * step), _y + (down * step));
        Point();
    }

    /// <summary>The button is down. `area`: the one for a rectangle, which only paints.</summary>
    public void Press(bool area)
    {
        if (IsOn && _tool != Builder.Look && (!area || _tool == Builder.Ground || _tool == Builder.Fence))
        {
            _engine.PointDown(area);
        }
    }

    /// <summary>And up again.</summary>
    public void Release()
    {
        if (!IsOn)
        {
            return;
        }

        Piece? before = _engine.Carried;
        _engine.PointUp();
        Piece? taken = _engine.Carried;
        if (taken != null && before == null)
        {
            // It stays where it stood until one moves
            GoTo(taken.X, taken.Y);
            Point();
        }
    }
}
