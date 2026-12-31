using System;

namespace Village;

/// <summary>
/// What the picture of a spider does not show (fauna-spider.js): the thread
/// above it, as long as it let itself down, and how it goes out of sight at
/// the top.
///
/// Its spots are the corner it minds people from, and its home is where it is
/// seen (fauna/spider.py says why): it is drawn there whatever it does, and
/// only goes up and down.
/// </summary>
internal sealed class Spider : AnimalScript
{
    private const double Tile = 16;
    /// <summary>The thread of the picture starts this high over its foot, one pixel wide, of two greys in turn, the second at an even height.</summary>
    private const double Thread = 26, Left = -1;
    /// <summary>How far above its highest place it is gone, in pixels.</summary>
    private const double Slips = 6;

    private static readonly Rows<string> s_greys = Rows.Of("#bab0b9", "#aea4af");

    /// <summary>No hearts: it climbs away.</summary>
    internal Spider() : base(true, 0)
    {
    }

    /// <summary>How far under its home it is, in pixels.</summary>
    private static double Below(AnimalSeen state, Animal one) => (one.Home[2] - state.High) * Tile;

    public override void Place(AnimalSeen state, Animal one, double now)
    {
        state.X = one.Home[0];
        state.Y = one.Home[1];
        // The picture cannot be cut where the wall ends: it fades before it gets
        // there, faster than it climbs, or its thread is seen over the wall
        state.Alpha = Raw.Squared(Math.Max(0, Math.Min(1, Below(state, one) / Slips)));
    }

    public override void Over(AnimalPen pen, AnimalSeen state, Animal one, double now)
    {
        double far = Thread - Slips + Js.Round(Below(state, one));
        for (double up = Thread + 1; up <= far; up++)
        {
            pen.Dot(Left, -up, 1, 1, s_greys[Js.Int((up + 1) % 2)]);
        }
    }
}
