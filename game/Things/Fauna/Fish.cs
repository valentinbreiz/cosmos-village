using System;

namespace Village;

/// <summary>
/// The fish: what is seen of them on the water (fauna-fish.js).
///
/// Their pictures are shadows, so faint that one looks for them. A ring where
/// one touches the surface says where they are, now and then by itself, and
/// often under the eyes of who holds bread. The rings are those of the
/// fishing line (acts.js).
/// </summary>
internal sealed class Fish : AnimalScript
{
    private const string Water = "#a8e2ff";
    /// <summary>The shoal crosses its tile in so long, and none of it is left then (SHEETS of animals.py).</summary>
    private const string Shoal = "1";
    private const double CrossesMs = 12 * 150;
    private const double AloneMs = 9000, CalledMs = 1300;
    /// <summary>The middle of the water it is in, from its foot.</summary>
    private const double Middle = -8;
    /// <summary>What was thrown lands after so long (host.js), and a mouthful goes every so often.</summary>
    private const double FallsMs = 260, Bites = 5, BiteMs = 380;

    private static readonly Rows<string> s_drops = Rows.Of("#e8fbff", "#a8e2ff", "#4aa8e8");
    private static readonly Rows<string> s_bread = Rows.Of("#f0c070", "#b97a3a"), s_worm = Rows.Of("#e59a94", "#b9645f");

    private readonly Table<string, Known> _known = new Table<string, Known>();

    /// <summary>What one does, since when, and where it began to.</summary>
    private sealed class Known
    {
        public readonly string Doing;
        public readonly double X, Y, Since;
        /// <summary>Whether it was under water just before.</summary>
        public readonly bool Dived;
        /// <summary>Which time the shoal crosses its tile, none yet, and where it came up.</summary>
        public double Turn = double.NaN, AtX, AtY;

        public Known(string doing, double x, double y, double since, bool dived)
        {
            Doing = doing;
            X = x;
            Y = y;
            Since = since;
            Dived = dived;
        }
    }

    internal Fish() : base(true, FallsMs + (Bites * BiteMs) + 900)
    {
    }

    private static double Chance(double n) => Math.Abs(Math.Sin((n * 12.9898) + 4.1) * 43758.5453) % 1;

    private static void Ring(AnimalPen pen, double x, double y, double t, double wide, double ms = 900)
    {
        if (t < 0 || t >= ms)
        {
            return;
        }

        double p = t / ms, r = 1 + (wide * (1 - ((1 - p) * (1 - p))));
        for (double n = 0; n < 16; n++)
        {
            if (n % 4 == 3)
            {
                continue;
            }

            double angle = n / 16 * Math.PI * 2;
            pen.Dot(Js.Round(x + (Math.Cos(angle) * r)), Js.Round(y + (Math.Sin(angle) * r * 0.5)), 1, 1, Water, 0.8 * (1 - p));
        }
    }

    private static void Splash(AnimalPen pen, double x, double y, double t, double seed, int many = 5, double ms = 360)
    {
        if (t < 0 || t >= ms)
        {
            return;
        }

        double p = t / ms;
        for (int n = 0; n < many; n++)
        {
            double aside = ((Chance(seed + n) * 2) - 1) * 5, up = 3 + (4 * Chance(seed + (n * 3) + 1));
            pen.Dot(Js.Round(x + (aside * p)), Js.Round(y - (up * 4 * p * (1 - p))), 1, 1, s_drops[n % 3], p > 0.8 ? 0.6 : 1);
        }
    }

    /// <summary>Somewhere near it, another place each time. Not further: by the pier, a ring would lie on the planks.</summary>
    private static Spot Near(double seed, double n)
    {
        return Spot.Of(Js.Round((Chance(seed + n) * 6) - 3), Middle + Js.Round((Chance(seed + (n * 7) + 1) * 6) - 3));
    }

    public override void Place(AnimalSeen state, Animal one, double now)
    {
        string doing = state.Doing;
        Known? was = _known.Get(one.Id);
        if (was == null || was.Doing != doing)
        {
            was = new Known(doing, state.X, state.Y, now, was != null && was.Doing == "flee");
            _known.Set(one.Id, was);
        }

        // It dives, and comes up again. Back from a meal it never was down there
        if (doing == "flee")
        {
            state.Alpha = 1 - state.Part;
        }

        if (doing == "back" && was.Dived)
        {
            state.Alpha = Math.Min(1, 2 * state.Part);
        }

        // The shoal swims to the left, whichever way it goes: it stays where it
        // came up until it is gone, and is further on the next time
        if (one.Look != Shoal || doing == "flee" || doing == "come")
        {
            return;
        }

        double turn = Math.Floor((now + (one.Seed % 5000)) / CrossesMs);
        if (was.Turn != turn)
        {
            was.Turn = turn;
            was.AtX = state.X;
            was.AtY = state.Y;
        }

        state.X = was.AtX;
        state.Y = was.AtY;
    }

    public override void Over(AnimalPen pen, AnimalSeen state, Animal one, double now)
    {
        string doing = state.Doing;
        double seed = one.Seed % 997;
        if (doing == "flee")
        {
            // Where it was, not where it is
            Known was = Raw.Sure(_known.Get(one.Id));
            double x = (was.X - state.X) * 16, y = ((was.Y - state.Y) * 16) + Middle;
            Ring(pen, x, y, now - was.Since, 6, 700);
            Splash(pen, x, y, now - was.Since, seed);
            return;
        }

        if (doing == "come" || doing == "back")
        {
            return;
        }

        bool called = doing == "called";
        double every = called ? CalledMs : AloneMs, t = now + (seed * 31), n = Math.Floor(t / every) % 1000;
        Spot at = Near(seed, n);
        Ring(pen, at.X, at.Y, t % every, called ? 3 : 4);
    }

    /// <summary>Fed: what fell floats, and goes a mouthful at a time.</summary>
    public override void Tend(AnimalPen pen, AnimalSeen state, Animal one, Tended deed, double since)
    {
        double t = since - FallsMs, seed = (one.Seed % 997) + 50;
        if (t < 0)
        {
            return;
        }

        Rows<string> colours = deed.Key == "worm" ? s_worm : s_bread;
        Splash(pen, 0, Middle, t, seed, 8, 420);
        for (int n = 0; n < Bites; n++)
        {
            Spot at = Near(seed, n);
            double gone = (n + 1) * BiteMs;
            if (t < gone)
            {
                pen.Dot(at.X, at.Y + (Math.Floor((t / 300) + n) % 2), 2, 1, colours[n % 2]);
            }

            Ring(pen, at.X, at.Y, t - gone, 4, 800);
            Splash(pen, at.X, at.Y, t - gone, seed + (n * 11), 4);
        }
    }
}
