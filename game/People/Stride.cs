using System;

namespace Village;

/// <summary>How one walks (stride.js): eight ways, a sprint, by quarters of a tile.</summary>
public static class Stride
{
    private const double Quarter = 0.25;
    private const double Sprint = 1.75;
    /// <summary>And after a meal.</summary>
    private const double Fed = 1.3;
    /// <summary>How far the finger goes before one sprints, in pixels.</summary>
    private const double Far = 64;

    private static double s_fed;
    private static bool s_hungry;

    private static readonly Table<string, Spot> s_ways = Ways();
    private static readonly Rows<string> s_round = Rows.Of("right", "down-right", "down", "down-left", "left", "up-left", "up", "up-right");

    private static Table<string, Spot> Ways()
    {
        Table<string, Spot> ways = new Table<string, Spot>();
        ways.Set("up", new Spot { X = 0, Y = -1 });
        ways.Set("down", new Spot { X = 0, Y = 1 });
        ways.Set("left", new Spot { X = -1, Y = 0 });
        ways.Set("right", new Spot { X = 1, Y = 0 });
        ways.Set("up-left", new Spot { X = -1, Y = -1 });
        ways.Set("up-right", new Spot { X = 1, Y = -1 });
        ways.Set("down-left", new Spot { X = -1, Y = 1 });
        ways.Set("down-right", new Spot { X = 1, Y = 1 });
        return ways;
    }

    /// <summary>One ate: they walk faster for so many seconds more.</summary>
    public static void Hasten(double seconds, double? now = null)
    {
        s_fed = (now ?? Js.Now()) + (1000 * seconds);
    }

    /// <summary>Nobody sprints on an empty stomach.</summary>
    public static void Starve(bool empty)
    {
        s_hungry = empty;
    }

    /// <summary>The way the keys held lead, or null. Of two that are opposite, the last one pressed, or neither when it is another.</summary>
    public static string? WayOfKeys(Group<string> held, string? last)
    {
        string? down = OneOf(held, last, "up", "down");
        string? across = OneOf(held, last, "left", "right");
        if (down == null)
        {
            return across;
        }

        return across == null ? down : down + "-" + across;
    }

    private static string? OneOf(Group<string> held, string? last, string a, string b)
    {
        if (held.Has(a) && held.Has(b))
        {
            return last == a || last == b ? last : null;
        }

        return held.Has(a) ? a : held.Has(b) ? b : null;
    }

    /// <summary>The way a finger leads, that far from where it landed: the nearest of eight.</summary>
    public static string WayOfFinger(double dx, double dy)
    {
        return s_round[Js.Int(Js.Round(Math.Atan2(dy, dx) / (Math.PI / 4)) + 8) % 8];
    }

    /// <summary>Whether a finger that far from where it landed sprints.</summary>
    public static bool IsFar(double dx, double dy)
    {
        return Js.Hypot(dx, dy) > Far;
    }

    /// <summary>
    /// Where a step that way leads, or null when it is blocked. A slant needs
    /// both its sides free. When they are not one goes along what is in the way.
    /// </summary>
    public static Spot? StepFrom(string way, double x, double y, Func<double, double, bool> walkable)
    {
        Spot? to = s_ways.Get(way);
        if (to == null)
        {
            return null;
        }

        if (to.X == 0 || to.Y == 0)
        {
            return At(x, y, to.X, to.Y, walkable);
        }

        Spot? beside = At(x, y, to.X, 0, walkable);
        Spot? above = At(x, y, 0, to.Y, walkable);
        Spot? slant = beside != null && above != null ? At(x, y, to.X, to.Y, walkable) : null;
        return slant ?? beside ?? above;
    }

    private static Spot? At(double x, double y, double dx, double dy, Func<double, double, bool> walkable)
    {
        double toX = x + (dx * Quarter), toY = y + (dy * Quarter);
        return walkable(toX, toY) ? new Spot { X = toX, Y = toY } : null;
    }

    /// <summary>How long that step takes when one of a quarter in a line takes `walk` ms: a slant is longer.</summary>
    public static double StepMs(double walk, Spot from, Spot to, bool sprints, double? now = null)
    {
        double length = Js.Hypot(to.X - from.X, to.Y - from.Y) / Quarter;
        return walk * length / (sprints && !s_hungry ? Sprint : 1) / ((now ?? Js.Now()) < s_fed ? Fed : 1);
    }
}
