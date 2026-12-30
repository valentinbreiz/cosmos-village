using System;

namespace Village;

/// <summary>
/// What the pictures of a crow do not show (fauna-crow.js): how it takes off,
/// how it lands, and that it hops.
///
/// Its way through the air is the server's (Animals.StateAt): only the height
/// over it, the picture and the way it looks are changed here.
/// </summary>
internal sealed class Crow : AnimalScript
{
    /// <summary>How much higher its body is in the pictures of the flight than where it stands.</summary>
    private const double Sit = 10.0 / 16;
    /// <summary>Over how many tiles it goes up, and comes down, on a long flight.</summary>
    private const double Climb = 5, Sink = 7;
    /// <summary>Seconds, one after the other, once it is up.</summary>
    private const double Beats = 1.5, Glides = 1.1;
    /// <summary>How long it looks one way, how far it hops, in how many seconds.</summary>
    private const double Looks = 4, Hop = 0.25, HopTakes = 0.17;
    private const double MendsMs = 700;

    private static readonly Rows<double> s_hops = Rows.Of(-0.5, 0.0, 0.5);
    private static readonly Rows<string> s_looks = Rows.Of("left", "right", "left", "right", "down", "up");

    private readonly Table<string, Drawn> _drawn = new Table<string, Drawn>();

    /// <summary>A crow as it was last drawn.</summary>
    private sealed class Drawn
    {
        public readonly string Key, Way;
        public readonly double Now, X, Y, Body;
        public readonly Off? Off;

        public Drawn(string key, double now, double x, double y, double body, string way, Off? off)
        {
            Key = key;
            Now = now;
            X = x;
            Y = y;
            Body = body;
            Way = way;
            Off = off;
        }
    }

    /// <summary>How far it still is from where it would be, and since when.</summary>
    private sealed class Off
    {
        public readonly double X, Y, High, Since;
        public Off(double x, double y, double high, double since) { X = x; Y = y; High = high; Since = since; }
    }

    /// <summary>Fed, it says its caw, which is read over it: no hearts behind that.</summary>
    internal Crow() : base(true, 0)
    {
    }

    private static double Eased(double k)
    {
        double t = Math.Max(0, Math.Min(1, k));
        return t * t * (3 - (2 * t));
    }

    /// <summary>The way it goes as one sees it: down from a roof is down, though the ground under it does not move.</summary>
    private static string? WayTo(Rows<double> from, Rows<double> to)
    {
        double across = to[0] - from[0], down = to[1] - to[2] - from[1] + from[2];
        if (across == 0 && down == 0)
        {
            return null;
        }

        if (Math.Abs(across) >= 0.7 * Math.Abs(down))
        {
            return across < 0 ? "left" : "right";
        }

        return down < 0 ? "up" : "down";
    }

    private static double LongOf(AnimalState life)
    {
        Rows<double> from = life.From, to = life.To;
        return Raw.Hypot(to[0] - from[0], to[1] - from[1], to[2] - from[2]);
    }

    private static void Flies(AnimalSeen state, Animal one, AnimalState life)
    {
        double far = LongOf(life), gone = far * life.Part, left = far - gone;
        double up = Math.Min(Eased(gone / Math.Min(Climb, far * 0.4)), Eased(left / Math.Min(Sink, far * 0.6)));
        state.High = life.At[2] + (Math.Min(Animals.KindOf(one).Lift, far / 3) * up) - (Sit * (1 - Eased(Math.Min(gone, left))));
        state.Way = WayTo(life.From, life.To) ?? state.Way;
        bool glides = gone > Climb && left > Sink && (Animals.Clock() + (one.Seed % 100)) % (Beats + Glides) > Beats;
        state.Pose = (glides ? "crow.hover." : "crow.flap.") + state.Way;
    }

    /// <summary>Where it is to one side of its place, the k-th time it looks another way: on it when it comes, when it leaves, and off the ground.</summary>
    private static double Aside(Animal one, AnimalState life, double k, double last)
    {
        return life.At[2] != 0 || k <= 0 || k >= last ? 0 : s_hops[Js.Int(Math.Floor(Sky.Chance((life.N * 100) + k, one.Seed + 3) * 3))];
    }

    /// <summary>It never stands still for long: it looks about, and on the ground it hops half a tile this way and that.</summary>
    private static void StandsStill(AnimalSeen state, Animal one, AnimalState life)
    {
        AnimalKind kind = Animals.KindOf(one);
        double slot = kind.Slot, n = life.N, into = Animals.Clock() + (one.Seed % slot) - (n * slot);
        double came = Math.Min(LongOf(life) / kind.Speed, slot * 0.8);
        double time = into - came, turn = Math.Floor(time / Looks), last = Math.Floor((slot - came) / Looks) - 1;
        double was = Aside(one, life, turn - 1, last), goes = Aside(one, life, turn, last) - was;
        double hops = Math.Abs(goes) / Hop, done = (time - (turn * Looks)) / HopTakes;
        state.Way = goes != 0 ? goes < 0 ? "left" : "right" : s_looks[Js.Int(Math.Floor(Sky.Chance((n * 100) + turn, one.Seed + 4) * 6))];
        state.X += was + (Raw.Sign(goes) * Hop * Math.Min(hops, done));
        if (done < hops)
        {
            state.High += 0.15 * Math.Sin(Math.PI * (done % 1));
        }

        state.Pose = "crow.stand." + state.Way;
    }

    public override void Place(AnimalSeen state, Animal one, double now)
    {
        AnimalState life = Animals.StateAt(one);
        string doing = state.Doing;
        bool up = Goes(doing);
        Drawn? was = _drawn.Get(one.Id);
        if (up)
        {
            Flies(state, one, life);
        }
        else if (doing == "rest")
        {
            StandsStill(state, one, life);
        }
        else if (was != null && (doing == "called" || doing == "fed"))
        {
            // It looks at whom it came to
            state.Way = was.Way;
            state.Pose = "crow.stand." + was.Way;
        }

        // Somebody scared it in the air, or called it down: it goes on from where one saw it
        string key = doing + Js.Text(life.N);
        double body = state.High + (up ? Sit : 0);
        Off? off = was != null ? was.Off : null;
        if (was != null && was.Key != key)
        {
            off = now - was.Now < 400 ? new Off(was.X - state.X, was.Y - state.Y, was.Body - body, now) : null;
            if (off != null && Raw.Hypot(off.X, off.Y, off.High) > 8)
            {
                off = null;
            }
        }

        double left = off != null ? 1 - Eased((now - off.Since) / MendsMs) : 0;
        if (off != null && left > 0)
        {
            state.X += off.X * left;
            state.Y += off.Y * left;
            state.High += off.High * left;
        }

        _drawn.Set(one.Id, new Drawn(key, now, state.X, state.Y, state.High + (up ? Sit : 0), state.Way, left > 0 ? off : null));
    }
}
