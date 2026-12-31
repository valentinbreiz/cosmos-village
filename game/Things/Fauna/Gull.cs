using System;

namespace Village;

/// <summary>
/// The gulls (fauna-gull.js): what their pictures do not show.
///
/// What one took is in its beak for a moment, so that whoever lost it sees
/// where it went. One that waits for a fish, or has just taken it, keeps
/// looking the way it came, which is where its victim stands. Left alone it
/// looks around.
/// </summary>
internal sealed class Gull : AnimalScript
{
    /// <summary>How long it looks one way, in seconds.</summary>
    private const double Looks = 7;
    /// <summary>How long a thing takes from the hand to the beak (host.js), and to go down.</summary>
    private const double HandedMs = 260, GulpMs = 400;
    private const string Ink = "#3a3a50";

    private static readonly Rows<string> s_ways = Rows.Of("left", "right", "up", "down");
    private static readonly Table<string, Rows<Dab>> s_held = Held();
    /// <summary>Where the tip of its beak is, from its foot. Seen from behind it has none.</summary>
    private static readonly Table<string, Rows<double>> s_beak = Beak();

    /// <summary>Gull -> the way it last went.</summary>
    private readonly Table<string, string> _came = new Table<string, string>();

    internal Gull() : base(true, 3400)
    {
    }

    /// <summary>A fish hangs from the beak: back, side and belly, as the things themselves are drawn (drawings.py).</summary>
    private static Rows<Dab> Hanging(string back, string side, string belly)
    {
        return Rows.Of(
            new Dab(-2.0, -2.0, 1, 2, Ink), new Dab(2, -2.0, 1, 2, Ink), new Dab(-1.0, -1.0, 1, 1, back), new Dab(1, -1.0, 1, 1, back),
            new Dab(-1.0, 1, 3, 1, Ink), new Dab(-2.0, 2, 5, 4, Ink), new Dab(-1.0, 6, 3, 1, Ink),
            new Dab(-1.0, 2, 1, 4, back), new Dab(0, 1, 1, 5, side), new Dab(1, 2, 1, 4, belly));
    }

    private static Table<string, Rows<Dab>> Held()
    {
        Table<string, Rows<Dab>> held = new Table<string, Rows<Dab>>();
        held.Set("fish.raw", Hanging("#3f7fb8", "#8cc9ea", "#dbeaf5"));
        held.Set("fish.grilled", Hanging("#b56a34", "#e09a52", "#f0b870"));
        held.Set("bread", Rows.Of(new Dab(-2.0, -1.0, 5, 6, Ink), new Dab(-1.0, 0, 3, 4, "#f0c070"), new Dab(-1.0, 0, 3, 1, "#b97a3a")));
        return held;
    }

    private static Table<string, Rows<double>> Beak()
    {
        Table<string, Rows<double>> beak = new Table<string, Rows<double>>();
        beak.Set("left", Rows.Of(-10.0, -17.0));
        beak.Set("right", Rows.Of(9.0, -17.0));
        beak.Set("down", Rows.Of(0.0, -5.0));
        return beak;
    }

    /// <summary>Which way it looks.</summary>
    public override void Place(AnimalSeen state, Animal one, double now)
    {
        string way = state.Way, doing = state.Doing;
        if (Goes(doing))
        {
            _came.Set(one.Id, way);
            return;
        }

        if (doing == "called" || doing == "fed")
        {
            way = _came.Get(one.Id) ?? way;
        }
        else if (doing == "rest" || doing == "fled")
        {
            way = s_ways[Js.Int(Math.Floor(Sky.Chance(Math.Floor(Animals.Clock() / Looks), one.Seed + 3) * 4))];
        }
        else
        {
            return;
        }

        // From the side, for one to see what it holds
        if (doing == "fed" && way != "right")
        {
            way = "left";
        }

        state.Way = way;
        state.Pose = "gull.stand." + way;
    }

    /// <summary>What it took, in its beak, until it swallows it.</summary>
    public override void Tend(AnimalPen pen, AnimalSeen state, Animal one, Tended deed, double since)
    {
        Rows<double>? at = s_beak.Get(state.Way);
        Rows<Dab>? held = s_held.Get(deed.Key ?? "");
        if (deed.Do != "feed" || at == null || held == null || since < HandedMs)
        {
            return;
        }

        double left = Lasts - since;
        for (int i = 0; i < held.Count; i++)
        {
            Dab dab = held[i];
            // The end of it goes last
            double cut = left < GulpMs ? Math.Max(0, dab.Y + dab.H - 3) : 0;
            if (dab.H > cut)
            {
                pen.Dot(at[0] + dab.X, at[1] + dab.Y, dab.W, dab.H - cut, dab.Colour);
            }
        }
    }
}
