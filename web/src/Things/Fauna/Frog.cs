using System;

namespace Village;

/// <summary>
/// The frogs (fauna-frog.js): what their one picture, sitting, does not show.
/// The leap, the dive with its rings, the head out of the water, and the
/// throat of one that croaks.
///
/// The water of the pond is one flat colour: what is under it is painted over
/// with that colour.
/// </summary>
internal sealed class Frog : AnimalScript
{
    private const string Water = "#3ca3b2", Foam = "#c9f1ee", Rings = "#8fd6da", Line = "#3a3a50";
    /// <summary>A dive: the leap takes this much of the way's time, the rings the rest.</summary>
    private const double Leap = 0.5;
    /// <summary>Tiles in one leap, as `hop` of fauna/frog.py.</summary>
    private const double Longest = 3.3;
    /// <summary>The hours it croaks at. In the rain, at any hour.</summary>
    private const double Dusk = 20, Dawn = 6;
    /// <summary>So many in a row.</summary>
    private const double Croaks = 3, CroakMs = 420;
    private const double DaySeconds = Sky.DayMs / 1000, SpellSeconds = Sky.SpellMs / 1000;
    /// <summary>The pier in the pond: its first and last column, and its first row.</summary>
    private const double PierLeft = 72, PierRight = 73, PierTop = 64;

    /// <summary>Look -> its throat, and the shade under it.</summary>
    private static readonly Table<string, Rows<string>> s_throats = Throats();
    /// <summary>The water of the pond by row, first and last tile (forest_plan.py).</summary>
    private static readonly Table<double, Rows<double>> s_pond = Pond();
    private static readonly Rows<double> s_fills = Rows.Of(1.0, 2.0, 2.0, 1.0, 0.0);

    private static Table<string, Rows<string>> Throats()
    {
        Table<string, Rows<string>> throats = new Table<string, Rows<string>>();
        throats.Set("1", Rows.Of("#dceca0", "#9bc246"));
        throats.Set("2", Rows.Of("#b7ffee", "#50a7e8"));
        throats.Set("3", Rows.Of("#fff0b4", "#f2b22b"));
        throats.Set("4", Rows.Of("#ece4b4", "#b48f54"));
        return throats;
    }

    private static Table<double, Rows<double>> Pond()
    {
        Table<double, Rows<double>> pond = new Table<double, Rows<double>>();
        pond.Set(55, Rows.Of(68.0, 70.0));
        pond.Set(56, Rows.Of(68.0, 70.0));
        pond.Set(57, Rows.Of(64.0, 70.0));
        pond.Set(58, Rows.Of(63.0, 73.0));
        pond.Set(59, Rows.Of(62.0, 75.0));
        pond.Set(60, Rows.Of(62.0, 76.0));
        pond.Set(61, Rows.Of(63.0, 77.0));
        pond.Set(62, Rows.Of(63.0, 77.0));
        pond.Set(63, Rows.Of(63.0, 78.0));
        pond.Set(64, Rows.Of(63.0, 79.0));
        pond.Set(65, Rows.Of(64.0, 79.0));
        pond.Set(66, Rows.Of(67.0, 78.0));
        pond.Set(67, Rows.Of(74.0, 76.0));
        return pond;
    }

    private static bool Same(Rows<double> a, Rows<double> b) => a[0] == b[0] && a[1] == b[1];

