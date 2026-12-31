using System;

namespace Village;

/// <summary>
/// The butterflies, besides their pictures (fauna-butterfly.js): how they fly,
/// where they settle on a member, and how they are gone into their tree.
///
/// Where one is on the map stays as the time says. What is changed here is
/// only seen: a few pixels around that place, whole ones of the artwork.
/// </summary>
internal sealed class Butterfly : AnimalScript
{
    private const double Pixel = 1.0 / 16;
    /// <summary>Where the foot of an animal is in its tile, as in Animals.</summary>
    private const double Foot = 0.85;
    /// <summary>How long it takes to be off, and to have come down on its flower, in ms, and how fast it shifts on a member, in pixels a ms.</summary>
    private const double OffMs = 250, DownMs = 700, Shift = 0.02;
    /// <summary>Near its tree it fades, over that many tiles.</summary>
    private const double Hides = 1.25;
    /// <summary>Those that near each other are on the same member, in tiles.</summary>
    private const double Together = 1.5;

    /// <summary>
    /// On a member, in pixels from where the server has it land, over their
    /// head: the flower they hold, their head, their other side, the leaves,
    /// between the first two. The first to come has the flower. Five live on
    /// the commons, and whoever walks across with one has them all.
    /// </summary>
    private static readonly Rows<double> s_perchRight = Rows.Of(9.0, -1.0, -6.0, 14.0, 4.0), s_perchLow = Rows.Of(6.0, 5.0, 8.0, 12.0, 2.0);

    private readonly Table<string, Flight> _last = new Table<string, Flight>();

    private sealed class Flight
    {
        /// <summary>`Air`: how much it flies, 0 to 1. `Right`, `Low`: how far it has shifted to its perch.</summary>
        public readonly double Now, X, Y, Air, Right, Low;
        /// <summary>Its place on a member, or -1.</summary>
        public readonly int Perch;

        public Flight(double now, double x, double y, double air, int perch, double right, double low)
        {
            Now = now;
            X = x;
            Y = y;
            Air = air;
            Perch = perch;
            Right = right;
            Low = low;
        }
    }

    private static double Whole(double tiles) => Js.Round(tiles / Pixel) * Pixel;

    private static double Toward(double value, double wanted, double step)
    {
        return value < wanted ? Math.Min(wanted, value + step) : Math.Max(wanted, value - step);
    }

    /// <summary>Its place on the member it came to: the one it has, or the first that is free when it has none or another one was there before.</summary>
    private int PerchOf(string id, int had, double x, double y)
    {
        Rows<string> ids = _last.Keys();
        Group<int> taken = new Group<int>();
        bool before = false;
        for (int i = 0; i < ids.Count; i++)
        {
            string other = ids[i];
            Flight was = Raw.Sure(_last.Get(other));
            if (other != id && was.Perch >= 0 && Js.Hypot(was.X - x, was.Y - y) < Together)
            {
                taken.Add(was.Perch);
                before = before || (was.Perch == had && Raw.Before(other, id));
            }
        }

        if (had >= 0 && !before)
        {
            return had;
        }

        for (int n = 0; n < s_perchRight.Count; n++)
        {
            if (!taken.Has(n))
            {
                return n;
            }
        }

        return 0;
    }

    public override void Place(AnimalSeen state, Animal one, double now)
    {
        double x = state.X, y = state.Y, wantsAir = Goes(state.Doing) ? 1 : 0;
        Flight was = _last.Get(one.Id) ?? new Flight(now, x, y, wantsAir, -1, 0, 0);
        double passed = Math.Max(0, now - was.Now);
        double air = Toward(was.Air, wantsAir, passed / (wantsAir == 1 ? OffMs : DownMs));
        // It keeps its place while it follows somebody
        int perch = state.Doing == "called" ? PerchOf(one.Id, was.Perch, x, y) : state.Doing == "come" ? was.Perch : -1;
        double right = Toward(was.Right, perch < 0 ? 0 : s_perchRight[perch], passed * Shift);
        double low = Toward(was.Low, perch < 0 ? 0 : s_perchLow[perch], passed * Shift);
        _last.Set(one.Id, new Flight(now, x, y, air, perch, right, low));

        state.Alpha = Math.Min(1, Js.Hypot(x - one.Home[0], y - one.Home[1]) / Hides);
        // Never a straight line: a slow swing and a quick one, across and up, that do not fall together
        double t = now + (one.Seed % 60000);
        double across = (air * ((5 * Math.Sin(t / 310)) + (4 * Math.Sin(t / 131)))) + right;
        double down = (air * ((4 * Math.Sin(t / 233)) + (4 * Math.Sin(t / 97)))) + low;
        state.X = Whole(x + (across * Pixel));
        state.High = y + Foot - Whole(y + Foot - state.High + (down * Pixel));
        // Wings beat until it has come down
        state.Pose = "butterfly." + one.Look + (air > 0 ? ".fly" : ".sit");
    }
}