    /// <summary>Whether that is one of its own places.</summary>
    private static bool IsOwn(Animal one, Rows<double> at)
    {
        if (Same(one.Home, at))
        {
            return true;
        }

        for (int i = 0; i < one.Spots.Count; i++)
        {
            if (Same(one.Spots[i], at))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsWet(Rows<double> at)
    {
        double column = Math.Floor(at[0] + 0.5), row = Math.Floor(at[1] + 0.5);
        Rows<double>? water = s_pond.Get(row);
        return water != null && water[0] <= column && column <= water[1] && !(row >= PierTop && PierLeft <= column && column <= PierRight);
    }

    public override void Place(AnimalSeen state, Animal one, double now)
    {
        AnimalState life = Animals.StateAt(one);
        Rows<double> from = life.From, to = life.To;
        double part = life.Part;
        state.Deep = 0;
        if (part >= 1 || !Goes(life.Doing))
        {
            if (life.Doing == "sleep" || (IsWet(to) && !IsOwn(one, to)))
            {
                state.Deep = 1;
            }

            return;
        }

        bool dives = Same(one.Home, to), rises = Same(one.Home, from);
        double k = dives ? part / Leap : rises ? (part - 1 + Leap) / Leap : part;
        state.High = 0;
        if ((dives && k >= 1) || (rises && k <= 0))
        {
            state.X = one.Home[0];
            state.Y = one.Home[1];
            state.Deep = dives ? 2 : 1;
            state.Gone = dives ? (part - Leap) / (1 - Leap) : part / (1 - Leap);
            return;
        }

        double far = Js.Hypot(to[0] - from[0], to[1] - from[1]), leaps = Math.Max(1, Js.Round(far / Longest));
        state.X = from[0] + ((to[0] - from[0]) * k);
        state.Y = from[1] + ((to[1] - from[1]) * k);
        state.High = Math.Min(1.1, 0.3 + (far / leaps * 0.25)) * Math.Abs(Math.Sin(Math.PI * k * leaps));
    }

    /// <summary>A ring on the water around (0, y), `r` pixels to each side.</summary>
    private static void Ring(AnimalPen pen, double y, double r, double alpha)
    {
        double flat = Math.Max(1, Js.Round(r * 0.45));
        for (double down = -flat; down <= flat; down++)
        {
            double x = Js.Round(r * Math.Sqrt(1 - Raw.Squared(down / (flat + 0.6))));
            if (Math.Abs(down) == flat)
            {
                pen.Dot(-x, y + down, (2 * x) + 1, 1, Rings, alpha);
            }
            else
            {
                pen.Dot(-x, y + down, 1, 1, Rings, alpha);
                pen.Dot(x, y + down, 1, 1, Rings, alpha);
            }
        }
    }

    /// <summary>How full its throat is, 0 to 2, at this moment.</summary>
    private static double Throat(Animal one)
    {
        double at = Animals.Clock(), hour = at % DaySeconds / DaySeconds * 24;
        bool rains = Sky.WeatherOf(Math.Floor(at / SpellSeconds)) != Sky.Fair;
        if (!rains && hour < Dusk && hour >= Dawn)
        {
            return 0;
        }

        // Each at its own moment, so that they answer one another, and more of them when it rains
        double every = rains ? 5000 : 8000, ms = (at * 1000) + (one.Seed % every), into = ms % every;
        if (into > Croaks * CroakMs || Sky.Chance(Math.Floor(ms / every), one.Seed + 3) < 0.25)
        {
            return 0;
        }

        return s_fills[Js.Int(Math.Floor(into % CroakMs / CroakMs * 5))];
    }

    public override void Over(AnimalPen pen, AnimalSeen state, Animal one, double now)
    {
        double deep = state.Deep ?? 0;
        if (deep != 0)
        {
            Wade(pen, deep, state.Gone);
            return;
        }

        double full = state.Doing == "rest" ? Throat(one) : 0;
        if (full == 0)
        {
            return;
        }

        // Under its eyes, which stay seen
        Rows<string> throat = Raw.Sure(s_throats.Get(one.Look));
        string pale = throat[0], shade = throat[1];
        if (full == 1)
        {
            pen.Dot(-5.0, -7.0, 3, 2, pale);
            pen.Dot(-4.0, -5.0, 2, 1, shade);
            return;
        }

        pen.Dot(-6.0, -7.0, 1, 2, Line);
        pen.Dot(-5.0, -8.0, 1, 1, Line);
        pen.Dot(-5.0, -5.0, 1, 1, Line);
        pen.Dot(-4.0, -4.0, 3, 1, Line);
        pen.Dot(-1.0, -5.0, 1, 1, Line);
        pen.Dot(-4.0, -8.0, 3, 1, pale);
        pen.Dot(-5.0, -7.0, 5, 2, pale);
        pen.Dot(-2.0, -6.0, 2, 1, shade);
        pen.Dot(-4.0, -5.0, 3, 1, shade);
        // And what is heard of it
        Sound(pen, -9.0, -8.0, 2);
        Sound(pen, -12.0, -9.0, 4);
    }

    private static void Sound(AnimalPen pen, double x, double y, double h)
    {
        pen.Dot(x, y, 1, h, Foam, 0.6);
        pen.Dot(x + 1, y - 1, 1, 1, Foam, 0.6);
        pen.Dot(x + 1, y + h, 1, 1, Foam, 0.6);
    }

    /// <summary>In the water, down to the eyes or to nothing. A pixel more on each side: the picture and a dot are not rounded alike.</summary>
    private static void Wade(AnimalPen pen, double deep, double? rings)
    {
        double top = deep == 2 ? -14.0 : -8.0;
        pen.Dot(-6.0, top, 13, -2.0 - top, Water);
        if (deep == 1)
        {
            pen.Dot(-6.0, -8.0, 3, 1, Rings, 0.8);
            pen.Dot(4, -8.0, 3, 1, Rings, 0.8);
        }

        if (rings == null)
        {
            return;
        }

        double gone = rings.Value;
        if (deep == 1)
        {
            Ring(pen, -8.0, 6 + Js.Round(gone * 5), 1 - gone);
            return;
        }

        Ring(pen, -5.0, 2 + Js.Round(gone * 6), 1 - gone);
        if (gone < 0.45)
        {
            double up = Js.Round(Math.Sin(gone / 0.45 * Math.PI) * 5), spread = Js.Round(gone * 10);
            pen.Dot(-3.0 - spread, -6.0 - up, 1, 1, Foam);
            pen.Dot(3 + spread, -6.0 - up, 1, 1, Foam);
            pen.Dot(0, -8.0 - up, 1, 1, Foam);
            pen.Dot(-1.0, -5.0 - up, 1, 1, Foam);
        }
    }
}
